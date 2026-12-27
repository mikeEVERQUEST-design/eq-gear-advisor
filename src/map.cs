using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

class SlotView { public string Item = "", Badge = "", Tip = ""; public int Icon, Kind; public Color Edge = Skin.None; }   // Kind: 0 not compared, 1 free, 2 to get, 3 best

class Deity {
    public string Name, Art; public Color Light;
    public static readonly Deity[] All = {
        D("Agnostic", "agnostic", 255, 236, 196), D("Bertoxxulous", "bertoxxulous", 150, 225, 90), D("Brell Serilis", "brell", 255, 180, 90), D("Bristlebane", "bristlebane", 205, 130, 255),
        D("Cazic-Thule", "cazic", 255, 70, 60), D("Erollisi Marr", "erollisi", 255, 130, 170), D("Innoruuk", "innoruuk", 190, 70, 200), D("Karana", "karana", 140, 195, 255),
        D("Mithaniel Marr", "mithaniel", 170, 205, 255), D("Prexus", "prexus", 60, 215, 215), D("Quellious", "quellious", 165, 240, 205), D("Rallos Zek", "rallos", 255, 100, 45),
        D("Rodcet Nife", "rodcet", 255, 220, 120), D("Solusek Ro", "solusek", 255, 145, 40), D("The Tribunal", "tribunal", 190, 205, 230), D("Tunare", "tunare", 110, 230, 110), D("Veeshan", "veeshan", 130, 165, 255) };
    static Deity D(string n, string a, int r, int g, int b) { return new Deity { Name = n, Art = "deity_" + a + ".png", Light = Color.FromArgb(r, g, b) }; }
    public static Deity Find(string n) { return All.FirstOrDefault(d => d.Name == n) ?? All[0]; }
}

// A picture as plain pixels, for the light renderer.
class Pixels {
    public int W, H; public int[] Px;
    public Pixels(Bitmap b) {
        W = b.Width; H = b.Height; Px = new int[W * H];
        var d = b.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
        for (int y = 0; y < H; y++) Marshal.Copy(new IntPtr(d.Scan0.ToInt64() + y * d.Stride), Px, y * W, W);
        b.UnlockBits(d);
    }
}

// The gear map. Slots are sunk into the stone, items float above them, and the deity emblem is the light:
// each frame works out how that light falls on the carved surface and where every rim and item throws its shadow.
class GearMap : Painted {
    static readonly object[][] Map = {
        new object[]{"Ear 1",0,0}, new object[]{"Head",1,0}, new object[]{"Face",2,0}, new object[]{"Ear 2",3,0},
        new object[]{"Chest",0,1}, new object[]{"Neck",3,1}, new object[]{"Arms",0,2}, new object[]{"Back",3,2},
        new object[]{"Waist",0,3}, new object[]{"Shoulders",3,3}, new object[]{"Wrist 1",0,4}, new object[]{"Wrist 2",3,4},
        new object[]{"Legs",0,5}, new object[]{"Hands",1,5}, new object[]{"Charm",2,5}, new object[]{"Feet",3,5},
        new object[]{"Fingers 1",1,6}, new object[]{"Fingers 2",2,6}, new object[]{"Power Source",3,6},
        new object[]{"Primary",0,7}, new object[]{"Secondary",1,7}, new object[]{"Range",2,7}, new object[]{"Ammo",3,7} };

    class Cell { public string Name; public SlotView View; public Rectangle Rim, Hole; public Pixels Icon, Badge; public float Lift; public float R, G, B; }

    public Dictionary<string, SlotView> Slots = new Dictionary<string, SlotView>();
    public List<StatBar> Bars = new List<StatBar>();
    public string Heading = "", Sub = "", Message = "", ClassTag = "";
    public Image Portrait, Crest;   // Crest: the guild's logo, shown in place of its text tag
    public IconStore Icons;
    public string Selected = "";
    public List<int> Ids = new List<int>();   // worn items and their augs, for the sheet down the left
    public Dictionary<string, double> Plus = new Dictionary<string, double>();   // AAs and trophies, by item column
    public string PlusNote = "";
    int SheetW { get { return Skin.P(226); } }
    public Deity God = Deity.All[0];
    // how the game treats each stat, by the name shown on the bar; a stat with no text gets no tooltip
    public static readonly Dictionary<string, string> StatHelp = new Dictionary<string, string>();
    // break numbers worth aiming for; a "WIZ/Heroic Int" entry wins over a plain "Heroic Int" one
    public static readonly Dictionary<string, string> StatTarget = new Dictionary<string, string>();
    string Help(string stat) {
        string text, goal;
        StatHelp.TryGetValue(stat, out text);
        if (!StatTarget.TryGetValue(ClassTag + "/" + stat, out goal)) StatTarget.TryGetValue(stat, out goal);
        if (text == null && goal == null) return "";
        return stat + (text == null ? "" : "\n" + text) + (goal == null ? "" : "\n\nAim for: " + goal);
    }
    readonly Dictionary<string, Rectangle> statRows = new Dictionary<string, Rectangle>();
    public event Action<string> SlotClicked;
    public event Action PortraitClicked, EmblemClicked;

    string hover = ""; bool dirty = true;
    readonly List<Cell> cells = new List<Cell>();
    int w, h; int[] stone, ink, frame; sbyte[] nx, ny; float[] shade; int sw, sh;
    Bitmap screen;
    Pixels emblem; string emblemKey = "";
    float time = 2, mouseX, mouseY, tiltX, tiltY, fade = 0;
    readonly ToolTip tip = new ToolTip { AutoPopDelay = 15000, InitialDelay = 300, OwnerDraw = true };

    public GearMap() {
        tip.Popup += (s, e) => { var z = TextRenderer.MeasureText(tip.GetToolTip(this), Skin.Body(13.5), new Size(Skin.P(420), 9999), Skin.Wrap | TextFormatFlags.NoPrefix); e.ToolTipSize = new Size(z.Width + Skin.P(26), z.Height + Skin.P(18)); };
        tip.Draw += (s, e) => {
            e.Graphics.Clear(Color.FromArgb(22, 21, 24)); var r = e.Bounds;
            using (var p = new Pen(Skin.Gold)) e.Graphics.DrawRectangle(p, 0, 0, r.Width - 1, r.Height - 1);
            using (var p = new Pen(Skin.GoldDark)) e.Graphics.DrawRectangle(p, 2, 2, r.Width - 5, r.Height - 5);
            Skin.Text(e.Graphics, e.ToolTipText, Skin.Body(13.5), Skin.Ink, new Rectangle(Skin.P(13), Skin.P(9), r.Width - Skin.P(20), r.Height), Skin.Wrap);
        };
    }

    // ---- layout ----
    int Head { get { return Skin.P(82); } }
    int Step { get { return (Height - Head - Skin.P(26)) / 8; } }
    int Box { get { return Math.Max(Skin.P(38), Math.Min(Step - Skin.P(19), Width / 7)); } }
    Rectangle SlotRect(int col, int row) { int s = Box, l = SheetW + Skin.P(32), r = Width - Skin.P(36) - s; return new Rectangle(l + (r - l) * col / 3, Head + row * Step, s, s); }
    Rectangle Middle { get { int a = SheetW + Skin.P(32) + Box + Skin.P(28); return new Rectangle(a, Head + Step + Skin.P(2), Width - Skin.P(36) - Box - Skin.P(28) - a, Step * 4 - Skin.P(8)); } }
    Rectangle PortraitRect { get { var c = Middle; int pw = Math.Min(c.Width * 46 / 100, c.Height * 4 / 5); return c; } }
    int EmblemSize { get { return Math.Min(Skin.P(104), Box * 3 / 2); } }
    PointF Lamp { get { return new PointF((SheetW + Width) / 2f + (float)Math.Sin(time * .55) * Skin.P(18), Head + Box * .52f + (float)Math.Sin(time * .83 + 1) * Skin.P(9)); } }
    float LampZ { get { return Skin.P(150) + (float)Math.Sin(time * .41 + 2) * Skin.P(34); } }

    string Hit(Point p) {
        var l = Lamp; float d = EmblemSize * .42f;
        if ((p.X - l.X) * (p.X - l.X) + (p.Y - l.Y) * (p.Y - l.Y) < d * d) return "emblem";
        foreach (var m in Map) { var r = SlotRect((int)m[1], (int)m[2]); r.Height += Skin.P(17); if (r.Contains(p)) return (string)m[0]; }
        foreach (var row in statRows) if (row.Value.Contains(p) && Help(row.Key) != "") return "stat:" + row.Key;
        return PortraitRect.Contains(p) ? "portrait" : "";
    }
    protected override void OnMouseMove(MouseEventArgs e) {
        mouseX = Width < 1 ? 0 : 2f * e.X / Width - 1; mouseY = Height < 1 ? 0 : 2f * e.Y / Height - 1;
        var n = Hit(e.Location);
        if (n != hover) {
            hover = n; Cursor = n == "" ? Cursors.Default : n.StartsWith("stat:") ? Cursors.Help : Cursors.Hand; SlotView v;
            tip.SetToolTip(this, n.StartsWith("stat:") ? Help(n.Substring(5)) : n == "portrait" ? "Click to set your own picture" : n == "emblem" ? God.Name + "\nClick to change deity" : Slots.TryGetValue(n, out v) ? v.Tip : "");
            Invalidate();
        }
        base.OnMouseMove(e);
    }
    protected override void OnMouseLeave(EventArgs e) { hover = ""; mouseX = mouseY = 0; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseClick(MouseEventArgs e) {
        var n = Hit(e.Location);
        if (n == "portrait") { if (PortraitClicked != null) PortraitClicked(); }
        else if (n == "emblem") { if (EmblemClicked != null) EmblemClicked(); }
        else if (n != "" && !n.StartsWith("stat:") && SlotClicked != null) SlotClicked(n);
        base.OnMouseClick(e);
    }
    protected override void OnResize(EventArgs e) { dirty = true; base.OnResize(e); }
    public void Rebuild() { dirty = true; Invalidate(); }

    public void Tick(float dt, bool alive) {
        if (alive) time += dt;
        tiltX += (mouseX - tiltX) * .16f; tiltY += (mouseY - tiltY) * .16f; if (fade < 1) fade = Math.Min(1, fade + dt * 1.6f);
        foreach (var c in cells) c.Lift += ((c.Name == hover ? 1f : c.Name == Selected ? .45f : 0f) - c.Lift) * .25f;
        Invalidate();
    }

    // ---- the still parts, repainted only when something changes ----
    static readonly TextFormatFlags Mid = Skin.Mid;
    void Paint0(Graphics g, bool withInk) {
        Skin.Quality(g);
        var all = new Rectangle(0, 0, w, h);
        Skin.Slice(g, this, all); Skin.Quality(g);
        using (var b = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillRectangle(b, all);
        foreach (var c in cells) {
            if (c.View.Kind > 0) { var k = c.Rim; k.Inflate(c.Rim.Width / 5, c.Rim.Width / 5); if (c.View.Kind == 1) Skin.Draw(g, Skin.Art("halo1.png"), k, .75f); }
            Skin.Draw(g, Skin.Art("slot" + c.View.Kind + ".png"), c.Rim);
        }
        DrawPortrait(g, PortraitRect);
        Skin.Nine(g, "frame.png", all, 150, Skin.P(78), false);
        if (!withInk) return;
        foreach (var c in cells) {
            var r = new Rectangle(c.Rim.X - Skin.P(26), c.Rim.Bottom + Skin.P(1), c.Rim.Width + Skin.P(52), Skin.P(16)); var s = r; s.Offset(Skin.P(1), Skin.P(1));
            var n = c.Name == "Power Source" ? "Power" : c.Name;
            Skin.Text(g, n, Skin.Body(12, c.Name == Selected), Color.Black, s, Mid); Skin.Text(g, n, Skin.Body(12, c.Name == Selected), c.Name == Selected ? Color.White : Skin.Ink, r, Mid);
        }
        var m = Middle; var p = PortraitRect; statRows.Clear();
        DrawSheet(g);
        if (Message != "") {
            var r = m; r.Inflate(0, -r.Height / 5);
            using (var br = new SolidBrush(Color.FromArgb(235, 14, 13, 15))) g.FillRectangle(br, r);
            Skin.Nine(g, "btn1.png", r, 40, Skin.P(20), false);
            Skin.Text(g, Message, Skin.Body(16), Skin.Ink, Rectangle.Inflate(r, -Skin.P(20), -Skin.P(24)), Skin.Wrap | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    void DrawPortrait(Graphics g, Rectangle r) {
        using (var b = new SolidBrush(Color.FromArgb(14, 14, 17))) g.FillRectangle(b, r);
        Image i = Portrait; if (i == null && ClassTag != "") i = Skin.Art("class_" + ClassTag + ".jpg");
        if (i != null) {
            double k = Math.Max((double)r.Width / i.Width, (double)r.Height / i.Height); float cw = (float)(r.Width / k), ch = (float)(r.Height / k);
            g.DrawImage(i, r, (i.Width - cw) / 2, Portrait != null ? 0 : (i.Height - ch) / 6, cw, ch, GraphicsUnit.Pixel);
        } else { int s = Math.Min(r.Width, r.Height) * 8 / 10; Skin.Draw(g, Skin.Art("crest.png"), new Rectangle(r.X + (r.Width - s) / 2, r.Y + (r.Height - s) / 2, s, s)); }
        Skin.Nine(g, "frame.png", Rectangle.Inflate(r, Skin.P(9), Skin.P(9)), 150, Skin.P(46), false);
    }

    void DrawSheet(Graphics g) {
        var back = new Rectangle(Skin.P(20), Skin.P(20), SheetW - Skin.P(6), h - Skin.P(40));
        using (var p = Skin.Round(back, Skin.P(8))) using (var b = new SolidBrush(Color.FromArgb(188, 8, 9, 16))) using (var pen = new Pen(Skin.GoldDark, Math.Max(1, Skin.S))) { g.FillPath(b, p); g.DrawPath(pen, p); }
        int x = back.X + Skin.P(12), wide = back.Width - Skin.P(24), y = back.Y + Skin.P(10), line = Math.Max(Skin.P(15), Math.Min(Skin.P(18), back.Height / 40));
        statRows.Clear();
        Skin.Title(g, Heading, 21, new Rectangle(x, y, wide, Skin.P(26)), 1); y += Skin.P(28);
        if (Crest != null) {
            int ch = Skin.P(16), cw = Math.Min(wide, ch * Crest.Width / Crest.Height);
            Skin.Draw(g, Crest, new Rectangle(x + (wide - cw) / 2, y, cw, ch)); y += ch + Skin.P(3);
        }
        Skin.Text(g, Sub, Skin.Body(12.5), Skin.Ink, new Rectangle(x, y, wide, Skin.P(36)), Skin.Wrap | TextFormatFlags.HorizontalCenter); y += Skin.P(36);

        var all = Ids.Select(i => ItemDetails.Find(i)).Where(i => i != null).ToList();
        Func<string, int> sum = c => { double v; Plus.TryGetValue(c, out v); return all.Sum(i => i.N(c)) + (int)v; };
        Action section = () => { Skin.Rule(g, x, y + Skin.P(3), wide); y += Skin.P(9); };
        Action<string, string, Color, string> row = (label, value, color, extra) => {
            Skin.Text(g, label, Skin.Body(12.5), Skin.Ink, new Rectangle(x, y, wide, line), Skin.Left);
            int ex = extra == null ? 0 : Skin.P(46);
            Skin.Text(g, value, Skin.Body(12.5, true), color, new Rectangle(x, y, wide - ex, line), Skin.Right);
            if (extra != null) Skin.Text(g, extra, Skin.Body(12.5, true), Color.FromArgb(226, 182, 64), new Rectangle(x, y, wide, line), Skin.Right);
            y += line;
        };
        var green = Color.FromArgb(70, 224, 90);
        section();
        foreach (var s in new[] { "HP hp", "Mana mana", "Endurance endurance", "AC ac", "Attack attack", "Spell Dmg spelldmg", "Heal Amt healamt" }.Select(t => new[] { t.Substring(0, t.LastIndexOf(' ')), t.Substring(t.LastIndexOf(' ') + 1) }))
            row(s[0], sum(s[1]).ToString("N0"), green, null);
        section();
        foreach (var s in new[] { "Strength str", "Stamina sta", "Agility agi", "Dexterity dex", "Wisdom wis", "Intelligence int", "Charisma cha" }.Select(t => t.Split(' ')))
            row(s[0], sum("a" + s[1]).ToString("N0"), green, "+" + sum("heroic_" + s[1]).ToString("N0"));
        section();
        var resists = new[] { "Poison pr", "Magic mr", "Disease dr", "Fire fr", "Cold cr", "Corrupt svcorruption" }.Select(t => t.Split(' ')).ToArray();
        for (int i = 0; i < resists.Length; i++) {
            int half = (wide - Skin.P(10)) / 2;
            var cell = new Rectangle(x + (i % 2) * (half + Skin.P(10)), y + (i / 2) * line, half, line);
            Skin.Text(g, resists[i][0], Skin.Body(12), Skin.Ink, cell, Skin.Left);
            Skin.Text(g, sum(resists[i][1]).ToString("N0"), Skin.Body(12, true), green, cell, Skin.Right);
        }
        y += 3 * line;
        if (Bars.Count == 0) return;
        section();
        Skin.Title(g, "With upgrades", 13, new Rectangle(x, y, wide, Skin.P(18)), 0); y += Skin.P(20);
        int step = Math.Max(Skin.P(18), Math.Min(Skin.P(31), (back.Bottom - y - Skin.P(22)) / Math.Max(1, Bars.Count)));
        foreach (var b in Bars) {
            statRows[b.Name] = new Rectangle(x, y, wide, step);
            var gain = b.All - b.Now;
            Skin.Text(g, b.Name, Skin.Body(12), Skin.Ink, new Rectangle(x, y, wide, line), Skin.Left);
            Skin.Text(g, gain == 0 ? "-" : (gain > 0 ? "+" : "") + gain.ToString("N0"), Skin.Body(12, true), gain > 0 ? Skin.Get : gain < 0 ? Skin.Bad : Skin.Dim, new Rectangle(x, y, wide, line), Skin.Right);
            var bar = new Rectangle(x, y + Math.Min(line, step - Skin.P(5)), wide, Skin.P(step < Skin.P(24) ? 3 : 7));
            using (var br = new SolidBrush(Color.FromArgb(10, 9, 10))) g.FillRectangle(br, bar);
            double max = Math.Max(1, Math.Max(b.Now, Math.Max(b.Free, b.All)));
            Seg(g, bar, 0, b.Now / max, Skin.Gold); if (b.Free > b.Now) Seg(g, bar, b.Now / max, b.Free / max, Skin.Free);
            var from = Math.Max(b.Now, b.Free); if (b.All > from) Seg(g, bar, from / max, b.All / max, Skin.Get);
            y += step;
        }
        Skin.Text(g, PlusNote, Skin.Body(11), Skin.Dim, new Rectangle(x, back.Bottom - Skin.P(20), wide, Skin.P(16)), Mid);
    }

    static void Seg(Graphics g, Rectangle bar, double a, double b, Color c) {
        float x = (float)(bar.X + bar.Width * a), e = (float)(bar.X + bar.Width * b); if (e - x < 1) e = x + 1;
        using (var br = new LinearGradientBrush(new Rectangle(bar.X, bar.Y - 1, 4, bar.Height + 2), Skin.Mix(c, Color.White, .35f), Skin.Mix(c, Color.Black, .45f), 90f)) g.FillRectangle(br, x, bar.Y, e - x, bar.Height);
    }

    static Pixels Sprite(int sw, int sh, Action<Graphics> paint) { using (var b = new Bitmap(sw, sh, PixelFormat.Format32bppPArgb)) { using (var g = Graphics.FromImage(b)) { Skin.Quality(g); paint(g); } return new Pixels(b); } }

    void Build() {
        dirty = false; w = Width; h = Height;
        var lifts = cells.ToDictionary(c => c.Name, c => c.Lift); cells.Clear();
        foreach (var m in Map) {
            var c = new Cell { Name = (string)m[0], Rim = SlotRect((int)m[1], (int)m[2]) }; float l; if (lifts.TryGetValue(c.Name, out l)) c.Lift = l;
            if (!Slots.TryGetValue(c.Name, out c.View)) c.View = new SlotView();
            int inset = (int)Math.Round(c.Rim.Width * 38 / 288.0); c.Hole = Rectangle.Inflate(c.Rim, -inset, -inset);
            var e = c.View.Kind == 0 ? Color.FromArgb(70, 72, 82) : c.View.Edge; c.R = e.R; c.G = e.G; c.B = e.B;
            int s = c.Hole.Width * 94 / 100; var icon = Icons == null ? null : Icons.Get(c.View.Icon);
            if (icon != null) c.Icon = Sprite(s, s, g => Skin.Draw(g, icon, new Rectangle(0, 0, s, s)));
            else if (c.View.Item != "" && c.View.Item != "Empty") {
                var t = string.Join("", c.View.Item.Split(new[] { ' ' }).Where(q => q.Length > 0 && char.IsUpper(q[0])).Take(2).Select(q => q.Substring(0, 1)).ToArray());
                c.Icon = Sprite(s, s, g => Skin.Title(g, t, s / Skin.S * .46, new Rectangle(2, 0, s - 4, s), 1));
            }
            if (c.View.Badge != "") {
                int bh = Math.Max(Skin.P(15), c.Rim.Width / 4), bw = c.Rim.Width - Skin.P(4); var text = c.Rim.Width < Skin.P(62) && c.View.Badge == "FREE aug" ? "FREE" : c.View.Badge; var v = c.View;
                c.Badge = Sprite(bw, bh, g => {
                    using (var p = Skin.Round(new Rectangle(0, 0, bw - 1, bh - 1), bh / 2)) using (var b = new LinearGradientBrush(new Rectangle(0, -1, bw, bh + 2), Skin.Mix(v.Edge, Color.Black, .35f), Skin.Mix(v.Edge, Color.Black, .75f), 90f)) using (var pen = new Pen(v.Edge, Math.Max(1, Skin.S))) { g.FillPath(b, p); g.DrawPath(pen, p); }
                    Skin.Text(g, text, Skin.Body(Math.Max(11, bh / Skin.S * .68), true), Color.White, new Rectangle(0, 0, bw, bh - 1), Mid);
                });
                for (int i = 0; i < c.Badge.Px.Length; i++) if (((c.Badge.Px[i] >> 24) & 255) == 0 && (c.Badge.Px[i] & 0xffffff) != 0) c.Badge.Px[i] |= -16777216;   // GDI text leaves alpha empty
            }
            cells.Add(c);
        }
        stone = Still(false); ink = Still(true); nx = new sbyte[w * h]; ny = new sbyte[w * h];
        // carve the painted surface: bright edges stand up, dark seams sink
        var lum = new float[w * h]; for (int i = 0; i < lum.Length; i++) { int p = stone[i]; lum[i] = ((p >> 16) & 255) * .3f + ((p >> 8) & 255) * .59f + (p & 255) * .11f; }
        int st = Math.Max(1, (int)Math.Round(Skin.S)); var pr = PortraitRect;
        Parallel.For(st, h - st, y => {
            for (int x = st; x < w - st; x++) {
                int i = y * w + x; float k = pr.Contains(x, y) ? .25f : 1f;
                nx[i] = (sbyte)Math.Max(-90, Math.Min(90, (lum[i - st] - lum[i + st]) * k)); ny[i] = (sbyte)Math.Max(-90, Math.Min(90, (lum[i - st * w] - lum[i + st * w]) * k));
            }
        });
        if (screen != null) screen.Dispose();
        frame = new int[w * h]; screen = new Bitmap(w, h, PixelFormat.Format32bppRgb);
        sw = w / 2 + 2; sh = h / 2 + 2; shade = new float[sw * sh];
    }
    int[] Still(bool withInk) { using (var b = new Bitmap(w, h, PixelFormat.Format32bppRgb)) { using (var g = Graphics.FromImage(b)) Paint0(g, withInk); var p = new Pixels(b); return p.Px; } }

    // ---- light ----
    static float Clamp01(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
    // how far inside a soft-edged box a point is, 0 to 1
    static float Soft(float x, float y, float l, float t, float r, float b, float s) { return Clamp01((x - l) / s + .5f) * Clamp01((r - x) / s + .5f) * Clamp01((y - t) / s + .5f) * Clamp01((b - y) / s + .5f); }

    // A box raised above the stone, lit from one point, throws a box-shaped shadow.
    void Cast(Rectangle r, float lx, float ly, float lz, float height, float dark, float soft) {
        float k = height / Math.Max(1, lz - height); float l = r.X + (r.X - lx) * k, t = r.Y + (r.Y - ly) * k, rr = r.Right + (r.Right - lx) * k, b = r.Bottom + (r.Bottom - ly) * k;
        int x0 = Math.Max(0, (int)((l - soft) / 2)), x1 = Math.Min(sw - 1, (int)((rr + soft) / 2) + 1), y0 = Math.Max(0, (int)((t - soft) / 2)), y1 = Math.Min(sh - 1, (int)((b + soft) / 2) + 1);
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) shade[y * sw + x] *= 1 - dark * Soft(x * 2, y * 2, l, t, rr, b, soft);
    }

    void Render() {
        var lamp = Lamp; float lx = lamp.X, ly = lamp.Y, lz = LampZ, cr = God.Light.R / 255f, cg = God.Light.G / 255f, cb = God.Light.B / 255f;
        float pulse = 1 + .05f * (float)Math.Sin(time * 2.1) + .03f * (float)Math.Sin(time * 5.3), reach = 1f / (float)Math.Pow(Math.Max(w, h) * .42f, 2), power = 1.35f * pulse;
        for (int i = 0; i < shade.Length; i++) shade[i] = 1;
        foreach (var c in cells) Cast(c.Rim, lx, ly, lz, Skin.P(20), .62f, Skin.P(11));
        Cast(Rectangle.Inflate(PortraitRect, Skin.P(7), Skin.P(7)), lx, ly, lz, Skin.P(20), .62f, Skin.P(13));
        foreach (var c in cells) Clear(c.Rim); Clear(Rectangle.Inflate(PortraitRect, Skin.P(7), Skin.P(7)));

        Parallel.For(0, h, y => {
            float dy = ly - y; int row = y * w, sr = (y >> 1) * sw; float fy = (y & 1) * .5f;
            for (int x = 0; x < w; x++) {
                int i = row + x, a = stone[i]; float dx = lx - x, d2 = dx * dx + dy * dy, inv = 1f / (float)Math.Sqrt(d2 + lz * lz);
                float nX = nx[i] * .016f, nY = ny[i] * .016f, nl = (nX * dx + nY * dy + lz) * inv / (float)Math.Sqrt(nX * nX + nY * nY + 1);
                int si = sr + (x >> 1); float fx = (x & 1) * .5f, s0 = shade[si] + (shade[si + 1] - shade[si]) * fx, s1 = shade[si + sw] + (shade[si + sw + 1] - shade[si + sw]) * fx;
                float fall = power / (1 + d2 * reach), lit = nl <= 0 ? 0 : fall * (s0 + (s1 - s0) * fy) * (.35f + nl), gl = nl > .8f ? (nl - .8f) * 5 : 0; gl = gl * gl * gl * fall * .35f; lit += gl * (nX * nX + nY * nY > .05f ? 1.6f : 0);
                int R = (a >> 16) & 255, G = (a >> 8) & 255, B = a & 255, t = ink[i];
                int r = (int)(R * (.50f + lit * cr)), g = (int)(G * (.50f + lit * cg)), b = (int)(B * (.54f + lit * cb));
                if (t != a) { r += ((t >> 16) & 255) - R; g += ((t >> 8) & 255) - G; b += (t & 255) - B; if (r < 0) r = 0; if (g < 0) g = 0; if (b < 0) b = 0; }
                frame[i] = -16777216 | (r > 255 ? 255 : r) << 16 | (g > 255 ? 255 : g) << 8 | (b > 255 ? 255 : b);
            }
        });
        Parallel.ForEach(cells, c => Sink(c, lx, ly, lz, cr, cg, cb, power, reach));
        Lantern(lx, ly, cr, cg, cb, pulse);
    }
    void Clear(Rectangle r) { for (int y = Math.Max(0, r.Y / 2); y <= Math.Min(sh - 1, r.Bottom / 2); y++) for (int x = Math.Max(0, r.X / 2); x <= Math.Min(sw - 1, r.Right / 2); x++) shade[y * sw + x] = 1; }

    void Put(int i, float r, float g, float b) { frame[i] = -16777216 | (r > 255 ? 255 : (int)r) << 16 | (g > 255 ? 255 : (int)g) << 8 | (b > 255 ? 255 : (int)b); }

    // One slot: walls going down into the stone, the floor at the bottom, and the item hovering above it.
    void Sink(Cell c, float lx, float ly, float lz, float cr, float cg, float cb, float power, float reach) {
        var o = c.Hole; float depth = o.Width * .42f, inset = o.Width * .13f, px = -tiltX * inset * .75f, py = -tiltY * inset * .75f;
        float fl = o.X + inset + px, ft = o.Y + inset + py, fr = o.Right - inset + px, fb = o.Bottom - inset + py;      // floor as seen from above
        float mx = o.X + o.Width / 2f, my = o.Y + o.Height / 2f, ddx = lx - mx, ddy = ly - my, dist = (float)Math.Sqrt(ddx * ddx + ddy * ddy + lz * lz), fall = power / (1 + (ddx * ddx + ddy * ddy) * reach);
        float ux = ddx / dist, uy = ddy / dist, k = depth / lz;
        // the opening, projected onto the floor by the light: inside it the floor is lit
        float ll = o.X + (o.X - lx) * k, lt = o.Y + (o.Y - ly) * k, lr = o.Right + (o.Right - lx) * k, lb = o.Bottom + (o.Bottom - ly) * k, soft = o.Width * .12f;
        float rise = Skin.P(7) + c.Lift * Skin.P(14), size = c.Icon == null ? 0 : c.Icon.W * (1 + .10f * c.Lift), ix = mx + tiltX * (inset * .35f + rise * .12f), iy = my + tiltY * (inset * .35f + rise * .12f) - c.Lift * Skin.P(3);
        float ik = (rise + depth) / Math.Max(1, lz - rise), hs = size * .42f, il = ix - hs + (ix - hs - lx) * ik, it = iy - hs + (iy - hs - ly) * ik, ir = ix + hs + (ix + hs - lx) * ik, ib = iy + hs + (iy + hs - ly) * ik;
        float tint = c.View.Kind == 0 ? .5f : .62f;
        for (int y = o.Y; y < o.Bottom; y++) for (int x = o.X; x < o.Right; x++) {
            float dl = (x - o.X + .5f) / Math.Max(1, fl - o.X), dr = (o.Right - x - .5f) / Math.Max(1, o.Right - fr), dt = (y - o.Y + .5f) / Math.Max(1, ft - o.Y), db = (o.Bottom - y - .5f) / Math.Max(1, o.Bottom - fb);
            float d = Math.Min(Math.Min(dl, dr), Math.Min(dt, db)), li, ao, grain = ((x * 7919 ^ y * 104729) & 15) * .006f + .95f;
            if (d >= 1) {
                float gx = (x - mx) / o.Width, gy = (y - my) / o.Height; ao = 1.05f - 1.5f * (gx * gx + gy * gy);
                // floor coordinates, undoing the view shift
                float qx = o.X + (x - fl) / (fr - fl) * o.Width, qy = o.Y + (y - ft) / (fb - ft) * o.Height;
                li = fall * Soft(qx, qy, ll, lt, lr, lb, soft) * lz / dist * 1.15f; if (size > 0) li *= 1 - .72f * Soft(qx, qy, il, it, ir, ib, soft * 1.5f);
            } else {
                float n = d == dl ? ux : d == dr ? -ux : d == dt ? uy : -uy; ao = 1.25f - .65f * d; li = fall * Math.Max(0, n) * 1.9f + .10f;
            }
            float baseV = (d >= 1 ? 30 : 58) * grain, q = ao * (.34f + li), glow = tint * (d >= 1 ? ao * .55f : .34f * d);
            Put(y * w + x, Math.Max(0, baseV * q * cr + c.R * glow * (.35f + .4f * li)), Math.Max(0, baseV * q * cg + c.G * glow * (.35f + .4f * li)), Math.Max(0, baseV * q * cb + c.B * glow * (.35f + .4f * li)));
        }
        if (size > 0) Blit(c.Icon, ix - size / 2, iy - size / 2, size, size, .74f + .30f * fall * cr, .74f + .30f * fall * cg, .74f + .30f * fall * cb);
        if (c.Lift > .02f) {   // a lit edge for the slot you point at or picked
            var r = c.Rim; int t = Math.Max(1, Skin.P(2)); r.Inflate(-Skin.P(1), -Skin.P(1));
            for (int y = r.Y; y < r.Bottom; y++) for (int x = r.X; x < r.Right; x++) if (x < r.X + t || x >= r.Right - t || y < r.Y + t || y >= r.Bottom - t) Add(x, y, 210 * c.Lift, 185 * c.Lift, 130 * c.Lift);
        }
        if (c.Badge != null) Blit(c.Badge, c.Rim.X + (c.Rim.Width - c.Badge.W) / 2, c.Rim.Bottom - c.Badge.H - Skin.P(1), c.Badge.W, c.Badge.H, 1, 1, 1);
    }
    void Add(int x, int y, float r, float g, float b) { if (x < 0 || y < 0 || x >= w || y >= h) return; int i = y * w + x, p = frame[i]; Put(i, ((p >> 16) & 255) + r, ((p >> 8) & 255) + g, (p & 255) + b); }

    // smooth-sampled picture, tinted by the light
    void Blit(Pixels s, float x, float y, float dw, float dh, float r, float g, float b) {
        int x0 = Math.Max(0, (int)x), y0 = Math.Max(0, (int)y), x1 = Math.Min(w, (int)(x + dw) + 1), y1 = Math.Min(h, (int)(y + dh) + 1); float kx = s.W / dw, ky = s.H / dh;
        for (int j = y0; j < y1; j++) for (int i = x0; i < x1; i++) {
            float u = (i + .5f - x) * kx - .5f, v = (j + .5f - y) * ky - .5f; int a = (int)Math.Floor(u), c = (int)Math.Floor(v); float fu = u - a, fv = v - c, A = 0, R = 0, G = 0, B = 0;
            for (int n = 0; n < 4; n++) {
                int sx = a + (n & 1), sy = c + (n >> 1); if (sx < 0 || sy < 0 || sx >= s.W || sy >= s.H) continue;
                float q = ((n & 1) == 0 ? 1 - fu : fu) * (n < 2 ? 1 - fv : fv); int p = s.Px[sy * s.W + sx]; A += q * ((p >> 24) & 255); R += q * ((p >> 16) & 255); G += q * ((p >> 8) & 255); B += q * (p & 255);
            }
            if (A <= .5f) continue; int f = j * w + i, o = frame[f]; float k = 1 - A / 255; Put(f, ((o >> 16) & 255) * k + R * r, ((o >> 8) & 255) * k + G * g, (o & 255) * k + B * b);
        }
    }

    void Lantern(float lx, float ly, float cr, float cg, float cb, float pulse) {
        int s = EmblemSize; var key = God.Art + s; if (emblemKey != key) { emblem = Sprite(s, s, g => Skin.Draw(g, Skin.Art(God.Art), new Rectangle(0, 0, s, s))); emblemKey = key; }
        float rad = s * 1.25f * pulse; int x0 = (int)(lx - rad), x1 = (int)(lx + rad), y0 = (int)(ly - rad), y1 = (int)(ly + rad);
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) {
            float d = ((x - lx) * (x - lx) + (y - ly) * (y - ly)) / (rad * rad); if (d >= 1) continue; float q = (1 - d); q = q * q * q * 150; Add(x, y, q * cr, q * cg, q * cb);
        }
        float bob = 1 + .03f * (float)Math.Sin(time * .41 + 2); Blit(emblem, lx - s * bob / 2, ly - s * bob / 2, s * bob, s * bob, 1.08f, 1.08f, 1.08f);
    }

    protected override void OnPaint(PaintEventArgs e) {
        if (Width < 80 || Height < 80) return;
        if (dirty || w != Width || h != Height) Build();
        Render();
        var data = screen.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
        for (int y = 0; y < h; y++) Marshal.Copy(frame, y * w, new IntPtr(data.Scan0.ToInt64() + y * data.Stride), w);
        screen.UnlockBits(data);
        e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor; e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
        e.Graphics.DrawImage(screen, new Rectangle(0, 0, w, h), 0, 0, w, h, GraphicsUnit.Pixel);
    }
    protected override void Dispose(bool d) { if (screen != null) { screen.Dispose(); screen = null; } base.Dispose(d); }
}
