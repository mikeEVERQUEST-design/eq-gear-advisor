using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

[assembly: AssemblyTitle("EQ Gear Advisor")]
[assembly: AssemblyProduct("EQ Gear Advisor")]
[assembly: AssemblyVersion("1.2.0.0")]

class Item {
    public string Name, Tier, Focus, Effect;
    public int Icon;
    public string[] AugTypes;   // type of aug slot 1, 2, 3...
    public string[] Classes, Slots;
    public bool New;
    // weapon type, damage and so on: 0 or null when not on file
    public string Weapon, Proc; public int Damage, Delay, Backstab, Level;
    public string Style { get { return Weapon == null ? "?" : Weapon == "Bow" || Weapon == "Shield" ? Weapon : Weapon.StartsWith("2H") ? "2H" : Weapon.StartsWith("1H") || Weapon == "H2H" ? "1H" : "Held"; } }
    public Dictionary<string, int> S = new Dictionary<string, int>();
    public bool Fits(string cls, string slot) { return (Classes[0] == "*" || Classes.Contains(cls)) && Slots.Contains(slot); }
}

class Aug {
    public string[] Classes, Slots;          // null when only a few stats are known
    public string Focus = "", Effect = "", Lore = "";
    public int Icon, Damage, Backstab, Level;
    public string[] Types;
    public Dictionary<string, int> S = new Dictionary<string, int>();
    public bool Full { get { return Slots != null; } }
    public int Get(string k) { int v; return S.TryGetValue(k, out v) ? v : 0; }
    // heroic-only augs and augs with HP/AC go in different kinds of aug slot
    public bool Raw { get { return Get("hp") > 0 || Get("ac") > 0; } }
}

class Worn {
    public string Base, Label, Name;
    public int Id; public Dictionary<int, int> AugIds = new Dictionary<int, int>();
    public List<string> Augs = new List<string>();
    public Dictionary<int, string> AugSlots = new Dictionary<int, string>();   // slot number to aug name, empty ones too
}

class Owned { public string Name, Where; public bool Used; }

class Export {
    public List<Worn> Gear = new List<Worn>();
    public List<Owned> Spare = new List<Owned>();
    public DateTime Time;
}

class Pick { public Item Item; public double Gain; public string Where = ""; }

class SlotResult {
    public Worn Now;
    public Item Old;
    public Pick Free, Get;
}

// one of the four type 18/19 augs every melee or caster wants, which isn't worn
class Must { public string Set, Aug, Where; public double? Effect; }

// an owned aug that has a version better suited to the class
class Change { public string From, To, Where, Effect, Note; public double? Value; }

class StatChange { public string Key; public int Old, New; }
// item HP plus 16 for each point of Heroic Sta, shown only: the Heroic Sta weight already scores it
static class TotalHp {
    public static void Put(List<StatChange> list, int oldHp, int oldSta, int newHp, int newSta) {
        int a = oldHp + 16 * oldSta, b = newHp + 16 * newSta;
        if (a != b) list.Insert(0, new StatChange { Key = "thp", Old = a, New = b });
    }
}
class AugSwap { public bool Unsure; public double Gain; public List<StatChange> Changes;  public int Number; public string Slot, Old, New, Where; }

static class Data {
    // name to damage and proc of weapon augs; a blank cell means the source page leaves it out
    // newer augs known to be obtainable, offered in Alycin mode
    public static HashSet<string> Gettable = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public static Dictionary<string, string> WeaponAugs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public static Dictionary<string, Item> Items = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase);
    public static Dictionary<string, Aug> Augs = new Dictionary<string, Aug>(StringComparer.OrdinalIgnoreCase);
    public static readonly string[] Keys = "hint hwis hdex hsta hagi hstr spell_damage heal_amount ac hp atk".Split(new[] { ' ' });

    public static void Load() {
        using (var res = Assembly.GetExecutingAssembly().GetManifestResourceStream("gear.dat.gz"))
        using (var gz = new GZipStream(res, CompressionMode.Decompress))
        using (var sr = new StreamReader(gz, Encoding.UTF8)) {
            string line;
            while ((line = sr.ReadLine()) != null) {
                var f = line.Split(new[] { '\t' });
                if (f[0] == "I") {
                    var it = new Item { Name = f[1], Classes = f[2].Split(new[] { ',' }), Slots = f[3].Split(new[] { ',' }), Tier = f[4], New = f[5] == "1", Focus = f[7], Effect = f[8], Icon = int.Parse(f[10]), AugTypes = f[11].Split(new[] { ',' }) };
                    var v = f[6].Split(new[] { ',' });
                    for (int i = 0; i < Keys.Length; i++) it.S[Keys[i]] = int.Parse(v[i]);
                    it.S["luck"] = 0;
                    Items[it.Name] = it;
                } else if (f[0] == "G") {
                    AddAug(f);
                } else if (f[0] == "A") {
                    var a = new Aug();
                    var names = new[] { "hint", "hwis", "spell_damage", "hp", "mana" };
                    for (int i = 0; i < names.Length; i++) if (f[i + 2] != "") a.S[names[i]] = int.Parse(f[i + 2]);
                    Augs[f[1]] = a;
                }
            }
        }
        // newer augs, which replace any partial line above
        using (var sr = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("fof-augs.tsv"), Encoding.UTF8)) {
            string line;
            while ((line = sr.ReadLine()) != null) { var f = line.Split(new[] { '\t' }); if (f.Length >= 9 && f[0] == "G") { AddAug(f); Gettable.Add(f[1]); } }
        }
        using (var sr = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("velium-augs.tsv"), Encoding.UTF8)) {
            string line;
            while ((line = sr.ReadLine()) != null) { var f = line.Split(new[] { '\t' }); if (f.Length >= 9) { AddAug(f); Gettable.Add(f[1]); } }
        }
        // the item data drops repeated slot types; put them back
        using (var sr = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("item-aug-slots.tsv"), Encoding.UTF8)) {
            sr.ReadLine(); string line;
            while ((line = sr.ReadLine()) != null) {
                var f = line.Split(new[] { '\t' });
                if (f.Length < 3) continue;
                var where = f[0].Split(',');
                foreach (var it in Items.Values)
                    if (string.Join(",", it.AugTypes) == f[1] && it.Slots.Any(where.Contains)) it.AugTypes = f[2].Split(',');
            }
        }
        Evolving.Load();
        using (var sr = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("fof-weapon-augs.tsv"), Encoding.UTF8)) {
            sr.ReadLine(); string line;
            while ((line = sr.ReadLine()) != null) {
                var f = line.Split(new[] { '\t' });
                if (f.Length < 8) continue;
                WeaponAugs[f[0]] = (f[5] == "" ? "Base damage not on file" : "Base damage " + f[5]) + (f[6] == "" ? "" : ", backstab " + f[6]) + (f[7] == "" ? "" : ", proc " + f[7]);
            }
        }
        // luck rolls in a range on each drop; the middle of the range is used
        using (var sr = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("luck.tsv"), Encoding.UTF8)) {
            string line; Item it;
            while ((line = sr.ReadLine()) != null) { var f = line.Split(new[] { '\t' }); int lo, hi; if (f.Length >= 3 && int.TryParse(f[1], out lo) && int.TryParse(f[2], out hi) && Items.TryGetValue(f[0], out it)) it.S["luck"] = (lo + hi) / 2; }
        }
        FullData.Load();
    }

    static void AddAug(string[] f) {
        var a = new Aug { Classes = f[2].Split(new[] { ',' }), Slots = f[3].Split(new[] { ',' }), Focus = f[5], Effect = f[6], Lore = f[7], Icon = int.Parse(f[8]) };
        var v = f[4].Split(new[] { ',' });
        for (int i = 0; i < Keys.Length; i++) a.S[Keys[i]] = int.Parse(v[i]);
        Augs[f[1]] = a;
    }

    public static Item Find(string name) { Item i; return Items.TryGetValue(name, out i) ? i : null; }

    // Aug names in the data can be shorter than in the game ("Unparalleled Sagacious").
    public static Aug FindAug(string name) {
        Aug a;
        if (Augs.TryGetValue(name, out a)) return a;
        // try the name cut back one word at a time; looking through every aug instead made the picker crawl
        for (int i = name.LastIndexOf(' '); i > 0; i = name.LastIndexOf(' ', i - 1))
            if (Augs.TryGetValue(name.Substring(0, i), out a)) return a;
        return null;
    }
}

static class Rules {
    public static readonly string[] Classes = "WAR CLR PAL RNG SHD DRU MNK BRD ROG SHM NEC WIZ MAG ENC BST BER".Split(new[] { ' ' });
    public static readonly Dictionary<string, string> ClassNames = new Dictionary<string, string> {
        {"Warrior","WAR"},{"Cleric","CLR"},{"Paladin","PAL"},{"Ranger","RNG"},{"Shadow Knight","SHD"},{"Druid","DRU"},{"Monk","MNK"},{"Bard","BRD"},
        {"Rogue","ROG"},{"Shaman","SHM"},{"Necromancer","NEC"},{"Wizard","WIZ"},{"Magician","MAG"},{"Enchanter","ENC"},{"Beastlord","BST"},{"Berserker","BER"} };

    public static readonly Dictionary<string, string> Labels = new Dictionary<string, string> {
        {"hint","Heroic Int"},{"hwis","Heroic Wis"},{"hdex","Heroic Dex"},{"hsta","Heroic Sta"},{"hagi","Heroic Agi"},{"hstr","Heroic Str"},
        {"luck","Luck"},{"spell_damage","Spell Dmg"},{"heal_amount","Heal Amt"},{"ac","AC"},{"hp","HP"},{"atk","Attack"},{"thp","Total HP"},{"hcha","Heroic Cha"} };

    public static Dictionary<string, double> Weights(string cls) { return Scoring.Weights(cls); }

    // Effects that become a permanent passive ability once you click the item.
    static readonly string[] Kept = { "Ancestral Memories", "Aura of Battle", "Breath of Atathus", "Expanding Mind", "Form of Defense", "Form of Endurance",
        "Form of Protection", "Form of Rejuvenation", "Grim Aura", "Knowledge of the Past", "Soothing Breath", "Might of Stone", "Myrmidon's Skill", "Prismatic Ward" };

    static bool Melee(string c) { return "WAR PAL SHD MNK ROG BER RNG BST BRD".Contains(c); }
    static bool Mana(string c) { return !"WAR MNK ROG BER".Contains(c); }

    static bool Matters(string cls, string family) {
        if (family == "Form of Endurance" || family == "Form of Defense") return true;
        if (family == "Expanding Mind" || family == "Knowledge of the Past") return Mana(cls);
        if (family == "Cleave" || family == "Ferocity" || family == "Ancestral Memories" || family.StartsWith("Improved ")) return Melee(cls);
        if (family.EndsWith("Resonance")) return cls == "BRD";
        return false;
    }

    static int Roman(string r) {
        int total = 0, last = 0;
        for (int i = r.Length - 1; i >= 0; i--) {
            int v = r[i] == 'I' ? 1 : r[i] == 'V' ? 5 : r[i] == 'X' ? 10 : 50;
            total += v < last ? -v : v; last = v;
        }
        return total;
    }

    public static Dictionary<string, int> Effects(Item it) {
        var d = new Dictionary<string, int>();
        if (it == null) return d;
        foreach (var raw in it.Effect.Split(new[] { ';' })) {
            var e = raw.Trim();
            if (e == "") continue;
            var m = Regex.Match(e, @"^(.*?)(?: ([IVXL]+)| (\d+))?(?: - \d+)?$");
            var family = m.Groups[1].Value;
            int rank = m.Groups[2].Success ? Roman(m.Groups[2].Value) : m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0;
            if (family == "Soothing Breath") family = "Knowledge of the Past";
            if (!d.ContainsKey(family) || d[family] < rank) d[family] = rank;
        }
        return d;
    }

    // 1000 score points are about 1% better
    public static string Pct(double points) { return (points < 0 ? "-" : "+") + Math.Abs(points / 1000).ToString("0.0#") + "%"; }

    public static double StatScore(Item it, Dictionary<string, double> w) { return w.Sum(k => (it.S.ContainsKey(k.Key) ? it.S[k.Key] : 0) * k.Value); }

    // Score change from effects and focus if 'now' (in worn slot index) is replaced by 'next'.
    public static double EffectScore(string cls, List<Item> worn, int index, Item next, Dictionary<string, int> clicked, List<string> notes) {
        var old = worn[index];
        var a = Effects(old); var b = Effects(next);
        double score = 0;
        foreach (var family in a.Keys.Union(b.Keys).ToList()) {
            int others = 0;
            for (int i = 0; i < worn.Count; i++) {
                if (i == index) continue;
                var e = Effects(worn[i]); if (e.ContainsKey(family)) others = Math.Max(others, e[family]);
            }
            int was = a.ContainsKey(family) ? a[family] : 0, will = b.ContainsKey(family) ? b[family] : 0;
            int before = Math.Max(others, was), after = Math.Max(others, will);
            bool kept = Kept.Contains(family) || family == "Knowledge of the Past";
            if (kept) {
                // you have probably clicked the best one you own already
                int had; if (clicked.TryGetValue(family, out had)) before = Math.Max(before, had);
                after = Math.Max(before, after);
            }
            if (after == before) continue;
            if (notes != null) notes.Add((after > before ? "Gain: " : "LOSE: ") + family + " " + before + " -> " + after + (kept ? "  (click it once, you keep it)" : ""));
            // a few ranks are worth about one to three heroic points; effects break ties, they don't outweigh stats
            if (Matters(cls, family)) score += Math.Max(-3, Math.Min(3, after - before)) * 10;
        }
        var slot = next.Slots[0];
        var gain = Scoring.FocusGain(cls, slot, old.Name, next.Name);
        if (gain != null) { score += gain.Value; if (notes != null && gain.Value != 0) notes.Add("Damage focus: about " + Pct(gain.Value) + " (estimated)"); }
        else if (old.Focus != next.Focus && old.Focus != "") {
            bool anyClass = old.Classes[0] == "*";
            if (next.Focus == "") { score -= 50; if (notes != null) notes.Add("LOSE focus: " + old.Focus); }
            else { if (anyClass) score -= 25; if (notes != null) notes.Add("Focus changes: " + old.Focus + " -> " + next.Focus + " (check in game)"); }
        } else if (old.Focus == "" && next.Focus != "" && notes != null) notes.Add("Adds focus: " + next.Focus);
        return score;
    }
}

static class Game {
    static readonly string[] WornSlots = { "Charm", "Ear", "Head", "Face", "Neck", "Shoulders", "Arms", "Back", "Wrist", "Range", "Hands", "Primary", "Secondary", "Fingers", "Chest", "Legs", "Feet", "Waist", "Power Source", "Ammo" };

    static string Clean(string s) { return s.Replace('\u2019', '\'').Replace('`', '\'').Trim(); }

    static string Where(string loc) {
        var p = loc.Split(new[] { "-Slot" }, StringSplitOptions.None);
        if (p.Length == 1) return p[0];
        if (p.Length == 2) return p[0] + ", slot " + p[1];
        return "inside an item in " + p[0] + ", slot " + p[1];
    }

    public static Export ReadExport(string path) {
        var x = new Export { Time = File.GetLastWriteTime(path) };
        var seen = new Dictionary<string, int>();
        Worn current = null;
        var lines = new List<string>();
        using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        using (var sr = new StreamReader(fs, Encoding.GetEncoding(28591))) { string l; while ((l = sr.ReadLine()) != null) lines.Add(l); }
        foreach (var line in lines.Skip(1)) {
            var f = line.Split(new[] { '\t' });
            if (f.Length < 3) continue;
            string loc = f[0], name = Clean(f[1]);
            // some names are shared: the id says which one this is
            Dictionary<int, Item> same; Item exact; int id;
            if (FullData.Variants.TryGetValue(name, out same) && int.TryParse(f[2], out id) && same.TryGetValue(id, out exact)) Data.Items[name] = exact;
            if (WornSlots.Contains(loc)) {
                seen[loc] = (seen.ContainsKey(loc) ? seen[loc] : 0) + 1;
                var label = loc == "Ear" || loc == "Wrist" || loc == "Fingers" ? loc + " " + seen[loc] : loc;
                current = new Worn { Base = loc, Label = label, Name = name };
                int.TryParse(f[2], out current.Id);
                x.Gear.Add(current);
            } else if (current != null && Regex.IsMatch(loc, "^" + Regex.Escape(current.Base) + @"-Slot\d+$")) {
                int slotNumber = int.Parse(loc.Substring(loc.LastIndexOf("Slot") + 4)), augId;
                current.AugSlots[slotNumber] = name;
                if (int.TryParse(f[2], out augId) && augId > 0) current.AugIds[slotNumber] = augId;
                if (name != "Empty") current.Augs.Add(name);
            } else {
                current = null;
                if (name != "Empty" && Regex.IsMatch(loc, @"^(General|Bank|SharedBank) ?\d+")) x.Spare.Add(new Owned { Name = name, Where = Where(loc) });
            }
        }
        return x;
    }

    public static string Tail(string path, int bytes) {
        using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) {
            if (fs.Length > bytes) fs.Seek(-bytes, SeekOrigin.End);
            using (var sr = new StreamReader(fs, Encoding.GetEncoding(28591))) return sr.ReadToEnd();
        }
    }

    public static long Length(string path) {
        try { using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) return fs.Length; }
        catch { return 0; }
    }

    // The guild tag on the newest /who line about this character: "" if that line shows none, null if there is no such line.
    // An anonymous line with no tag says nothing either way, so it is passed over.
    static Regex GuildLine(string name) {
        return new Regex(@"^\[[^\]\r\n]*\] [ \*]*(?:(?:AFK|<LINKDEAD>) +)?\[(?<who>ANONYMOUS|\d+ [^\]\r\n]+)\] " + Regex.Escape(name) + @"\b(?:[^<\r\n]*<(?<guild>[^>\r\n]+)>)?", RegexOptions.Multiline);
    }
    static bool Tells(Match m) { return m.Success && (m.Groups["guild"].Success || m.Groups["who"].Value != "ANONYMOUS"); }

    public static string Guild(string log, string name) {
        try {
            var m = GuildLine(name).Matches(Tail(log, 6000000)).Cast<Match>().LastOrDefault(Tells);
            return m == null ? null : m.Groups["guild"].Value.Trim();
        } catch { return null; }
    }

    // The same, further back in a long log. Slower, so only for a character whose guild isn't known yet.
    public static string OlderGuild(string log, string name) {
        try {
            var rx = GuildLine(name); string found = null, line;
            using (var fs = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) {
                if (fs.Length > 150000000) fs.Seek(-150000000, SeekOrigin.End);
                using (var sr = new StreamReader(fs, Encoding.GetEncoding(28591)))
                    while ((line = sr.ReadLine()) != null) {
                        if (line.IndexOf("] " + name, StringComparison.Ordinal) < 0) continue;
                        var m = rx.Match(line);
                        if (Tells(m)) found = m.Groups["guild"].Value.Trim();
                    }
            }
            return found;
        } catch { return null; }
    }

    // Returns "CLS level" from the newest /who line about this character.
    public static string[] Who(string log, string name) {
        try {
            var rx = new Regex(@"\[(\d+) (?:[^\]\(\r\n]*\()?([A-Za-z ]+?)\)?\] " + Regex.Escape(name) + @"\b");
            var m = rx.Matches(Tail(log, 6000000)).Cast<Match>().LastOrDefault(x => Rules.ClassNames.ContainsKey(x.Groups[2].Value));
            return m == null ? null : new[] { Rules.ClassNames[m.Groups[2].Value], m.Groups[1].Value };
        } catch { return null; }
    }
}

static class Advisor {
    // Attack from items that counts for the character being looked at
    public static int AttackCap = Scoring.ItemAttackCap;

    // gains under these are about the same: set just under a one-tier step for that kind of class
    public const int GearCutoff = 25;
    static int AugCutoff(string cls) { return "WIZ MAG ENC NEC".Contains(cls) ? 5 : "CLR DRU SHM".Contains(cls) ? 8 : 15; }

    public static Dictionary<string, int> Clicked(Export x) {
        var d = new Dictionary<string, int>();
        foreach (var name in x.Gear.Select(g => g.Name).Concat(x.Spare.Select(s => s.Name)))
            foreach (var e in Rules.Effects(Data.Find(name)))
                if (!d.ContainsKey(e.Key) || d[e.Key] < e.Value) d[e.Key] = e.Value;
        return d;
    }

    // the total of each stat over worn gear and augs, so stats already past their cap count for less
    public static Dictionary<string, double> HeroicTotals(Export x) {
        var d = Totals(x);
        d["hcha"] = Trophies.Of("hcha");
        foreach (var g in x.Gear) {
            var it = Data.Find(g.Name); int cha;
            if (it != null && it.S.TryGetValue("hcha", out cha)) d["hcha"] += cha;
            d["hcha"] += g.Augs.Select(a => Data.FindAug(a)).Where(a => a != null).Sum(a => a.Get("hcha"));
        }
        return d;
    }

    // what you'd wear after these swaps
    public static Export After(Export x, List<AugSwap> swaps) {
        var y = new Export { Time = x.Time, Spare = x.Spare };
        foreach (var g in x.Gear) y.Gear.Add(new Worn { Base = g.Base, Label = g.Label, Name = g.Name, Augs = new List<string>(g.Augs), AugSlots = new Dictionary<int, string>(g.AugSlots) });
        foreach (var a in swaps) {
            var g = y.Gear.First(w => w.Label == a.Slot);
            if (a.Old != "Empty") g.Augs.Remove(a.Old);
            g.Augs.Add(a.New); g.AugSlots[a.Number] = a.New;
        }
        return y;
    }

    static Dictionary<string, double> Totals(Export x) {
        var d = Data.Keys.ToDictionary(k => k, k => 0.0);
        foreach (var g in x.Gear) {
            var it = Data.Find(g.Name);
            foreach (var k in Data.Keys) d[k] += (it == null ? 0 : it.S[k]) + g.Augs.Select(a => Data.FindAug(a)).Where(a => a != null).Sum(a => a.Get(k));
        }
        foreach (var k in Data.Keys) d[k] += Trophies.Of(k);
        return d;
    }

    static Dictionary<string, double> Change(Item next, Item old) { return Data.Keys.ToDictionary(k => k, k => (double)(next.S[k] - old.S[k])); }
    static void Add(Dictionary<string, double> totals, Dictionary<string, double> change) { foreach (var c in change) totals[c.Key] += c.Value; }

    // damage and backstab added by the weapon augs in a hand, which move to the new weapon
    static int AugDamage(Worn g, bool backstab) { return g.Augs.Select(a => Data.FindAug(a)).Where(a => a != null).Sum(a => backstab ? a.Backstab : a.Damage); }

    public static bool IsHand(Worn g) { return g.Base == "Primary" || g.Base == "Secondary" || g.Base == "Range"; }

    // swing or shot damage from changing weapons; null when a needed number isn't on file
    public static double? WeaponGain(Export x, string cls, Worn g, Item old, Item next) {
        if (!IsHand(g) || old.Style == "Shield" || old.Style == "Held") return 0;
        var other = x.Gear.FirstOrDefault(o => o.Base == (g.Base == "Primary" ? "Secondary" : "Primary"));
        var held = other == null ? null : Data.Find(other.Name);
        bool dual = g.Base != "Range" && held != null && held.Style == "1H" && old.Style == "1H";
        int d = AugDamage(g, false), b = AugDamage(g, true);
        return Scoring.WeaponScore(cls, g.Base, dual, old.Damage == 0 ? 0 : old.Damage + d, old.Delay, old.Backstab == 0 ? 0 : old.Backstab + b,
            next.Damage == 0 ? 0 : next.Damage + d, next.Delay, next.Backstab == 0 ? 0 : next.Backstab + b);
    }

    public static List<SlotResult> Gear(Export x, string cls, string tier, int level) {
        var w = Scoring.Weights(cls, Totals(x), AttackCap);
        // each accepted swap moves the totals, so two can't both claim the last room under a cap
        var freeTotals = Totals(x); var getTotals = Totals(x);
        var worn = x.Gear.Select(g => Data.Find(g.Name)).ToList();
        var results = new List<SlotResult>();
        var clicked = Clicked(x);
        foreach (var s in x.Spare) s.Used = false;
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // weakest of each pair first, so it gets the better replacement
        var order = Enumerable.Range(0, x.Gear.Count).OrderBy(i => worn[i] == null ? double.MaxValue : Rules.StatScore(worn[i], w)).ToList();
        foreach (var i in order) {
            var g = x.Gear[i];
                        var r = new SlotResult { Now = g, Old = worn[i] };
            results.Add(r);
            if (r.Old == null) continue;
            Func<Item, Dictionary<string, double>, double> gain = (c, totals) => {
                var change = Change(c, r.Old);
                // a weapon or shield is only compared with its own kind
                if (IsHand(g) && (c.Style != r.Old.Style || r.Old.Style == "?")) return 0;
                var swing = WeaponGain(x, cls, g, r.Old, c);
                if (swing == null) return 0;
                if (swing <= 0 && Scoring.AttackOverDex(cls, totals, change, AttackCap)) return 0;
                return Math.Round(Scoring.SwapScore(cls, totals, change, AttackCap) + Rules.EffectScore(cls, worn, i, c, clicked, null) + swing.Value);
            };
            Func<Item, bool> allowed = c => g.Base == "Wrist" || !x.Gear.Any(o => o != g && string.Equals(o.Name, c.Name, StringComparison.OrdinalIgnoreCase));

            var mine = x.Spare.Where(s => !s.Used).Select(s => new { s, it = Data.Find(s.Name) })
                .Where(p => p.it != null && p.it.Fits(cls, g.Base) && (level == 0 || p.it.Level <= level) && allowed(p.it) && (g.Base == "Wrist" || !taken.Contains("free " + p.it.Name)))
                .Select(p => new { p.s, p.it, g = gain(p.it, freeTotals) }).Where(p => p.g >= GearCutoff).OrderByDescending(p => p.g).FirstOrDefault();
            if (mine != null) {
                mine.s.Used = true; taken.Add("free " + mine.it.Name);
                r.Free = new Pick { Item = mine.it, Gain = mine.g, Where = mine.s.Where };
                Add(freeTotals, Change(mine.it, r.Old));
            }

            // nothing is worth farming over an item that will level past it
            var growing = Evolving.Of(g.Name);
            var beat = growing == null || growing.Next == null ? 0 : Math.Max(0, gain(growing.Last.Item, getTotals));
            var best = Data.Items.Values.Where(c => c.New && c.Tier == tier && c.Fits(cls, g.Base) && (level == 0 || c.Level <= level) && allowed(c) && (g.Base == "Wrist" || !taken.Contains("get " + c.Name)))
                .Select(c => new { c, g = gain(c, getTotals) }).OrderByDescending(p => p.g).ThenByDescending(p => p.c.S["hp"]).ThenBy(p => p.c.Name).FirstOrDefault();
            if (best != null && best.g >= GearCutoff && best.g > beat && (r.Free == null || best.g > r.Free.Gain)) {
                taken.Add("get " + best.c.Name);
                r.Get = new Pick { Item = best.c, Gain = best.g };
                Add(getTotals, Change(best.c, r.Old));
            }
        }
        return results.OrderBy(r => x.Gear.IndexOf(r.Now)).ToList();
    }

    static readonly Regex Special = new Regex("Acolyte|Devotee|Initiate|Enhancement|Strategy|Fortification|Assault|Casting|Ornament|Shard");

    // Augs you own that beat a worn one, or fill an empty slot.
    // Only slots whose type is on file are used: type 5 takes heroic-only augs, 7 and 8 take augs with AC or HP.
    class Row { public string Family, Name, Effect, FiresOn, Confidence, Requirement, Conversion; public string[] Classes; }

    static List<Row> convertible;
    static List<Row> Convertible() {
        if (convertible != null) return convertible;
        convertible = new List<Row>();
        using (var sr = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("convertible-augs.tsv"), Encoding.UTF8)) {
            sr.ReadLine(); string line;
            while ((line = sr.ReadLine()) != null) {
                var f = line.Split(new[] { '\t' });
                if (f.Length >= 9) convertible.Add(new Row { Family = f[0], Name = f[1], Effect = f[2].Split(',')[0], FiresOn = f[3], Classes = f[4].Split(','), Confidence = f[5], Requirement = f[6], Conversion = f[8].Trim() });
            }
        }
        return convertible;
    }

    public static List<Change> Conversions(Export x, string cls, int level) {
        var same = StringComparer.OrdinalIgnoreCase;
        var rows = Convertible();
        var worn = x.Gear.SelectMany(g => g.Augs.Select(a => new { Name = a, Where = "Worn in " + g.Label })).ToList();
        var owned = worn.Concat(x.Spare.Select(s => new { s.Name, Where = s.Where.StartsWith("inside") ? "I" + s.Where.Substring(1) : "In " + s.Where })).ToList();
        var names = new HashSet<string>(owned.Select(o => o.Name), same);
        var list = new List<Change>(); var done = new HashSet<string>(same);
        foreach (var o in owned) {
            var mine = rows.Where(r => same.Equals(r.Name, o.Name)).ToList();
            if (mine.Count == 0 || mine.Any(r => r.Classes.Contains(cls))) continue;
            var to = rows.FirstOrDefault(r => r.Family == mine[0].Family && r.Classes.Contains(cls));
            if (to == null || names.Contains(to.Name) || !done.Add(to.Name)) continue;
            // no weapon aug proc helps a cleric who only heals
            if (cls == "CLR" && to.Effect.Contains("Remote Healing")) continue;
            var notes = new List<string>();
            var holder = x.Gear.FirstOrDefault(g => g.AugSlots.Any(p => same.Equals(p.Value, o.Name)));
            if (holder != null) {
                var item = Data.Find(holder.Name); var number = holder.AugSlots.First(p => same.Equals(p.Value, o.Name)).Key;
                var fits = Fit.Check(to.Name, item != null && number <= item.AugTypes.Length ? item.AugTypes[number - 1] : "", holder.Base, cls, level);
                if (fits == false) continue;
                if (fits == null) notes.Add("Check it fits in game.");
            }
            if (to.Confidence == "opinion") notes.Add("Worth checking.");
            if (to.Conversion == "likely") notes.Add("Check for a Convert button in its item window.");
            if (to.Requirement != "") notes.Add("Needs " + to.Requirement + ".");
            double value = 0;
            if (to.Name == "Velium Empowered Gem of Freezing") value = cls == "WIZ" ? 200 : cls == "MAG" ? 130 : cls == "ENC" ? 140 : cls == "NEC" ? 60 : 0;
            list.Add(new Change { From = o.Name, To = to.Name, Where = o.Where, Effect = to.Effect, Note = string.Join(" ", notes.ToArray()), Value = value > 0 ? value : (double?)null });
        }
        return list;
    }

    // Only a finished aug counts as owned; the "Focus of" items are what one is made from.
    public static List<Must> MustHaves(Export x, string cls) {
        var worn = x.Gear.SelectMany(g => g.Augs).ToList();
        var list = new List<Must>();
        foreach (var missing in SpecialAugs.Missing(cls, worn)) {
            var owned = x.Spare.Where(s => SpecialAugs.Kind(s.Name) == SpecialAugs.MustHave(cls) && SpecialAugs.Set(s.Name) == missing.Key)
                .OrderByDescending(s => s.Name == missing.Value).ThenByDescending(s => SpecialAugs.EffectValue(cls, s.Name, worn) ?? 0).FirstOrDefault();
            var name = owned == null ? missing.Value : owned.Name;
            list.Add(new Must { Set = missing.Key, Aug = name, Where = owned == null ? null : owned.Where, Effect = SpecialAugs.EffectValue(cls, name, worn) });
            worn.Add(name);
        }
        return list;
    }

    public static List<AugSwap> Augs(Export x, string cls, int level, Goals goals = null, bool toGet = false) {
        var w = Scoring.Weights(cls, Totals(x), AttackCap);
        var main = Scoring.MainStat(cls);
        var blank = new Aug();
        // copies of one aug are weighed once: bags can hold dozens of the same one
        IEnumerable<Owned> source = x.Spare;
        if (toGet) {
            var have = new HashSet<string>(x.Spare.Select(o => o.Name).Concat(x.Gear.SelectMany(g => g.Augs)), StringComparer.OrdinalIgnoreCase);
            source = Data.Gettable.Where(n => !have.Contains(n)).OrderBy(n => n).Select(n => new Owned { Name = n, Where = "" }).ToList();
        }
        var copies = source.GroupBy(s => s.Name, StringComparer.OrdinalIgnoreCase).ToDictionary(c => c.Key, c => c.ToList(), StringComparer.OrdinalIgnoreCase);
        var spare = copies.Values.Select(c => c[0]).Select(s => new { s, a = Data.FindAug(s.Name) }).Where(p => p.a != null && !Special.IsMatch(p.s.Name) && !p.s.Name.EndsWith(" Source")).ToList();
        var options = new List<Tuple<Dictionary<string, double>, Worn, int, Owned, Aug>>();
        foreach (var g in x.Gear) {
            var item = Data.Find(g.Name);
            if (item == null) continue;
            // weapons take stat augs too, but only ones known to go in that hand
            bool hand = g.Base == "Primary" || g.Base == "Secondary";
            foreach (var slot in g.AugSlots) {
                var type = slot.Key <= item.AugTypes.Length ? item.AugTypes[slot.Key - 1] : "";
                if (type != "5" && type != "7" && type != "8") continue;
                bool empty = slot.Value == "Empty";
                var old = empty ? blank : Data.FindAug(slot.Value);
                if (old == null || Special.IsMatch(slot.Value)) continue;
                foreach (var p in spare) {
                    var a = p.a;
                    // where the slot types aren't on file: heroic-only augs go in type 5, augs with AC or HP in 7 or 8
                    if (!Fit.Listed(p.s.Name) && a.Raw != (type != "5")) continue;
                    if (a.Full && (!a.Slots.Contains(g.Base) || (a.Classes[0] != "*" && !a.Classes.Contains(cls)))) continue;
                    if ((a.Focus != "" || a.Effect != "") && (a.Focus != old.Focus || a.Effect != old.Effect)) continue;
                    if ((old.Focus != "" || old.Effect != "") && (a.Focus != old.Focus || a.Effect != old.Effect)) continue;
                    var fits = Fit.Check(p.s.Name, type, g.Base, cls, level);
                    if (fits == false || (hand && fits != true && !(a.Full && a.Slots.Contains(g.Base)))) continue;
                    // without full data, compare only the stats both augs have
                    IEnumerable<string> keys;
                    if (empty || (old.Full && a.Full)) keys = Data.Keys;
                    else if (a.S.ContainsKey(main) && old.S.ContainsKey(main)) keys = Data.Keys.Where(k => a.S.ContainsKey(k) && old.S.ContainsKey(k));
                    else continue;
                    if (goals != null) keys = keys.Concat(new[] { "hcha" });
                    options.Add(Tuple.Create(keys.ToDictionary(k => k, k => (double)(a.Get(k) - old.Get(k))), g, slot.Key, p.s, a));
                }
            }
        }
        var list = new List<AugSwap>();
        var usedSlot = new HashSet<string>(); var used = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var names = new HashSet<string>(x.Gear.SelectMany(g => g.Augs), StringComparer.OrdinalIgnoreCase);
        var lores = new HashSet<string>(names.Select(n => Data.FindAug(n)).Where(a => a != null && a.Lore != "").Select(a => a.Lore));
        foreach (var n in names) { var group = Fit.Lore(n, ""); if (group != "") lores.Add(group); }
        var totals = goals != null ? HeroicTotals(x) : Totals(x);
        if (goals != null) foreach (var k in Goals.Keys) totals[k] += goals.Extra[k];
        Action<Tuple<Dictionary<string, double>, Worn, int, Owned, Aug>, double> take = (o, score) => {
            int taken; used.TryGetValue(o.Item4.Name, out taken); used[o.Item4.Name] = taken + 1;
            var lore = Fit.Lore(o.Item4.Name, o.Item5.Lore);
            // every stat that changes: the biggest gains first, then what goes down
            var points = o.Item1.ToDictionary(c => c.Key, c => c.Key == "hcha" ? 0 : Scoring.Worth(cls, c.Key, totals[c.Key], totals[c.Key] + c.Value, AttackCap));
            var moved = o.Item1.Keys.Where(k => o.Item1[k] != 0).OrderBy(k => o.Item1[k] < 0).ThenByDescending(k => Math.Abs(points[k])).ToList();
            Add(totals, o.Item1); names.Add(o.Item4.Name); if (lore != "") lores.Add(lore);
            var was = o.Item2.AugSlots[o.Item3]; var before = Data.FindAug(was);
            var worn = Data.Find(o.Item2.Name);
            var changes = moved.Select(k => new StatChange { Key = k, Old = before == null ? 0 : before.Get(k), New = o.Item5.Get(k) }).ToList();
            if (o.Item1.ContainsKey("hp") && o.Item1.ContainsKey("hsta"))
                TotalHp.Put(changes, before == null ? 0 : before.Get("hp"), before == null ? 0 : before.Get("hsta"), o.Item5.Get("hp"), o.Item5.Get("hsta"));
            list.Add(new AugSwap { Unsure = Fit.Check(o.Item4.Name, o.Item3 <= worn.AugTypes.Length ? worn.AugTypes[o.Item3 - 1] : "", o.Item2.Base, cls, level) != true, Slot = o.Item2.Label, Old = was, New = o.Item4.Name, Where = copies[o.Item4.Name][taken].Where, Number = o.Item3,
                Gain = score, Changes = changes });
        };
        if (goals != null) {
            var offered = new List<Goals.Swap>();
            foreach (var o in options) {
                if ((!o.Item5.Full || o.Item5.Lore != "") && names.Contains(o.Item4.Name)) continue;
                var replaced = o.Item2.AugSlots[o.Item3]; var outgoing = Data.FindAug(replaced);
                var lore = Fit.Lore(o.Item4.Name, o.Item5.Lore);
                if (lore != "" && lores.Contains(lore) && lore != Fit.Lore(replaced, outgoing == null ? "" : outgoing.Lore)) continue;
                offered.Add(new Goals.Swap { Change = o.Item1, Slot = o.Item2.Label + "/" + o.Item3, Name = o.Item4.Name, Lore = lore, Copies = copies[o.Item4.Name].Count,
                    Single = !o.Item5.Full || o.Item5.Lore != "", Empty = replaced == "Empty", Tag = o });
            }
            foreach (var pick in goals.Solve(totals, offered)) take((Tuple<Dictionary<string, double>, Worn, int, Owned, Aug>)pick.Tag, 0);
            return list;
        }
        while (options.Count > 0) {
            // best swap left, scored against what you'd be wearing after the ones already picked
            var next = options.Select(c => new { c, score = Scoring.AttackOverDex(cls, totals, c.Item1, AttackCap) ? 0 : Scoring.SwapScore(cls, totals, c.Item1, AttackCap) })
                // filling an empty slot moves nothing, so any gain counts there; a distiller swap has to be worth something
                .Where(p => p.score > 0 && (p.score >= AugCutoff(cls) || p.c.Item2.AugSlots[p.c.Item3] == "Empty"))
                .OrderByDescending(p => p.score).FirstOrDefault();
            if (next == null) break;
            var o = next.c; options.Remove(o);
            var id = o.Item2.Label + "/" + o.Item3;
            int taken; used.TryGetValue(o.Item4.Name, out taken);
            if (usedSlot.Contains(id) || taken >= copies[o.Item4.Name].Count) continue;
            // without full data I can't tell if a second copy is allowed
            if ((!o.Item5.Full || o.Item5.Lore != "") && names.Contains(o.Item4.Name)) continue;
            var lore = Fit.Lore(o.Item4.Name, o.Item5.Lore);
            // an aug may replace another of its own lore group
            var replaced = o.Item2.AugSlots[o.Item3]; var outgoing = Data.FindAug(replaced);
            if (lore != "" && lores.Contains(lore) && lore != Fit.Lore(replaced, outgoing == null ? "" : outgoing.Lore)) continue;
            usedSlot.Add(id); take(o, next.score);
        }
        return list;
    }
}
