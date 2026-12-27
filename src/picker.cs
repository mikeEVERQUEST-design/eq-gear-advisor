using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Linq;
using System.Windows.Forms;

// The aug picker: a copy of the worn gear where any aug can be tried in any slot, with the stats worked out as you go.
// Nothing here touches the game or the advice in the main window.
class AugPicker : Form {
    readonly Export worn; readonly string cls; readonly int level;
    Export trial;
    class Box { public Worn Gear; public int Number; public string Type; public TextBox Text; public Label Note; }
    readonly List<Box> boxes = new List<Box>();
    readonly Panel gear = new Panel { AutoScroll = true };
    readonly ListBox found = new ListBox { Visible = false, BorderStyle = BorderStyle.FixedSingle, IntegralHeight = false };
    readonly Label[] heads = new Label[4];
    readonly List<Label[]> cells = new List<Label[]>();
    readonly Label effects = new Label(), count = new Label();
    readonly Panel side = new Panel();
    Box editing; bool filling;
    // every other aug in the game, for trying on only: the advice never sees these
    static Dictionary<string, Aug> more;
    static Dictionary<string, Aug> More {
        get {
            if (more != null) return more;
            more = new Dictionary<string, Aug>(StringComparer.OrdinalIgnoreCase);
            var slots = "Charm Ear Head Face Ear Neck Shoulders Arms Back Wrist Wrist Range Hands Primary Secondary Fingers Fingers Chest Legs Feet Waist Power_Source Ammo".Split(' ');
            var classes = "WAR CLR PAL RNG SHD DRU MNK BRD ROG SHM NEC WIZ MAG ENC BST BER".Split(' ');
            using (var s = new GZipStream(Assembly.GetExecutingAssembly().GetManifestResourceStream("more-augs.tsv.gz"), CompressionMode.Decompress))
            using (var sr = new StreamReader(s, Encoding.UTF8)) {
                string line;
                while ((line = sr.ReadLine()) != null) {
                    var f = line.Split('\t');
                    long where = long.Parse(f[1]), kinds = long.Parse(f[3]); int who = int.Parse(f[2]), at = 5;
                    var a = new Aug {
                        Slots = slots.Where((n, i) => (where >> i & 1) != 0).Select(n => n.Replace('_', ' ')).Distinct().ToArray(),
                        Classes = (who & 65535) == 65535 ? new[] { "*" } : classes.Where((c, i) => (who >> i & 1) != 0).ToArray(),
                        Types = Enumerable.Range(0, 32).Where(i => (kinds >> i & 1) != 0).Select(i => (i + 1).ToString()).ToArray(),
                        Level = int.Parse(f[4]) };
                    foreach (var k in Data.Keys) a.S[k] = int.Parse(f[at++]);
                    a.S["hcha"] = int.Parse(f[at++]);
                    a.Focus = f[at]; a.Effect = string.Join(" ", new[] { f[at + 1], f[at + 2] }.Where(t => t != "").ToArray());
                    more[f[0]] = a;
                }
            }
            return more;
        }
    }
    // an exact name wins over a shorter one the advice data knows
    static Aug Find(string name) { Aug a; return Data.Augs.TryGetValue(name, out a) || More.TryGetValue(name, out a) ? a : Data.FindAug(name); }

    static Dictionary<string, double> Totals(Export x) {
        var keys = Data.Keys.Concat(new[] { "hcha" }).ToArray();
        var d = keys.ToDictionary(k => k, k => Trophies.Of(k));
        foreach (var g in x.Gear) {
            var it = Data.Find(g.Name); var augs = g.Augs.Select(n => Find(n)).Where(a => a != null).ToList();
            foreach (var k in keys) { int v = 0; if (it != null) it.S.TryGetValue(k, out v); d[k] += v + augs.Sum(a => a.Get(k)); }
        }
        return d;
    }

    static readonly string[] Stats = "hstr hsta hagi hdex hwis hint hcha thp hp ac atk spell_damage heal_amount".Split(' ');

    static Label Text_(string text, Color color, float size, bool bold = false) {
        return new Label { Text = text, ForeColor = color, Font = Skin.Body(size, bold), AutoEllipsis = true, UseMnemonic = false };
    }
    static void Place(Control parent, Control c, int x, int y, int w, int h) { c.Bounds = new Rectangle(Skin.P(x), Skin.P(y), Skin.P(w), Skin.P(h)); parent.Controls.Add(c); }

    public AugPicker(string name, Export x, string cls, int level) {
        worn = x; this.cls = cls; this.level = level;
        Text = "Aug picker - " + name; BackColor = Color.FromArgb(24, 23, 28); ForeColor = Skin.Ink; Font = Skin.Body(13);
        StartPosition = FormStartPosition.CenterParent;
        var area = Screen.PrimaryScreen.WorkingArea;
        ClientSize = new Size(Math.Min(Skin.P(1060), area.Width - 16), Math.Min(Skin.P(760), area.Height - 48));
        MinimumSize = new Size(Math.Min(Skin.P(1060), area.Width), Math.Min(Skin.P(600), area.Height));

        var title = Text_("Try on any aug. Click a box and type part of its name.", Skin.Gold, 15, true);
        Place(this, title, 14, 10, 600, 24);
        var reset = new Button { Text = "Back to my gear", FlatStyle = FlatStyle.Flat };
        Place(this, reset, 530, 40, 160, 30);
        Place(this, count, 14, 46, 500, 22); count.ForeColor = Skin.Dim;
        Controls.Add(gear); Controls.Add(side); Controls.Add(found);
        found.BackColor = Color.FromArgb(10, 9, 10); found.ForeColor = Skin.Ink; found.Font = Skin.Body(13);

        int y = 4;
        foreach (var g in x.Gear.Where(g => g.AugSlots.Count > 0)) {
            var item = Data.Find(g.Name);
            Place(gear, Text_(g.Label + ": " + g.Name, Skin.Ink, 13.5f, true), 4, y, 650, 22); y += 24;
            foreach (var slot in g.AugSlots.OrderBy(p => p.Key)) {
                var type = item != null && slot.Key <= item.AugTypes.Length ? item.AugTypes[slot.Key - 1] : "";
                var b = new Box { Gear = g, Number = slot.Key, Type = type, Text = new TextBox { BorderStyle = BorderStyle.FixedSingle, BackColor = Color.FromArgb(10, 9, 10), ForeColor = Skin.Ink }, Note = Text_("", Skin.Dim, 11) };
                Place(gear, Text_("slot " + slot.Key + (type == "" || type == "0" ? "" : ", type " + type), Skin.Dim, 12), 16, y + 3, 110, 20);
                Place(gear, b.Text, 128, y, 310, 24);
                var clear = new Button { Text = "X", FlatStyle = FlatStyle.Flat, TabStop = false, Font = Skin.Body(11) };
                Place(gear, clear, 442, y, 28, 24);
                Place(gear, b.Note, 478, y + 4, 180, 20);
                var box = b;
                clear.Click += (s, e) => { Hide_(); Put(box, "Empty"); };
                b.Text.Enter += (s, e) => { editing = box; BeginInvoke((Action)(() => box.Text.SelectAll())); };
                b.Text.TextChanged += (s, e) => { if (!filling && box.Text.Focused) { editing = box; Search(); } };
                b.Text.KeyDown += Keyed;
                b.Text.Leave += (s, e) => BeginInvoke((Action)(() => { if (!found.Focused && editing == box && !box.Text.Focused) Hide_(); if (!found.Focused) Show_(box); }));
                boxes.Add(b); y += 28;
            }
            y += 8;
        }
        if (boxes.Count == 0) Place(gear, Text_("No aug slots are listed in your inventory file.", Skin.Dim, 14), 4, 4, 500, 24);

        string[] titles = { "Stat", "Now", "Tried on", "Change" }; int[] at = { 0, 110, 180, 260 };
        for (int i = 0; i < 4; i++) { heads[i] = Text_(titles[i], Skin.Gold, 12.5f, true); Place(side, heads[i], at[i], 0, 70, 22); }
        for (int r = 0; r < Stats.Length; r++) {
            var row = new Label[4];
            for (int i = 0; i < 4; i++) { row[i] = Text_(i == 0 ? Rules.Labels[Stats[r]] : "", Skin.Ink, 13, i != 1); Place(side, row[i], at[i], 28 + r * 26, i == 0 ? 108 : 68, 22); }
            cells.Add(row);
        }
        Place(side, effects, 0, 28 + Stats.Length * 26 + 10, 340, 230); effects.Font = Skin.Body(12); effects.ForeColor = Skin.Dim; effects.UseMnemonic = false;

        found.MouseUp += (s, e) => { int i = found.IndexFromPoint(e.Location); if (i >= 0) Choose((Match)found.Items[i]); };
        found.KeyDown += Keyed;
        gear.Scroll += (s, e) => Hide_();
        reset.Click += (s, e) => { Hide_(); Start(); };
        Shown += (s, e) => { Native.DarkTitleBar(Handle); reset.Focus(); };
        Start(); OnResize(EventArgs.Empty);
    }

    protected override void OnResize(EventArgs e) {
        base.OnResize(e);
        if (side == null || gear == null) return;
        gear.SetBounds(Skin.P(10), Skin.P(78), ClientSize.Width - Skin.P(380), ClientSize.Height - Skin.P(86));
        side.SetBounds(ClientSize.Width - Skin.P(354), Skin.P(78), Skin.P(344), ClientSize.Height - Skin.P(86));
        found.Visible = false;
    }

    void Start() {
        trial = Advisor.After(worn, new List<AugSwap>());
        foreach (var b in boxes) b.Gear = trial.Gear.First(g => g.Label == b.Gear.Label);
        foreach (var b in boxes) Show_(b);
        Update_();
    }
    void Show_(Box b) {
        filling = true; var now = b.Gear.AugSlots[b.Number]; var text = now == "Empty" ? "" : now; if (b.Text.Text != text) b.Text.Text = text; filling = false;
    }

    class Match { public string Name; public bool Fits; public override string ToString() { return Fits ? Name : Name + "   (doesn't fit this slot)"; } }

    bool Fits(string name, Box b) {
        var a = Find(name);
        if (a == null) return false;
        if (!Data.Augs.ContainsKey(name) && More.ContainsKey(name)) { if (level > 0 && a.Level > level) return false; }
        else if (Fit.Check(name, b.Type, b.Gear.Base, cls, level) == false) return false;
        if (a.Types != null && a.Types.Length > 0 && b.Type != "" && !a.Types.Contains(b.Type)) return false;
        return !a.Full || (a.Slots.Contains(b.Gear.Base) && (a.Classes.Contains("*") || a.Classes.Contains(cls)));
    }

    void Search() {
        var typed = editing.Text.Text.Trim();
        if (typed == "") { Hide_(); return; }
        var words = typed.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        // every typed word somewhere in the name; augs that fit come first, then names that start with what was typed
        var all = Data.Augs.Keys.Concat(More.Keys.Where(n => !Data.Augs.ContainsKey(n))).Where(n => words.All(w => n.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0))
            .Select(n => new Match { Name = n, Fits = Fits(n, editing) })
            .OrderByDescending(m => m.Fits).ThenByDescending(m => m.Name.StartsWith(typed, StringComparison.OrdinalIgnoreCase)).ThenBy(m => m.Name).ToList();
        count.Text = all.Count == 0 ? "No aug has that in its name." : all.Count.ToString("N0") + " augs match" + (all.Count > 100 ? ", showing 100. Keep typing." : ".");
        if (all.Count == 0) { found.Visible = false; return; }
        found.BeginUpdate(); found.Items.Clear(); foreach (var m in all.Take(100)) found.Items.Add(m); found.EndUpdate();
        var p = PointToClient(editing.Text.Parent.PointToScreen(editing.Text.Location));
        int height = Math.Min(Skin.P(260), found.Items.Count * found.ItemHeight + Skin.P(6)), below = p.Y + editing.Text.Height;
        found.SetBounds(p.X, below + height > ClientSize.Height ? Math.Max(0, p.Y - height) : below, Skin.P(540), height);
        found.SelectedIndex = 0; found.Visible = true; found.BringToFront();
    }
    void Hide_() { found.Visible = false; }

    void Keyed(object sender, KeyEventArgs e) {
        if (e.KeyCode == Keys.Escape) { Hide_(); if (editing != null) Show_(editing); }
        else if (found.Visible && (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up) && sender != found)
            found.SelectedIndex = Math.Max(0, Math.Min(found.Items.Count - 1, found.SelectedIndex + (e.KeyCode == Keys.Down ? 1 : -1)));
        else if (e.KeyCode == Keys.Enter && found.Visible && found.SelectedItem != null) Choose((Match)found.SelectedItem);
        else if (e.KeyCode == Keys.Enter && editing != null && editing.Text.Text.Trim() == "") Put(editing, "Empty");
        else return;
        e.Handled = e.SuppressKeyPress = true;
    }

    void Choose(Match m) { if (editing == null) return; var b = editing; Hide_(); Put(b, m.Name); b.Text.Focus(); b.Text.SelectAll(); }

    void Put(Box b, string name) {
        var old = b.Gear.AugSlots[b.Number];
        if (old != "Empty") b.Gear.Augs.Remove(old);
        if (name != "Empty") b.Gear.Augs.Add(name);
        b.Gear.AugSlots[b.Number] = name;
        Show_(b); Update_();
    }

    static double Of(Dictionary<string, double> d, string k) {
        if (k == "thp") return d["hp"] + 16 * d["hsta"];
        double v; return d.TryGetValue(k, out v) ? v : 0;
    }

    void Update_() {
        var now = Totals(worn); var then = Totals(trial);
        for (int i = 0; i < Stats.Length; i++) {
            double a = Of(now, Stats[i]), z = Of(then, Stats[i]);
            cells[i][1].Text = a.ToString("N0"); cells[i][2].Text = z.ToString("N0");
            cells[i][3].Text = z == a ? "" : (z > a ? "+" : "") + (z - a).ToString("N0");
            cells[i][3].ForeColor = cells[i][2].ForeColor = z > a ? Skin.Best : z < a ? Skin.Bad : Skin.Ink;
        }
        // notes beside each changed slot, and the effects that come and go with them
        var tried = trial.Gear.SelectMany(g => g.Augs).ToList();
        var groups = tried.Select(n => new { n, g = Find(n) == null ? "" : Fit.Lore(n, Find(n).Lore) }).Where(p => p.g != "").GroupBy(p => p.g).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        foreach (var b in boxes) {
            var name = b.Gear.AugSlots[b.Number]; var was = worn.Gear.First(g => g.Label == b.Gear.Label).AugSlots[b.Number];
            var a = name == "Empty" ? null : Find(name);
            string note = name == was ? "" : "changed"; var color = Skin.Free;
            if (name != "Empty" && a == null) { note = "no stats on file"; color = Skin.Dim; }
            else if (name != was && a != null && !Fits(name, b)) { note = "doesn't fit this slot"; color = Skin.Bad; }
            else if (a != null && groups.Contains(Fit.Lore(name, a.Lore))) { note = "lore: only one can be worn"; color = Skin.Bad; }
            b.Note.Text = note; b.Note.ForeColor = color;
        }
        Func<Export, List<string>> notes = e => e.Gear.SelectMany(g => g.Augs).Select(n => Find(n)).Where(a => a != null).SelectMany(a => new[] { a.Focus, a.Effect }).Where(s => s != "").ToList();
        var had = notes(worn); var has = notes(trial);
        var gained = has.ToList(); foreach (var s in had) gained.Remove(s);
        var lost = had.ToList(); foreach (var s in has) lost.Remove(s);
        effects.Text = (gained.Count > 0 ? "Effects gained: " + string.Join(", ", gained.ToArray()) + "\r\n\r\n" : "") + (lost.Count > 0 ? "Effects lost: " + string.Join(", ", lost.ToArray()) + "\r\n\r\n" : "")
            + "Counted from worn gear, augs and ticked trophies. AAs, buffs and what a power source does to purity gear are not included.";
        int changed = boxes.Count(b => b.Gear.AugSlots[b.Number] != worn.Gear.First(g => g.Label == b.Gear.Label).AugSlots[b.Number]);
        count.Text = changed == 0 ? "This is what you are wearing now." : changed + (changed == 1 ? " slot changed." : " slots changed.");
    }
}
