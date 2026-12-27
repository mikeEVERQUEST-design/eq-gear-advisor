using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

// The few AAs that change gear totals: ranks read from the log, or set by the player, saved for each character.
static class Aa {
    public class Def {
        public string Name, Note; public int Max;
        public bool Bought;      // MAX AA sets these; the rest come from achievements, account age or clicking items
        public string OnlyFor;
        public bool Casters;     // only for classes with mana
    }
    public static readonly Def[] All = {
        new Def { Name = "Enhanced Aggression", Max = 60, Bought = true, Note = "Attack cap +10 a rank" },
        new Def { Name = "General Sturdiness", Max = 100, Bought = true, Note = "90,000 HP at rank 100" },
        new Def { Name = "Natural Durability", Max = 34, Bought = true, Note = "34% more base HP at rank 34" },
        new Def { Name = "Mental Stamina", Max = 63, Bought = true, Casters = true, Note = "50,000 mana at rank 63 (seen on a caster)" },
        new Def { Name = "Armor of Wisdom", Max = 75, Bought = true, Note = "245 AC at rank 75 (seen on a caster)" },
        new Def { Name = "Sturdiness", Max = 19, Bought = true, OnlyFor = "WAR", Note = "at least 1,000 HP from rank 10" },
        new Def { Name = "Hero's Fortitude", Max = 122, Note = "Attack and Attack cap +10, some AC. From achievements" },
        new Def { Name = "Hero's Vitality", Max = 122, Note = "HP and mana +25. From achievements" },
        new Def { Name = "Veteran's Enhancement", Max = 1, Note = "HP and mana +250. From account age" },
        new Def { Name = "Item: Form of Endurance XXXV", Max = 1, Note = "1 if you have it: HP +3,300" },
        new Def { Name = "Item: Expanding Mind XXX", Max = 1, Casters = true, Note = "1 if you have it: mana +3,800" } };

    public static bool HasMana(string cls) { return !"WAR MNK ROG BER".Contains(cls); }

    // a missing name means the rank isn't known, which is not the same as 0
    public class Ranks {
        public bool MaxAll;
        public readonly Dictionary<string, int> Set = new Dictionary<string, int>(), Log = new Dictionary<string, int>();
        // the stretch of the log already searched: it is read newest first, so From works back to 0
        public long Read, From;
        public int? Of(Def d) { int v; if (MaxAll && d.Bought) return d.Max; if (Set.TryGetValue(d.Name, out v)) return v < 0 ? (int?)null : v; return Log.TryGetValue(d.Name, out v) ? v : (int?)null; }
        public void TakeLog(Ranks found) { Read = found.Read; From = found.From; Log.Clear(); foreach (var p in found.Log) Log[p.Key] = p.Value; }
        public int? Of(string name) { return Of(All.First(d => d.Name == name)); }
    }

    static string PathFor(string settings, string key) { return Path.Combine(settings, "aa_" + key + ".txt"); }

    public static Ranks Load(string settings, string key) {
        var r = new Ranks();
        try {
            foreach (var line in File.ReadAllLines(PathFor(settings, key))) {
                var f = line.Split('\t');
                if (f[0] == "max") r.MaxAll = true;
                else if (f[0] == "read2") long.TryParse(f[1], out r.Read);
                else if (f[0] == "from") long.TryParse(f[1], out r.From);
                else if (f.Length == 3) (f[0] == "set" ? r.Set : r.Log)[f[1]] = int.Parse(f[2]);
            }
        } catch { }
        return r;
    }

    public static void Save(string settings, string key, Ranks r) {
        var lines = new List<string>();
        if (r.MaxAll) lines.Add("max");
        lines.Add("read2\t" + r.Read);
        lines.Add("from\t" + r.From);
        lines.AddRange(r.Set.Select(p => "set\t" + p.Key + "\t" + p.Value));
        lines.AddRange(r.Log.Select(p => "log\t" + p.Key + "\t" + p.Value));
        try { Directory.CreateDirectory(settings); File.WriteAllLines(PathFor(settings, key), lines.ToArray()); } catch { }
    }

    static readonly Regex Gained = new Regex("\\] You have gained the ability \"(.+?)\" at a cost of");
    static readonly Regex Improved = new Regex("\\] You have improved (.+?) (\\d+) at a cost of");

    const int Step = 4 * 1024 * 1024;
    static readonly byte[] Mark = Encoding.ASCII.GetBytes("] You have ");

    // Highest rank bought per name. A log can be tens of gigabytes, so it is searched as raw bytes, newest first
    // (the latest ranks turn up soonest), and where it got to is kept, so stopping loses nothing.
    public static void ReadLog(string path, Ranks r, Func<bool> stop, Action report) {
        try {
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 16)) {
                long end = fs.Length;
                if (r.Read == 0 || end < r.Read) r.Read = r.From = end;
                var buffer = new byte[Step];
                // what the game has written since last time, overlapping a little in case a line was half written
                for (long at = Math.Max(0, r.Read - 512); r.Read < end && !stop(); at = r.Read - 512) {
                    int got = Fill(fs, at, buffer, (int)Math.Min(Step, end - at));
                    Search(buffer, 0, got, r);
                    r.Read = at + got;
                }
                long told = r.From;
                while (r.From > 0 && !stop()) {
                    long at = Math.Max(0, r.From - Step);
                    int got = Fill(fs, at, buffer, (int)(r.From - at)), first = 0;
                    // start on a whole line; the cut one is read with the stretch before it
                    if (at > 0) { int nl = Array.IndexOf(buffer, (byte)'\n', 0, got); if (nl >= 0 && nl + 1 < got) first = nl + 1; }
                    Search(buffer, first, got, r);
                    r.From = at + first;
                    if (told - r.From >= 128L * 1024 * 1024) { told = r.From; report(); }
                }
            }
        } catch { }
    }

    static int Fill(FileStream fs, long at, byte[] buffer, int count) {
        fs.Seek(at, SeekOrigin.Begin);
        int got = 0, n;
        while (got < count && (n = fs.Read(buffer, got, count - got)) > 0) got += n;
        return got;
    }

    static void Search(byte[] b, int from, int to, Ranks r) {
        // skips ahead by how far the byte under the end of the mark allows, so most of the log is never looked at
        var skip = new int[256];
        for (int i = 0; i < 256; i++) skip[i] = Mark.Length;
        for (int i = 0; i < Mark.Length - 1; i++) skip[Mark[i]] = Mark.Length - 1 - i;
        int last = Mark.Length - 1;
        for (int p = from; p + last < to; p += skip[b[p + last]]) {
            int j = last;
            while (j >= 0 && b[p + j] == Mark[j]) j--;
            if (j >= 0) continue;
            int open = p, close = p;
            while (open > from && b[open - 1] != '\n') open--;
            while (close < to && b[close] != '\n' && b[close] != '\r') close++;
            var line = Encoding.GetEncoding(28591).GetString(b, open, close - open);
            var m = Improved.Match(line); string name; int rank = 1;
            if (m.Success) { name = m.Groups[1].Value; int.TryParse(m.Groups[2].Value, out rank); }
            else { m = Gained.Match(line); if (!m.Success) continue; name = m.Groups[1].Value; }
            int had; if (All.Any(d => d.Name == name) && (!r.Log.TryGetValue(name, out had) || rank > had)) r.Log[name] = rank;
        }
    }

    public static int AttackCap(Ranks r) { return Scoring.AttackCap(r.Of("Enhanced Aggression"), r.Of("Hero's Fortitude")); }

    // Flat amounts. Where the value of a part-way rank isn't known, only what is known is counted.
    public static void Totals(Ranks r, string cls, out int hp, out int mana, out int ac) {
        Func<string, int> n = name => r.Of(name) ?? 0;
        int sturdy = n("General Sturdiness"), vitality = n("Hero's Vitality") * 25, veteran = n("Veteran's Enhancement") * 250;
        // Natural Durability on base HP; the Stamina part is already in the 16 HP a point
        int durable = n("Natural Durability") < 34 ? 0 : cls == "WAR" ? 1545 : "WIZ MAG ENC NEC DRU".Contains(cls) ? 1234 : 1390;
        hp = (sturdy >= 100 ? 90000 : Math.Min(sturdy, 20) * 100) + durable + (cls == "WAR" ? Math.Min(n("Sturdiness"), 10) * 100 : 0)
            + vitality + veteran + n("Item: Form of Endurance XXXV") * 3300;
        mana = !HasMana(cls) ? 0 : (n("Mental Stamina") >= 63 ? 50000 : 0) + vitality + veteran + n("Item: Expanding Mind XXX") * 3800;
        ac = (n("Armor of Wisdom") >= 75 ? 245 : 0) + (int)Math.Round(n("Hero's Fortitude") * 101 / 122.0);
    }
}

class AaForm : Form {
    readonly Aa.Ranks ranks; readonly string cls;
    readonly CheckBox max = new CheckBox { Text = "MAX AA: every AA you can buy is at its top rank", AutoSize = true };
    readonly List<Tuple<Aa.Def, TextBox, Label>> rows = new List<Tuple<Aa.Def, TextBox, Label>>();
    readonly Label sum = new Label { AutoSize = false };
    bool filling;
    string reading = "";
    public void FromLog(Aa.Ranks found, string progress) { reading = progress; ranks.TakeLog(found); Fill(); }

    public AaForm(string name, string cls, Aa.Ranks ranks) {
        this.ranks = ranks; this.cls = cls;
        Text = "AAs for " + name; BackColor = Color.FromArgb(24, 23, 28); ForeColor = Skin.Ink; Font = Skin.Body(13);
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterParent;
        max.Location = new Point(Skin.P(16), Skin.P(14)); max.Checked = ranks.MaxAll; Controls.Add(max);
        // EverQuest has no /outputfile for AAs, so say where the ranks come from
        Controls.Add(new Label { Text = "Tip: the game can't save your AAs to a file. Type /log on before you buy ranks and they are read from the log. For older ones, open the Alternate Advancement window in game and type the ranks here.",
            AutoSize = false, ForeColor = Skin.Gold, Font = Skin.Body(12), Bounds = new Rectangle(Skin.P(16), Skin.P(42), Skin.P(520), Skin.P(56)) });
        int y = Skin.P(104);
        foreach (var d in Aa.All.Where(a => (a.OnlyFor == null || a.OnlyFor == cls) && (!a.Casters || Aa.HasMana(cls)))) {
            Controls.Add(new Label { Text = d.Name, AutoSize = false, Bounds = new Rectangle(Skin.P(16), y, Skin.P(250), Skin.P(20)) });
            Controls.Add(new Label { Text = d.Note, AutoSize = false, ForeColor = Skin.Dim, Font = Skin.Body(11), Bounds = new Rectangle(Skin.P(16), y + Skin.P(20), Skin.P(330), Skin.P(18)) });
            var box = new TextBox { Bounds = new Rectangle(Skin.P(356), y + Skin.P(4), Skin.P(52), Skin.P(24)), MaxLength = 3, BackColor = Color.FromArgb(10, 9, 10), ForeColor = Skin.Ink, BorderStyle = BorderStyle.FixedSingle };
            var from = new Label { AutoSize = false, ForeColor = Skin.Dim, Font = Skin.Body(11), Bounds = new Rectangle(Skin.P(416), y + Skin.P(7), Skin.P(120), Skin.P(20)) };
            var def = d;
            box.TextChanged += (s, e) => {
                if (filling) return;
                int v; if (int.TryParse(box.Text, out v)) ranks.Set[def.Name] = Math.Max(0, Math.Min(def.Max, v)); else if (box.Text.Trim() == "") { ranks.Set.Remove(def.Name); }
                Describe();
            };
            box.Leave += (s, e) => Fill();
            rows.Add(Tuple.Create(d, box, from)); Controls.Add(box); Controls.Add(from); y += Skin.P(42);
        }
        sum.Bounds = new Rectangle(Skin.P(16), y + Skin.P(4), Skin.P(520), Skin.P(84)); Controls.Add(sum);
        var ok = new Button { Text = "Save", DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, Bounds = new Rectangle(Skin.P(432), y + Skin.P(92), Skin.P(104), Skin.P(30)) };
        Controls.Add(ok); AcceptButton = ok;
        ClientSize = new Size(Skin.P(552), y + Skin.P(134));
        max.CheckedChanged += (s, e) => { ranks.MaxAll = max.Checked; Fill(); };
        Fill();
    }

    void Fill() {
        filling = true;
        foreach (var r in rows) {
            var v = ranks.Of(r.Item1);
            r.Item2.Text = v == null ? "" : v.ToString();
            r.Item2.Enabled = !(ranks.MaxAll && r.Item1.Bought);
            r.Item3.Text = ranks.MaxAll && r.Item1.Bought ? "max" : ranks.Set.ContainsKey(r.Item1.Name) ? "set by you" : v != null ? "from log" : "not set";
        }
        filling = false; Describe();
    }

    void Describe() {
        int hp, mana, ac; Aa.Totals(ranks, cls, out hp, out mana, out ac);
        sum.Text = "Counted: HP +" + hp.ToString("N0") + (Aa.HasMana(cls) ? ", mana +" + mana.ToString("N0") : "") + ", AC +" + ac.ToString("N0") + ". Attack from items counts up to " + Aa.AttackCap(ranks).ToString("N0")
            + (reading != "" ? ".\r\n" + reading : "")
            + ".\r\nLeave a box empty if you don't know it. Part-way ranks count only where their value is known.";
    }
}
