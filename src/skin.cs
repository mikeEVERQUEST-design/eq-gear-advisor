using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Native {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
    public static void SharpText() { try { SetProcessDPIAware(); } catch { } }
    public static void DarkTitleBar(IntPtr h) {
        try { int on = 1; if (DwmSetWindowAttribute(h, 20, ref on, 4) != 0) DwmSetWindowAttribute(h, 19, ref on, 4); int color = 0x000E0F12; DwmSetWindowAttribute(h, 35, ref color, 4); } catch { }
    }
}

// Colors, fonts and artwork. Every size is multiplied by S, so the window is drawn at the screen's real resolution.
static class Skin {
    public static float S = 1;
    public static int P(double v) { return (int)Math.Round(v * S); }

    public static readonly Color Ink = Color.FromArgb(240, 232, 214), Dim = Color.FromArgb(172, 162, 144), Gold = Color.FromArgb(232, 192, 110), GoldDark = Color.FromArgb(110, 82, 38),
        Free = Color.FromArgb(104, 182, 255), Get = Color.FromArgb(255, 172, 72), Best = Color.FromArgb(108, 216, 128), None = Color.FromArgb(128, 124, 120), Bad = Color.FromArgb(255, 128, 112);

    static readonly Dictionary<string, Bitmap> art = new Dictionary<string, Bitmap>();
    public static Bitmap Art(string name) {
        Bitmap b;
        if (!art.TryGetValue(name, out b)) {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) using (var i = Image.FromStream(s)) {
                b = new Bitmap(i.Width, i.Height, PixelFormat.Format32bppPArgb);
                using (var g = Graphics.FromImage(b)) g.DrawImage(i, new Rectangle(0, 0, i.Width, i.Height));
            }
            art[name] = b;
        }
        return b;
    }

    // ---- fonts ----
    static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
    public static Font Body(double px, bool strong = false) {
        float size = Math.Max(9f, (float)Math.Round(px * S * 2) / 2); var key = size + (strong ? "b" : "r"); Font f;
        if (!fonts.TryGetValue(key, out f)) {
            if (fonts.Count > 80) fonts.Clear();
            f = new Font("Segoe UI", size, strong ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); fonts[key] = f;
        }
        return f;
    }
    class Glyph { public float Width; public string[] Cmd; }
    static Dictionary<int, Glyph> glyphs; static float em0, cap0;
    static void LoadDisplay() {
        if (glyphs != null) return;
        glyphs = new Dictionary<int, Glyph>();
        using (var sr = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("cinzel.txt"))) {
            var head = sr.ReadLine().Split(new[] { '\t' }); em0 = float.Parse(head[0]); cap0 = float.Parse(head[1]); string line;
            while ((line = sr.ReadLine()) != null) { var f = line.Split(new[] { '\t' }); glyphs[int.Parse(f[0])] = new Glyph { Width = float.Parse(f[1]), Cmd = f[2].Split(new[] { ' ' }) }; }
        }
    }
    // the text as one outline, baseline at y = 0
    static GraphicsPath Outline(string text, float em) {
        LoadDisplay(); var path = new GraphicsPath(FillMode.Winding); float k = em / em0, pen = 0;
        foreach (var ch in text) {
            Glyph gl; if (!glyphs.TryGetValue(ch, out gl) && !glyphs.TryGetValue('?', out gl)) continue;
            var c = gl.Cmd; int i = 0; var at = PointF.Empty;
            Func<PointF> next = () => { var p = new PointF(pen + float.Parse(c[i++]) * k, -float.Parse(c[i++]) * k); return p; };
            while (i < c.Length) {
                var op = c[i++];
                if (op == "M") { path.StartFigure(); at = next(); }
                else if (op == "L") { var p = next(); path.AddLine(at, p); at = p; }
                else if (op == "C") { var p1 = next(); var p2 = next(); var p3 = next(); path.AddBezier(at, p1, p2, p3); at = p3; }
                else if (op == "Z") path.CloseFigure();
            }
            pen += gl.Width * k;
        }
        return path;
    }

    // Engraved gold lettering. align: 0 left, 1 center, 2 right
    public static int Title(Graphics g, string text, double px, Rectangle r, int align, Color? tint = null) {
        if (string.IsNullOrEmpty(text) || r.Width < 4) return 0;
        float em = (float)(px * S);
        using (var path = Outline(text, em)) {
            var b = path.GetBounds(); if (b.Width < 1) return 0;
            float k = Math.Min(1f, r.Width / b.Width), w = b.Width * k;
            float x = align == 0 ? r.X : align == 1 ? r.X + (r.Width - w) / 2 : r.Right - w;
            // place by cap height so lines stay level whatever the letters are
            float cap = em * cap0 / em0 * k, y = r.Y + (r.Height - cap) / 2;
            using (var m = new Matrix()) { m.Translate(x - b.X * k, y + cap); m.Scale(k, k); path.Transform(m); }
            var old = g.SmoothingMode; g.SmoothingMode = SmoothingMode.AntiAlias;
            var o = P(2);
            using (var sh = (GraphicsPath)path.Clone()) using (var m = new Matrix()) using (var br = new SolidBrush(Color.FromArgb(190, 0, 0, 0))) { m.Translate(o * .6f, o); sh.Transform(m); g.FillPath(br, sh); }
            using (var pen = new Pen(Color.FromArgb(200, 24, 14, 6), Math.Max(1.5f, em / 12)) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path);
            var c = tint ?? Color.FromArgb(236, 186, 98);
            using (var br = new LinearGradientBrush(new RectangleF(0, y - 1, 10, Math.Max(4, cap) + 2), Color.White, c, 90f)) {
                br.WrapMode = WrapMode.TileFlipXY;
                br.InterpolationColors = new ColorBlend { Colors = new[] { Mix(c, Color.White, .72f), Mix(c, Color.White, .22f), Mix(c, Color.Black, .22f), Mix(c, Color.White, .30f) }, Positions = new[] { 0f, .46f, .56f, 1f } };
                g.FillPath(br, path);
            }
            g.SmoothingMode = old;
            return (int)w;
        }
    }

    public static Color Mix(Color a, Color b, float t) { return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }

    public const TextFormatFlags Left = TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding,
        Mid = Left | TextFormatFlags.HorizontalCenter, Right = Left | TextFormatFlags.Right, Wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding;
    public static void Text(Graphics g, string s, Font f, Color c, Rectangle r, TextFormatFlags flags) {
        TextRenderer.DrawText(g, s, f, r, c, flags | TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping);
    }
    public static int Width(string s, Font f) { return TextRenderer.MeasureText(s, f, new Size(9999, 999), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width; }

    public static void Quality(Graphics g) { g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; }

    // each slice is cut out once, so stretching never picks up pixels from the rest of the picture
    static readonly Dictionary<string, Bitmap> parts = new Dictionary<string, Bitmap>();
    static void Part(Graphics g, string name, Rectangle dst, Rectangle src) {
        if (dst.Width <= 0 || dst.Height <= 0) return;
        var key = name + src; Bitmap p;
        if (!parts.TryGetValue(key, out p)) parts[key] = p = Art(name).Clone(src, PixelFormat.Format32bppPArgb);
        using (var ia = new ImageAttributes()) { ia.SetWrapMode(WrapMode.TileFlipXY); g.DrawImage(p, dst, 0, 0, p.Width, p.Height, GraphicsUnit.Pixel, ia); }
    }
    // corners keep their shape, edges stretch
    public static void Nine(Graphics g, string name, Rectangle r, int src, int dst, bool center) {
        var b = Art(name); int w = b.Width, h = b.Height; dst = Math.Min(dst, Math.Min(r.Width, r.Height) / 2);
        int mw = r.Width - 2 * dst, mh = r.Height - 2 * dst;
        if (center) Part(g, name, new Rectangle(r.X + dst, r.Y + dst, mw, mh), new Rectangle(src, src, w - 2 * src, h - 2 * src));
        Part(g, name, new Rectangle(r.X + dst, r.Y, mw, dst), new Rectangle(w / 2 - 4, 0, 8, src)); Part(g, name, new Rectangle(r.X + dst, r.Bottom - dst, mw, dst), new Rectangle(w / 2 - 4, h - src, 8, src));
        Part(g, name, new Rectangle(r.X, r.Y + dst, dst, mh), new Rectangle(0, h / 2 - 4, src, 8)); Part(g, name, new Rectangle(r.Right - dst, r.Y + dst, dst, mh), new Rectangle(w - src, h / 2 - 4, src, 8));
        Part(g, name, new Rectangle(r.X, r.Y, dst, dst), new Rectangle(0, 0, src, src)); Part(g, name, new Rectangle(r.Right - dst, r.Y, dst, dst), new Rectangle(w - src, 0, src, src));
        Part(g, name, new Rectangle(r.X, r.Bottom - dst, dst, dst), new Rectangle(0, h - src, src, src)); Part(g, name, new Rectangle(r.Right - dst, r.Bottom - dst, dst, dst), new Rectangle(w - src, h - src, src, src));
    }
    public static void Draw(Graphics g, Image b, Rectangle r, float alpha = 1) {
        using (var ia = new ImageAttributes()) {
            ia.SetWrapMode(WrapMode.TileFlipXY);
            if (alpha < 1) ia.SetColorMatrix(new ColorMatrix { Matrix33 = Math.Max(0, alpha) });
            g.DrawImage(b, r, 0, 0, b.Width, b.Height, GraphicsUnit.Pixel, ia);
        }
    }

    // tinted dark glass over the stone
    public static void Glass(Graphics g, Rectangle r) {
        using (var b = new LinearGradientBrush(new Rectangle(r.X, r.Y - 1, Math.Max(1, r.Width), r.Height + 2), Color.FromArgb(150, 10, 11, 16), Color.FromArgb(205, 6, 7, 11), 90f)) g.FillRectangle(b, r);
    }
    public static void Rule(Graphics g, int x, int y, int w) {
        if (w < 4) return;
        using (var b = new LinearGradientBrush(new Rectangle(x, y, w, 2), Color.FromArgb(190, 214, 164, 82), Color.FromArgb(0, 214, 164, 82), 0f)) g.FillRectangle(b, x, y, w, Math.Max(1, P(1)));
    }
    public static GraphicsPath Round(Rectangle r, int rad) {
        var p = new GraphicsPath(); int d = Math.Max(2, Math.Min(rad * 2, Math.Min(r.Width, r.Height)));
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
    }
    public static int Pill(Graphics g, string s, double px, Color c, int right, int cy) {
        var f = Body(px, true); int w = Width(s, f) + P(16), h = P(px + 9); var r = new Rectangle(right - w, cy - h / 2, w, h);
        using (var p = Round(r, h / 2)) using (var b = new SolidBrush(Color.FromArgb(44, c))) using (var pen = new Pen(Color.FromArgb(150, c), Math.Max(1, S))) { g.FillPath(b, p); g.DrawPath(pen, p); }
        Text(g, s, f, c, r, Mid); return w;
    }

    // ---- the painted scene behind every control ----
    static Bitmap scene;
    public static Bitmap NewScene(Size size) {
        if (scene != null) scene.Dispose();
        scene = new Bitmap(Math.Max(1, size.Width), Math.Max(1, size.Height), PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(scene)) {
            Quality(g); var bg = Art("bg.jpg");
            float k = Math.Max((float)size.Width / bg.Width, (float)size.Height / bg.Height);
            Draw(g, bg, new Rectangle(0, 0, (int)(bg.Width * k) + 1, (int)(bg.Height * k) + 1));
        }
        return scene;
    }
    public static void Slice(Graphics g, Control c, Rectangle clip) {
        if (scene == null) { g.Clear(Color.Black); return; }
        var at = c.FindForm() == c ? Point.Empty : c.Location;
        g.DrawImage(scene, clip, clip.X + at.X, clip.Y + at.Y, clip.Width, clip.Height, GraphicsUnit.Pixel);
    }
}

// Shared base: flicker-free, painted over the scene.
class Painted : Control {
    public Painted() {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Color.Black;
    }
    protected override void OnPaint(PaintEventArgs e) { Skin.Slice(e.Graphics, this, e.ClipRectangle); Skin.Quality(e.Graphics); Draw(e.Graphics); }
    protected virtual void Draw(Graphics g) { }
}

class Btn : Painted {
    public bool Active, Tab; protected bool Over, Down;
    public Color Accent = Skin.Gold;
    public Btn() { Cursor = Cursors.Hand; TabStop = true; }
    protected override void OnMouseEnter(EventArgs e) { Over = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { Over = Down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { Down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { Down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) OnClick(EventArgs.Empty); base.OnKeyDown(e); }
    protected void Plate(Graphics g) { Skin.Nine(g, Active ? "btn2.png" : Over || Focused ? "btn1.png" : "btn0.png", ClientRectangle, 40, Skin.P(20), true); }
    protected override void Draw(Graphics g) {
        Plate(g);
        var r = ClientRectangle; if (Down) r.Offset(0, 1);
        Skin.Text(g, Text, Skin.Body(14, Active), Active ? Color.White : Over ? Skin.Ink : Skin.Mix(Skin.Ink, Skin.Dim, .4f), r, Skin.Mid);
        if (Active && Tab) using (var b = new LinearGradientBrush(new Rectangle(0, 0, Math.Max(2, Width), 4), Color.Black, Color.Black, 0f)) {
            b.InterpolationColors = new ColorBlend { Colors = new[] { Color.FromArgb(0, Accent), Accent, Color.FromArgb(0, Accent) }, Positions = new[] { 0f, .5f, 1f } };
            g.FillRectangle(b, Skin.P(8), Height - Skin.P(8), Width - Skin.P(16), Skin.P(3));
        }
    }
}

class DarkMenu : ToolStripProfessionalRenderer {
    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) { e.Graphics.Clear(Color.FromArgb(24, 23, 25)); }
    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }
    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) { using (var p = new Pen(Color.FromArgb(170, 128, 62))) e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1); }
    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) {
        if (!e.Item.Selected) return; var r = new Rectangle(3, 1, e.Item.Width - 6, e.Item.Height - 2);
        using (var b = new LinearGradientBrush(r, Color.FromArgb(112, 80, 36), Color.FromArgb(58, 42, 24), 0f)) e.Graphics.FillRectangle(b, r);
    }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) {
        Skin.Text(e.Graphics, e.Item.Text, e.Item.Font, e.Item.Selected ? Color.White : Skin.Ink, new Rectangle(Skin.P(14), 0, e.Item.Width - Skin.P(18), e.Item.Height), Skin.Left);
    }
    public static ContextMenuStrip Make(int width) { return new ContextMenuStrip { Renderer = new DarkMenu(), ShowImageMargin = false, Font = Skin.Body(14), BackColor = Color.FromArgb(24, 23, 25), MinimumSize = new Size(width, 0), Padding = new Padding(1, 3, 1, 3) }; }
    public static void Add(ContextMenuStrip m, string text, int width, Action go) {
        var i = new ToolStripMenuItem(text) { AutoSize = false, Size = new Size(Math.Max(width - 4, Skin.Width(text, m.Font) + Skin.P(36)), Skin.P(30)), Font = m.Font };
        i.Click += (s, e) => go(); m.Items.Add(i);
    }
}

class Drop : Btn {
    public List<string> Items = new List<string>(); int index = -1;
    public Func<string, string> Show = s => s;
    public event Action Changed;
    public int Index { get { return index; } set { if (index == value) return; index = value; Invalidate(); if (Changed != null) Changed(); } }
    public string Value { get { return index >= 0 && index < Items.Count ? Items[index] : null; } }
    protected override void OnClick(EventArgs e) {
        if (Items.Count > 0) {
            var m = DarkMenu.Make(Width);
            for (int i = 0; i < Items.Count; i++) { int n = i; DarkMenu.Add(m, Show(Items[i]), Width, () => Index = n); }
            m.MaximumSize = new Size(0, Skin.P(540)); m.Show(this, new Point(0, Height));
        }
        base.OnClick(e);
    }
    protected override void Draw(Graphics g) {
        Plate(g);
        Skin.Text(g, Value == null ? "" : Show(Value), Skin.Body(14.5, true), Skin.Ink, new Rectangle(Skin.P(14), 0, Width - Skin.P(42), Height), Skin.Left);
        float x = Width - Skin.P(20), y = Height / 2f, s = Skin.P(5);
        using (var p = new Pen(Skin.Gold, Math.Max(1.6f, 2 * Skin.S)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) g.DrawLines(p, new[] { new PointF(x - s, y - s / 2), new PointF(x, y + s / 2), new PointF(x + s, y - s / 2) });
    }
}

class Toggle : Btn {
    bool on; public event Action Changed;
    public bool On { get { return on; } set { if (on == value) return; on = value; Invalidate(); if (Changed != null) Changed(); } }
    protected override void OnClick(EventArgs e) { On = !On; base.OnClick(e); }
    protected override void Draw(Graphics g) {
        int h = Skin.P(20), w = Skin.P(38); var r = new Rectangle(Skin.P(2), (Height - h) / 2, w, h);
        using (var p = Skin.Round(r, h / 2)) using (var b = new LinearGradientBrush(r, on ? Color.FromArgb(30, 84, 150) : Color.FromArgb(18, 18, 20), on ? Color.FromArgb(70, 150, 230) : Color.FromArgb(48, 46, 46), 90f)) using (var pen = new Pen(Over || Focused ? Skin.Gold : Skin.GoldDark, Math.Max(1, 1.5f * Skin.S))) { g.FillPath(b, p); g.DrawPath(pen, p); }
        int k = h - Skin.P(6); var knob = new Rectangle(on ? r.Right - k - Skin.P(3) : r.X + Skin.P(3), r.Y + Skin.P(3), k, k);
        using (var b = new LinearGradientBrush(new Rectangle(knob.X, knob.Y - 1, knob.Width, knob.Height + 2), Color.FromArgb(255, 236, 190), Color.FromArgb(170, 118, 50), 90f)) g.FillEllipse(b, knob);
        Skin.Text(g, Text, Skin.Body(14), Skin.Ink, new Rectangle(r.Right + Skin.P(9), 0, Width - r.Right - Skin.P(9), Height), Skin.Left);
    }
}

// Lists and text share one slim scrollbar with smooth scrolling.
class Scroller : Painted {
    protected float Pos, Goal; int dragFrom = -1; float dragPos;
    protected virtual int Total { get { return 0; } }
    protected int Max { get { return Math.Max(0, Total - Height); } }
    protected bool Dragging { get { return dragFrom >= 0; } }
    protected Rectangle Thumb { get { int t = Height - Skin.P(8), h = Math.Max(Skin.P(34), (int)((long)t * Height / Math.Max(1, Total))); return new Rectangle(Width - Skin.P(8), Skin.P(4) + (Max == 0 ? 0 : (int)((t - h) * Pos / Max)), Skin.P(6), h); } }
    public void Top() { Pos = Goal = 0; Invalidate(); }
    protected void Aim(float v) { Goal = Math.Max(0, Math.Min(Max, v)); }
    // returns true while something is still moving
    public virtual bool Tick() {
        if (Goal > Max) Goal = Max;
        if (Math.Abs(Goal - Pos) < .5f) { if (Pos != Goal) { Pos = Goal; Invalidate(); } return false; }
        Pos += (Goal - Pos) * .34f; Invalidate(); return true;
    }
    protected override void OnMouseWheel(MouseEventArgs e) { Aim(Goal - Math.Sign(e.Delta) * Skin.P(92)); base.OnMouseWheel(e); }
    protected override void OnMouseEnter(EventArgs e) { if (Form.ActiveForm != null) Focus(); base.OnMouseEnter(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (Max > 0 && e.X > Width - Skin.P(16)) { dragFrom = e.Y; dragPos = Pos; } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { dragFrom = -1; Invalidate(); base.OnMouseUp(e); }
    protected override void OnMouseMove(MouseEventArgs e) { if (Dragging) { Aim(dragPos + (float)(e.Y - dragFrom) * Max / Math.Max(1, Height - Skin.P(8) - Thumb.Height)); Pos = Goal; Invalidate(); } base.OnMouseMove(e); }
    protected override void OnResize(EventArgs e) { Aim(Goal); Pos = Goal; base.OnResize(e); }
    protected void Bar(Graphics g) {
        if (Max == 0) return;
        using (var p = Skin.Round(Thumb, Skin.P(3))) using (var b = new SolidBrush(Dragging ? Skin.Gold : Color.FromArgb(150, 190, 142, 70))) g.FillPath(b, p);
    }
}
