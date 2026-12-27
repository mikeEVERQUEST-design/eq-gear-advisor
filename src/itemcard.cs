using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

// Everything the game's item window shows about one item, by the id in the inventory file. From details.tsv.gz
// (built from the items.sodeq.org list by mkdetails.py).
static class ItemDetails {
    // one array per column, and which place in them each item id has
    static Dictionary<int, int> rows; static Dictionary<string, int> column; static string[][] table;

    static void Load() {
        if (rows != null) return;
        using (var s = new GZipStream(Assembly.GetExecutingAssembly().GetManifestResourceStream("details.tsv.gz"), CompressionMode.Decompress))
        using (var sr = new StreamReader(s, Encoding.UTF8)) {
            var head = sr.ReadLine().Split('\t'); column = new Dictionary<string, int>();
            for (int i = 0; i < head.Length; i++) column[head[i]] = i;
            table = new string[head.Length][];
            for (int i = 0; i < head.Length; i++) table[i] = sr.ReadLine().Split('\t');
        }
        var found = new Dictionary<int, int>(); var ids = table[column["id"]];
        for (int r = 0; r < ids.Length; r++) { int id; if (int.TryParse(ids[r], out id)) found[id] = r; }
        rows = found;
    }

    public class Info {
        readonly int row;
        public Info(int at) { row = at; }
        public string S(string name) { int i; return column.TryGetValue(name, out i) && row < table[i].Length ? table[i][row] : ""; }
        public int N(string name) { int v; int.TryParse(S(name), out v); return v; }
    }

    public static Info Find(int id) { Load(); int at; return id > 0 && rows.TryGetValue(id, out at) ? new Info(at) : null; }
}

// Effect names and descriptions, read from the player's own spells_us.txt and dbstr_us.txt. Nothing is copied or changed.
static class SpellText {
    class Spell { public int Id, DescId, MaxTargets, Range, MaxHits, Hate, HateMod, Recourse, Calc, Max; public string Name; public int[][] Slots; }
    static string folder;
    static readonly Dictionary<int, Spell> spells = new Dictionary<int, Spell>();
    static readonly Dictionary<int, string> descriptions = new Dictionary<int, string>(), slotTypes = new Dictionary<int, string>();
    static readonly HashSet<int> asked = new HashSet<int>();

    static int Int(string s) { long v; long.TryParse(s, out v); return (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, v)); }

    public static void SetFolder(string eq) {
        if (folder == eq) return;
        folder = eq; spells.Clear(); descriptions.Clear(); slotTypes.Clear(); asked.Clear();
    }

    static IEnumerable<string> Lines(string name) {
        var path = folder == null ? null : Path.Combine(folder, name);
        if (path == null || !File.Exists(path)) yield break;
        using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        using (var sr = new StreamReader(fs, Encoding.GetEncoding(28591))) { string l; while ((l = sr.ReadLine()) != null) yield return l; }
    }

    // reads the named spells, then whatever their descriptions point at, then the texts
    public static void Need(IEnumerable<int> ids) {
        var want = new HashSet<int>(ids.Where(i => i > 0 && !asked.Contains(i)));
        if (want.Count == 0 && asked.Count > 0) return;
        try {
            bool first = asked.Count == 0;
            for (int round = 0; round < 3 && (want.Count > 0 || first && round == 0); round++) {
                var got = new List<Spell>();
                foreach (var line in Lines("spells_us.txt")) {
                    int cut = line.IndexOf('^'); if (cut < 1) continue;
                    int id = Int(line.Substring(0, cut)); if (!want.Contains(id)) continue;
                    var f = line.Split('^'); if (f.Length < 110) continue;
                    var s = new Spell { Id = id, Name = f[1].Trim(), Range = Int(f[4]), Calc = Int(f[11]), Max = Int(f[12]), Recourse = Int(f[81]), DescId = Int(f[85]), HateMod = Int(f[92]), Hate = Int(f[99]), MaxHits = Int(f[102]), MaxTargets = f.Length > 142 ? Int(f[142]) : 0, Slots = new int[13][] };
                    foreach (var part in f[f.Length - 1].Split('$')) {
                        var v = part.Split('|'); if (v.Length < 6) continue;
                        int n = Int(v[0]); if (n >= 1 && n <= 12) s.Slots[n] = new[] { Int(v[1]), Int(v[2]), Int(v[3]), Int(v[4]), Int(v[5]) };
                    }
                    spells[id] = s; got.Add(s);
                }
                foreach (var i in want) asked.Add(i);
                var wanted = new HashSet<string>(got.Where(s => s.DescId > 0).Select(s => s.DescId.ToString()));
                foreach (var line in Lines("dbstr_us.txt")) {
                    var f = line.Split('^'); if (f.Length < 3) continue;
                    if (f[1] == "6" && wanted.Contains(f[0])) descriptions[Int(f[0])] = f[2];
                    else if (first && f[1] == "16") slotTypes[Int(f[0])] = f[2].Trim();
                }
                first = false;
                // spells mentioned inside the descriptions
                var next = new HashSet<int>();
                foreach (var s in got) {
                    string d; if (!descriptions.TryGetValue(s.DescId, out d)) continue;
                    foreach (Match m in Regex.Matches(d, @"\*(\d+)")) next.Add(Int(m.Groups[1].Value));
                    foreach (Match m in Regex.Matches(d, @"\*[#\$@](\d+)")) { var slot = Slot(s, Int(m.Groups[1].Value)); if (slot != null) foreach (var v in new[] { slot[1], slot[2], slot[4] }) next.Add(v); }
                    if (s.Recourse > 0) next.Add(s.Recourse);
                }
                want = new HashSet<int>(next.Where(i => i > 0 && !asked.Contains(i)));
            }
            asked.Add(0);
        } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    public static string Name(int id) { Spell s; return spells.TryGetValue(id, out s) ? s.Name : null; }
    public static string SlotType(int type) { string t; return slotTypes.TryGetValue(type, out t) ? t : null; }

    static int[] Slot(Spell s, int n) { return n >= 1 && n <= 12 ? s.Slots[n] : null; }

    // the description with its numbers filled in, or null when the game files don't have it
    public static string Describe(int id, int level) {
        Spell s; string d;
        if (!spells.TryGetValue(id, out s) || !descriptions.TryGetValue(s.DescId, out d)) return null;
        d = Regex.Replace(d, "<br>", "\n", RegexOptions.IgnoreCase);
        d = Regex.Replace(d, "<[^>\n]+>", "");
        d = Regex.Replace(d, @"\s([#\$@]\d+(?:%N|\+G))", m => " *" + m.Groups[1].Value);
        return Regex.Replace(d, @"([\*\+\$#@%][^\s\.,\)<>\-s]+(?<!%))", m => Token(m.Groups[1].Value, s, level, 0) ?? m.Groups[1].Value).Trim();
    }

    static string Time(float seconds) {
        if (seconds < 120) return seconds.ToString("0.##") + " seconds";
        if (seconds < 7200) return (seconds / 60f).ToString("0.#") + " minutes";
        return (seconds / 3600f).ToString("0.#") + " hours";
    }
    static int Ticks(int calc, int max, int level) {
        int v;
        switch (calc) {
            case 0: v = 0; break;
            case 1: case 12: v = Math.Max(1, level / 2); break;
            case 2: v = Math.Max(6, level / 2 + 5); break;
            case 3: v = level * 30; break;
            case 4: v = 50; break;
            case 5: v = 2; break;
            case 6: v = level / 2; break;
            case 7: v = level; break;
            case 8: v = level + 10; break;
            case 9: v = level * 2 + 10; break;
            case 10: v = level * 30 + 10; break;
            case 11: v = (level + 3) * 30; break;
            case 13: v = level * 4 + 10; break;
            case 14: v = level * 5 + 10; break;
            case 15: v = (level * 5 + 50) * 2; break;
            case 50: v = 72000; break;
            case 3600: v = 3600; break;
            default: v = max; break;
        }
        return max > 0 && v > max ? max : v;
    }

    static string Token(string t, Spell s, int level, int depth) {
        if (depth > 4) return null;
        if (Regex.IsMatch(t, @"^\*@\D")) t = t.Substring(2);
        if (Regex.IsMatch(t, @"^\*[#\$@]\d+\+S$")) t = t.Substring(1);
        Spell other;
        if (t.StartsWith("*%R")) return spells.TryGetValue(s.Recourse, out other) ? Token(t.Substring(3), other, level, depth + 1) : null;
        var m = Regex.Match(t, @"^\*(\d+)");
        if (m.Success) return spells.TryGetValue(Int(m.Groups[1].Value), out other) ? Token(t.Substring(m.Length), other, level, depth + 1) : null;
        m = Regex.Match(t, @"^\*([#\$@])(\d+)");
        if (m.Success) {
            var slot = Slot(s, Int(m.Groups[2].Value)); if (slot == null) return null;
            int id = m.Groups[1].Value == "#" ? slot[1] : m.Groups[1].Value == "$" ? slot[2] : slot[4];
            return spells.TryGetValue(id, out other) ? Token(t.Substring(m.Length), other, level, depth + 1) : null;
        }
        m = Regex.Match(t, @"^([#\$@])(\d+)");
        if (m.Success) {
            var slot = Slot(s, Int(m.Groups[2].Value)); if (slot == null) return null;
            char kind = m.Groups[1].Value[0]; int spa = slot[0];
            double v = kind == '#' ? slot[1] : kind == '$' ? slot[2] : slot[4];
            if (v <= int.MinValue || v >= int.MaxValue) v = 0;
            if ((spa == 1 || spa == 11) && kind == '#' && slot[4] > 0) v = slot[4];
            if (spa == 11) v -= 100;
            else if (spa == 63) v += 40;
            else if (spa == 21 || spa == 64) { if (kind != '@') v /= 1000; }
            else if (spa == 143 || spa == 144 || spa == 310 || spa == 511) v /= 1000;
            else if (spa == 214 || spa >= 513 && spa <= 518 || spa == 522 || spa == 523) v /= 100;
            else if (spa == 440) { if (kind == '$') v /= 10; }
            else if (spa == 278) { if (kind == '#') v /= 10; }
            else if (spa == 457 || spa == 525 || spa == 526) { if (kind != '@') v /= 10; }
            else if (spa == 178 || spa == 182) v /= 10;
            else if (spa == 118) v *= 10;
            else if (spa == 210) v *= 12;
            else if (spa == 287) v *= 6;
            return Math.Abs(v).ToString("0.###") + t.Substring(m.Length);
        }
        if (t == "%z" || t == "%Z") return Time(Ticks(s.Calc, s.Max, level) * 6);
        if (t == "%n" || t == "%N" || t == "+G") return s.Name;
        if (t == "%T") return s.MaxTargets.ToString();
        if (t == "%J") return s.Range.ToString();
        if (t == "%L") return s.MaxHits.ToString();
        if (t == "%H") return Math.Abs(s.Hate).ToString();
        if (t == "%M") return Math.Abs(s.HateMod).ToString();
        return null;
    }
}

// The game's item window, drawn inside the slot details: the item with its augs added in.
class ItemCard {
    class Effect { public string Label, Name, Extra, From; public int Spell; public bool Open; public Rectangle Hit; }
    readonly Worn gear; readonly ItemDetails.Info item; readonly int level; readonly IconStore icons;
    readonly List<KeyValuePair<int, ItemDetails.Info>> augs = new List<KeyValuePair<int, ItemDetails.Info>>();
    readonly List<Effect> effects = new List<Effect>();
    static readonly Color Back = Color.FromArgb(238, 17, 19, 32), Edge = Color.FromArgb(120, 104, 70), Name_ = Color.FromArgb(40, 232, 72),
        Magic = Color.FromArgb(232, 70, 232), Heroic = Color.FromArgb(226, 182, 64), Luck = Color.FromArgb(70, 214, 224), Text_ = Color.FromArgb(234, 234, 238), Head = Color.FromArgb(246, 224, 80);

    public static ItemCard For(Worn g, string eqFolder, int level, IconStore icons) {
        var item = ItemDetails.Find(g.Id);
        return item == null ? null : new ItemCard(g, item, eqFolder, level, icons);
    }

    ItemCard(Worn g, ItemDetails.Info i, string eqFolder, int lvl, IconStore store) {
        gear = g; item = i; level = lvl > 0 ? lvl : 125; icons = store;
        foreach (var n in g.AugSlots.Keys.OrderBy(k => k)) {
            int id; var a = g.AugIds.TryGetValue(n, out id) ? ItemDetails.Find(id) : null;
            augs.Add(new KeyValuePair<int, ItemDetails.Info>(n, a));
        }
        SpellText.SetFolder(eqFolder);
        var all = new[] { item }.Concat(augs.Where(a => a.Value != null).Select(a => a.Value)).ToList();
        SpellText.Need(all.SelectMany(x => new[] { x.N("clickeffect"), x.N("focuseffect"), x.N("worneffect"), x.N("proceffect") }));
        foreach (var x in all) {
            var from = x == item ? "" : x.S("name");
            Add(x, "Effect", "clickeffect", "clickname", from);
            Add(x, "Combat Effect", "proceffect", "procname", from);
            Add(x, "Worn Effect", "worneffect", "wornname", from);
            Add(x, "Focus Effect", "focuseffect", "focusname", from);
        }
    }

    void Add(ItemDetails.Info x, string label, string idColumn, string nameColumn, string from) {
        int id = x.N(idColumn); if (id <= 0) return;
        var name = SpellText.Name(id) ?? (x.S(nameColumn) != "" ? x.S(nameColumn) : "spell " + id);
        var extra = "";
        if (label == "Effect") {
            extra = x.N("casttime") > 0 ? "Casting Time: " + (x.N("casttime") / 1000.0).ToString("0.0#") : "Instant";
            int wait = x.N("recastdelay");
            if (wait > 0) extra += ", Recast Delay: " + (wait >= 60 && wait % 60 == 0 ? wait / 60 + (wait == 60 ? " minute" : " minutes") : wait + " seconds");
        }
        effects.Add(new Effect { Label = label, Name = name, Extra = extra, From = from, Spell = id });
    }

    int Sum(string column) { return item.N(column) + augs.Where(a => a.Value != null).Sum(a => a.Value.N(column)); }

    static readonly string[] Sizes = { "TINY", "SMALL", "MEDIUM", "LARGE", "GIANT" };
    static readonly Dictionary<int, string> KnownTypes = new Dictionary<int, string> { { 3, "General: Spell Effect" }, { 5, "General: Multiple Stat" }, { 8, "General: Raid" }, { 22, "Luck" } };

    public bool Over(Point p) { return effects.Any(e => e.Hit.Contains(p)); }
    public bool Click(Point p) { var e = effects.FirstOrDefault(x => x.Hit.Contains(p)); if (e == null) return false; e.Open = !e.Open; return true; }

    // draws at (x0, y0), or only measures when g is null; returns the height
    public int Paint(Graphics g, int x0, int y0, int w) {
        Font body = Skin.Body(13.5), bold = Skin.Body(13.5, true), title = Skin.Body(14.5, true);
        int line = Skin.P(18), pad = Skin.P(12), x = x0 + pad, inner = w - pad * 2, y = y0;
        Action<string, Font, Color, int, int, int> put = (s, f, c, px, py, pw) => { if (g != null) Skin.Text(g, s, f, c, new Rectangle(px, py, pw, line), Skin.Left); };
        Action<string, Font, Color, int, int, int> right = (s, f, c, px, py, pw) => { if (g != null) Skin.Text(g, s, f, c, new Rectangle(px, py, pw, line), TextFormatFlags.Right); };
        Func<string, Font, int, int> wrapped = (s, f, width) => TextRenderer.MeasureText(s, f, new Size(width, 4000), Skin.Wrap | TextFormatFlags.NoPrefix).Height + Skin.P(2);

        if (g != null) {
            int h = Paint(null, x0, y0, w);
            using (var b = new SolidBrush(Back)) g.FillRectangle(b, x0, y0, w, h);
            using (var p = new Pen(Edge, Skin.P(1))) { g.DrawRectangle(p, x0, y0, w - 1, h - 1); g.DrawLine(p, x0, y0 + Skin.P(26), x0 + w - 1, y0 + Skin.P(26)); }
        }
        put("Description", bold, Head, x, y + Skin.P(5), inner);
        y += Skin.P(34);

        int iconSize = Skin.P(40);
        if (g != null) {
            var bmp = icons.Get(item.N("icon"));
            if (bmp != null) g.DrawImage(bmp, x, y, iconSize, iconSize);
            else using (var p = new Pen(Edge, 1)) g.DrawRectangle(p, x, y, iconSize, iconSize);
        }
        int tx = x + iconSize + pad, tw = inner - iconSize - pad;
        put(gear.Name + (augs.Any(a => a.Value != null) ? " (Augmented)" : ""), title, Name_, tx, y, tw); y += line;
        var flags = new List<string>();
        if (item.N("loregroup") != 0) flags.Add("Lore");
        if (item.N("loreequippedgroup") != 0) flags.Add("Lore Equipped");
        if (item.S("nodrop") == "0") flags.Add("No Trade");
        if (item.N("attunable") != 0) flags.Add("Attunable");
        if (item.N("heirloom") != 0) flags.Add("Heirloom");
        if (item.N("prestige") != 0) flags.Add("Prestige");
        if (flags.Count > 0) { put(string.Join(", ", flags.ToArray()), body, Text_, tx, y, tw); y += line; }
        put(gear.Base, body, Text_, tx, y, tw); y += line;
        y = Math.Max(y, y0 + Skin.P(34) + iconSize) + Skin.P(10);

        // size and level, then pools, then weapon numbers
        int col = inner / 3, gap = Skin.P(14);
        Action<int, int, string, string, Color> cell = (c, row, label, value, color) => {
            int cx = x + c * col, cy = y + row * line;
            put(label, body, color, cx, cy, col - gap); right(value, body, color, cx, cy, col - gap);
        };
        var left = new List<string[]> {
            new[] { "Size:", Sizes[Math.Max(0, Math.Min(4, item.N("size")))] }, new[] { "Weight:", (item.N("weight") / 10.0).ToString("0.0") } };
        if (item.N("favor") > 0) left.Add(new[] { "Tribute:", item.N("favor").ToString() });
        if (item.N("reclevel") > 0 || item.N("reqlevel") > 0) left.Add(new[] { "Rec Level:", Math.Max(item.N("reclevel"), item.N("reqlevel")).ToString() });
        if (item.N("reqlevel") > 0) left.Add(new[] { "Req Level:", item.N("reqlevel").ToString() });
        var middle = new[] { "AC ac", "HP hp", "Mana mana", "End endurance" }.Select(s => s.Split(' ')).Where(s => Sum(s[1]) != 0).Select(s => new[] { s[0] + ":", Sum(s[1]).ToString() }).ToList();
        var weapon = new List<string[]>();
        if (item.N("damage") > 0) { weapon.Add(new[] { "Base Dmg:", item.N("damage").ToString() }); weapon.Add(new[] { "Delay:", item.N("delay").ToString() }); }
        for (int r = 0; r < left.Count; r++) cell(0, r, left[r][0], left[r][1], Text_);
        for (int r = 0; r < middle.Count; r++) cell(1, r, middle[r][0], middle[r][1], Text_);
        for (int r = 0; r < weapon.Count; r++) cell(2, r, weapon[r][0], weapon[r][1], Text_);
        y += Math.Max(left.Count, middle.Count) * line + Skin.P(12);

        // attributes with heroic beside them, resists, then the rest
        int rows = 0;
        foreach (var s in new[] { "Strength str", "Stamina sta", "Intelligence int", "Wisdom wis", "Agility agi", "Dexterity dex", "Charisma cha" }.Select(s => s.Split(' '))) {
            int plain = Sum("a" + s[1]), hero = Sum("heroic_" + s[1]); if (plain == 0 && hero == 0) continue;
            int cy = y + rows++ * line, heroicWidth = Skin.P(40), cw = col - Skin.P(6);
            put(s[0] + ":", body, Text_, x, cy, cw); right(plain.ToString(), body, Text_, x, cy, cw - heroicWidth);
            if (hero != 0) put("+" + hero, body, Heroic, x + cw - heroicWidth + Skin.P(4), cy, heroicWidth + Skin.P(4));
        }
        int resists = 0;
        foreach (var s in new[] { "Magic mr", "Fire fr", "Cold cr", "Disease dr", "Poison pr", "Corrupt svcorruption" }.Select(s => s.Split(' ')))
            if (Sum(s[1]) != 0) cell(1, resists++, s[0] + ":", Sum(s[1]).ToString(), Text_);
        int other = 0;
        // each copy of an item rolls its own luck, so only the range is known
        int low = Sum("minluck"), high = Sum("maxluck");
        if (high > 0) cell(2, other++, "Luck:", low == high ? high.ToString() : low + "-" + high, Luck);
        foreach (var s in new[] { "Attack:attack", "HP Regen:regen", "Mana Regen:manaregen", "End Regen:enduranceregen", "Heal Amount:healamt", "Spell Dmg:spelldmg", "Clairvoyance:clairvoyance" }.Select(s => s.Split(':')))
            if (Sum(s[1]) != 0) cell(2, other++, s[0] + ":", Sum(s[1]).ToString(), Text_);
        y += Math.Max(rows, Math.Max(resists, other)) * line + Skin.P(12);

        // aug slots
        int small = Skin.P(22);
        foreach (var a in augs) {
            int number = a.Key, type = item.N("augslot" + number + "type");
            var kind = SpellText.SlotType(type); if (kind == null) KnownTypes.TryGetValue(type, out kind);
            var label = "Slot " + number + (type > 0 ? ", type " + type : "") + (kind == null ? "" : " (" + kind + ")") + ": ";
            var name = gear.AugSlots[number];
            if (g != null) {
                var bmp = a.Value == null ? null : icons.Get(a.Value.N("icon"));
                if (bmp != null) g.DrawImage(bmp, x, y, small, small);
                else using (var p = new Pen(Edge, 1)) g.DrawRectangle(p, x, y, small, small);
            }
            int lx = x + small + Skin.P(8), lw = inner - small - Skin.P(8);
            int used = TextRenderer.MeasureText(label, body, new Size(4000, line), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width + Skin.P(4);
            int nameWidth = TextRenderer.MeasureText(name, body, new Size(4000, line), TextFormatFlags.NoPrefix).Width;
            put(label, body, Text_, lx, y + Skin.P(2), lw);
            var tint = name == "Empty" ? Text_ : Magic; var shown = name == "Empty" ? "empty" : name;
            if (used + nameWidth <= lw) put(shown, body, tint, lx + used, y + Skin.P(2), lw - used);
            else { y += line; put(shown, body, tint, lx, y + Skin.P(2), lw); }
            y += small + Skin.P(5);
        }
        y += Skin.P(6);

        // effects: the name, with the full text under it once clicked
        foreach (var e in effects) {
            var label = e.Label + ": ";
            int used = TextRenderer.MeasureText(label, body, new Size(4000, line), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width + Skin.P(4);
            int nameWidth = TextRenderer.MeasureText(e.Name, bold, new Size(4000, line), TextFormatFlags.NoPrefix).Width;
            put(label, body, Text_, x, y, inner);
            put((e.Open ? "\u25BE " : "\u25B8 ") + e.Name, bold, Magic, x + used, y, inner - used);
            e.Hit = new Rectangle(x, y, Math.Min(inner, used + nameWidth + Skin.P(20)), line);
            y += line;
            var small_ = string.Join("  ", new[] { e.Extra == "" ? "" : "(" + e.Extra + ")", e.From == "" ? "" : "from " + e.From }.Where(s => s != "").ToArray());
            if (small_ != "") { var h = wrapped(small_, body, inner); if (g != null) Skin.Text(g, small_, body, Skin.Dim, new Rectangle(x, y, inner, h), Skin.Wrap); y += h; }
            if (e.Open) {
                var text = SpellText.Describe(e.Spell, level) ?? "No description found. It is read from spells_us.txt and dbstr_us.txt in your EverQuest folder.";
                var h = wrapped(text, body, inner - Skin.P(8));
                if (g != null) Skin.Text(g, text, body, Text_, new Rectangle(x + Skin.P(8), y + Skin.P(2), inner - Skin.P(8), h), Skin.Wrap);
                y += h + Skin.P(4);
            }
            y += Skin.P(6);
        }
        return y + Skin.P(8) - y0;
    }
}
