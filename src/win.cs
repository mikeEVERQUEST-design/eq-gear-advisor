using System.Text.RegularExpressions;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;

class Row { public string Slot, Title, Line1, Line2, Badge; public int Icon; public Color Accent = Skin.Gold;
    // stat changes, shown in place of Line2: green for up, red for down
    public List<KeyValuePair<string, Color>> Parts;
}

class RowList : Scroller {
    public List<Row> Rows = new List<Row>(); public IconStore Icons; public string Empty = ""; public event Action<string> Picked; int over = -1;
    int H { get { return Skin.P(80); } }
    // a row grows when its text or stat changes need more than one line
    static int Wrap(string text, int width) { return text != null && Skin.Width(text, Skin.Body(13)) > width + Skin.P(4) ? Skin.P(18) : 0; }
    static int Wrap1(Row row, int width) { return Wrap(row.Line1, width); }
    static int Wrap2(Row row, int width) { return Wrap(row.Line2, width); }
    List<Point> Places(Row row, int width, out int height) {
        var places = new List<Point>(); int x = 0, line = 0;
        foreach (var part in row.Parts ?? new List<KeyValuePair<string, Color>>()) {
            int w = Skin.Width(part.Key, Skin.Body(13));
            if (x > 0 && x + w > width) { x = 0; line++; }
            places.Add(new Point(x, line * Skin.P(18))); x += w + Skin.P(12);
        }
        height = H + line * Skin.P(18) + Wrap1(row, width) + (row.Parts == null ? Wrap2(row, width) : 0); return places;
    }
    int TextWidth { get { return Width - Skin.P(24) - Skin.P(92); } }
    int HeightOf(Row row) { int h; Places(row, TextWidth, out h); return h; }
    protected override int Total { get { return Rows.Sum(r => HeightOf(r)) + Skin.P(10); } }
    public void SetRows(List<Row> rows) { Rows = rows; over = -1; Aim(Goal); Invalidate(); }
    int Index(Point p) {
        double at = p.Y - Skin.P(8) + Pos;
        if (p.Y < Skin.P(8) || at < 0) return -1;
        for (int i = 0; i < Rows.Count; i++) { at -= HeightOf(Rows[i]); if (at < 0) return i; }
        return -1;
    }
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (!Dragging) { int i = Index(e.Location); Cursor = i >= 0 ? Cursors.Hand : Cursors.Default; if (i != over) { over = i; Invalidate(); } } }
    protected override void OnMouseLeave(EventArgs e) { over = -1; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseUp(MouseEventArgs e) { bool drag = Dragging; base.OnMouseUp(e); int i = Index(e.Location); if (!drag && i >= 0 && Picked != null) Picked(Rows[i].Slot); }
    protected override void Draw(Graphics g) {
        Skin.Glass(g, ClientRectangle);
        if (Rows.Count == 0) Skin.Text(g, Empty, Skin.Body(15), Skin.Dim, Rectangle.Inflate(ClientRectangle, -Skin.P(30), -Skin.P(30)), Skin.Wrap | TextFormatFlags.HorizontalCenter);
        var state = g.Save(); g.SetClip(Rectangle.Inflate(ClientRectangle, 0, -Skin.P(3)));
        int next = Skin.P(8) - (int)Pos;
        for (int i = 0; i < Rows.Count; i++) {
            var row = Rows[i]; int tall; var places = Places(row, TextWidth, out tall);
            int y = next; next += tall; if (y > Height || y + tall < 0) continue;
            var r = new Rectangle(Skin.P(8), y, Width - Skin.P(24), tall - Skin.P(6));
            using (var p = Skin.Round(r, Skin.P(7))) using (var b = new LinearGradientBrush(new Rectangle(r.X - 1, r.Y, r.Width + 2, r.Height), Color.FromArgb(i == over ? 120 : 70, row.Accent), Color.FromArgb(i == over ? 210 : 170, 24, 23, 28), 0f)) using (var pen = new Pen(Color.FromArgb(i == over ? 220 : 90, row.Accent), Math.Max(1, Skin.S))) { g.FillPath(b, p); g.DrawPath(pen, p); }
            var box = new Rectangle(r.X + Skin.P(7), r.Y + (r.Height - Skin.P(60)) / 2, Skin.P(60), Skin.P(60));
            Skin.Draw(g, Skin.Art(row.Accent == Skin.Free ? "slot1.png" : "slot2.png"), box);
            var icon = Icons == null ? null : Icons.Get(row.Icon);
            if (icon != null) Skin.Draw(g, icon, Rectangle.Inflate(box, -Skin.P(10), -Skin.P(10)));
            else Skin.Title(g, row.Title.Substring(0, 1), 22, box, 1);
            int x = box.Right + Skin.P(10), bw = Skin.Pill(g, row.Badge, 12, row.Accent, r.Right - Skin.P(7), r.Y + Skin.P(16));
            int room = r.Right - x - bw - Skin.P(12);
            var size = new[] { 15.0, 13.5, 12.0 }.FirstOrDefault(px => Skin.Width(row.Title, Skin.Body(px, true)) <= room - Skin.P(8));
            Skin.Text(g, row.Title, Skin.Body(size > 0 ? size : 12, true), Skin.Ink, new Rectangle(x, r.Y + Skin.P(6), room, Skin.P(21)), Skin.Left | TextFormatFlags.EndEllipsis);
            int wide = r.Right - x - Skin.P(8), one = Wrap1(row, TextWidth);
            Skin.Text(g, row.Line1, Skin.Body(13), Skin.Mix(row.Accent, Color.White, .3f), new Rectangle(x, r.Y + Skin.P(30), wide, Skin.P(19) + one), one > 0 ? Skin.Wrap : Skin.Left);
            if (row.Parts == null) Skin.Text(g, row.Line2, Skin.Body(13), Skin.Dim, new Rectangle(x, r.Y + Skin.P(49) + one, wide, Skin.P(19) + Wrap2(row, TextWidth)), Wrap2(row, TextWidth) > 0 ? Skin.Wrap : Skin.Left);
            else for (int k = 0; k < row.Parts.Count; k++)
                Skin.Text(g, row.Parts[k].Key, Skin.Body(13), row.Parts[k].Value, new Rectangle(x + places[k].X, r.Y + Skin.P(49) + one + places[k].Y, Skin.Width(row.Parts[k].Key, Skin.Body(13)) + Skin.P(10), Skin.P(19)), Skin.Left);
        }
        g.Restore(state); Bar(g);
    }
}

class TextView : Scroller {
    class Entry { public string Text = "", Url; public bool Bold; public Color Color; public int Y, H; public ItemCard Card; }
    readonly List<Entry> lines = new List<Entry>(); int total, laid = -1;
    protected override int Total { get { Layout0(); return total + Skin.P(24); } }
    public void Clear() { lines.Clear(); total = 0; laid = -1; Pos = Goal = 0; Invalidate(); }
    public void Add(string text, bool strong, Color color) { lines.Add(new Entry { Text = text, Bold = strong, Color = color }); laid = -1; Invalidate(); }
    // a line that opens a web page when clicked
    public void Link(string text, string url) { Add(text, true, Skin.Free); lines[lines.Count - 1].Url = url; }
    public void Add(ItemCard card) { lines.Add(new Entry { Card = card }); laid = -1; Invalidate(); }
    // a point of this panel in the card's own coordinates, which start at its top left corner
    Entry CardAt(Point p, out Point inside) {
        foreach (var l in lines.Where(l => l.Card != null)) {
            inside = new Point(p.X - Skin.P(12), p.Y + (int)Pos - Skin.P(12) - l.Y);
            if (inside.Y >= 0 && inside.Y < l.H) return l;
        }
        inside = Point.Empty; return null;
    }
    Entry At(Point p) { return lines.FirstOrDefault(l => l.Url != null && p.Y + Pos >= Skin.P(12) + l.Y && p.Y + Pos < Skin.P(12) + l.Y + l.H); }
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (Dragging) return; Point q; var c = CardAt(e.Location, out q); Cursor = At(e.Location) != null || c != null && c.Card.Over(q) ? Cursors.Hand : Cursors.Default; }
    protected override void OnMouseUp(MouseEventArgs e) {
        bool drag = Dragging; base.OnMouseUp(e); var l = At(e.Location);
        Point q; var c = CardAt(e.Location, out q);
        if (!drag && c != null && c.Card.Click(q)) { laid = -1; Invalidate(); return; }
        if (!drag && l != null && l.Url.StartsWith("https://")) try { System.Diagnostics.Process.Start(l.Url); } catch (Exception ex) { MessageBox.Show(l.Url + "\n\n" + ex.Message, "Couldn't open the page"); }
    }
    Font F(Entry l) { return l.Bold ? Skin.Body(15.5, true) : Skin.Body(14); }
    void Layout0() {
        int w = Width - Skin.P(40); if (laid == w || w < 10) return; total = 0;
        foreach (var l in lines) {
            int gap = l.Text.StartsWith("\n") ? Skin.P(14) : 0, indent = l.Text.StartsWith("    ") ? Skin.P(18) : 0;
            if (l.Card != null) { l.Y = total; l.H = l.Card.Paint(null, 0, 0, Width - Skin.P(32)); total += l.H + Skin.P(10); continue; }
            l.Y = total + gap; l.H = TextRenderer.MeasureText(l.Text.Trim(), F(l), new Size(w - indent, 4000), Skin.Wrap | TextFormatFlags.NoPrefix).Height + Skin.P(3); total = l.Y + l.H;
        }
        laid = w;
    }
    protected override void Draw(Graphics g) {
        Skin.Glass(g, ClientRectangle); Layout0(); var state = g.Save(); g.SetClip(Rectangle.Inflate(ClientRectangle, 0, -Skin.P(3)));
        foreach (var l in lines) {
            int indent = l.Text.StartsWith("    ") ? Skin.P(18) : 0, y = Skin.P(12) + l.Y - (int)Pos;
            if (y > Height || y + l.H < 0) continue;
            // the card records where its effect names are in its own coordinates
            if (l.Card != null) { l.Card.Paint(g, Skin.P(12), y, Width - Skin.P(32)); l.Card.Paint(null, 0, 0, Width - Skin.P(32)); continue; }
            Skin.Text(g, l.Text.Trim(), F(l), l.Color, new Rectangle(Skin.P(16) + indent, y, Width - Skin.P(40) - indent, l.H + Skin.P(3)), Skin.Wrap);
        }
        g.Restore(state); Bar(g);
    }
}

class MainForm : Form {
    string folder;
    readonly string settings = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EQGearAdvisor");
    readonly Drop who = new Drop(), cls = new Drop(), tier = new Drop();
    readonly Toggle follow = new Toggle { Text = "Follow who's logged in" };
    readonly Btn pick = new Btn { Text = "EverQuest folder..." };
    readonly Btn aaButton = new Btn { Text = "AAs / MAX AA..." };
    readonly Btn updateButton = new Btn { Text = "Check item updates" };
    bool updating;
    readonly Toggle advanced = new Toggle { Text = "Alycin mode" };
    readonly GoalPanel panel = new GoalPanel();
    readonly Btn pickerButton = new Btn { Text = "Aug picker..." };
    AugPicker picker;
    readonly Btn trophyButton = new Btn { Text = "Trophies..." };
    Goals goals = new Goals(); List<AugSwap> getAugs = new List<AugSwap>(); Dictionary<string, double> heroics = new Dictionary<string, double>();
    Achievements achieved;
    Aa.Ranks ranks = new Aa.Ranks(); string shownKey; int aaHp, aaMana, aaAc;
    readonly Btn[] tabs = { new Btn { Accent = Skin.Free, Tab = true }, new Btn { Accent = Skin.Get, Tab = true }, new Btn { Text = "Slot details", Tab = true } };
    readonly GearMap map = new GearMap();
    readonly RowList freeList = new RowList(), getList = new RowList();
    readonly TextView details = new TextView();
    readonly IconStore icons = new IconStore();
    readonly Timer timer = new Timer { Interval = 3000 }, anim = new Timer { Interval = 40 };
    readonly Stopwatch clock = Stopwatch.StartNew(); double last;
    string status = "";
    Export export;
    List<SlotResult> results = new List<SlotResult>();
    List<AugSwap> augs = new List<AugSwap>();
    int level;
    List<Must> musts = new List<Must>();
    List<Change> changes = new List<Change>();
    readonly Dictionary<string, long> logSizes = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, DateTime> grew = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, Process> opened = new Dictionary<string, Process>(StringComparer.OrdinalIgnoreCase);
    readonly string pinned;
    readonly int parent, place;
    string active, lastStamp = "", selected = "", currentClass;
    bool busy;
    Owned source;

    public MainForm(string startFolder, string character, int parentId, int cascade) {
        pinned = character; parent = parentId; place = cascade;
        Text = "EQ Gear Advisor - version " + AppUpdate.Number;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        using (var g = CreateGraphics()) Skin.S = Math.Max(1, g.DpiX / 96f);
        var area = Screen.PrimaryScreen.WorkingArea;
        Skin.S = Math.Max(.8f, Math.Min(Skin.S, Math.Min(area.Width / 1180f, area.Height / 800f)));
        ClientSize = new Size(Math.Min(Skin.P(1320), area.Width - 16), Math.Min(Skin.P(860), area.Height - 48));
        MinimumSize = new Size(Math.Min(Skin.P(1120), area.Width), Math.Min(Skin.P(740), area.Height));
        BackColor = Color.Black; StartPosition = FormStartPosition.CenterScreen;
        try { using (var s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico")) Icon = new Icon(s); } catch { }

        cls.Items.Add("Auto"); cls.Items.AddRange(Rules.Classes); cls.Index = 0;
        cls.Show = c => c == "Auto" ? "Auto" : Rules.ClassNames.First(p => p.Value == c).Key;
        who.Show = k => k.Split(new[] { '_' })[0];
        tier.Items.AddRange(new[] { "Raid tradeskill (best)", "Raid drops" }); tier.Index = 0;
        try { if (File.ReadAllText(Path.Combine(settings, "compare.txt")).Trim() == "drops") tier.Index = 1; } catch { }
        follow.On = pinned == null; follow.Visible = pinned == null;
        foreach (var p in Scoring.Help) GearMap.StatHelp[p.Key] = p.Value;
        foreach (var p in Scoring.Target) GearMap.StatTarget[p.Key] = p.Value;
        map.Icons = freeList.Icons = getList.Icons = icons;
        Controls.AddRange(new Control[] { who, follow, cls, tier, pick, aaButton, updateButton, advanced, pickerButton, trophyButton, panel, map, freeList, getList, details }); Controls.AddRange(tabs);

        pick.Click += (s, e) => { if (ChooseFolder()) Reload(true); };
        aaButton.Click += (s, e) => EditAas();
        updateButton.Click += (s, e) => CheckUpdates();
        try { advanced.On = File.ReadAllText(Path.Combine(settings, "advanced.txt")).Trim() == "on"; } catch { }
        panel.Visible = advanced.On; map.Visible = !advanced.On; TabNames();
        pickerButton.Click += (s, e) => OpenPicker();
        trophyButton.Click += (s, e) => EditTrophies();
        advanced.Changed += () => {
            panel.Visible = advanced.On; map.Visible = !advanced.On;
            try { Directory.CreateDirectory(settings); File.WriteAllText(Path.Combine(settings, "advanced.txt"), advanced.On ? "on" : "off"); } catch { }
            Tab(0); Recalculate();
        };
        panel.Changed += () => { if (panelKey != null) { panel.Current.Save(settings, panelKey); Recalculate(); } };
        for (int i = 0; i < 3; i++) { int n = i; tabs[i].Click += (s, e) => Tab(n); }
        map.SlotClicked += s => { ShowSlot(s); Tab(2); };
        map.PortraitClicked += PortraitMenu;
        map.EmblemClicked += DeityMenu;
        freeList.Picked += s => { if (s == "copy:") CopyList(); else { ShowSlot(s); Tab(2); } };
        getList.Picked += s => { if (s == "copy:") CopyList(); else { ShowSlot(s); Tab(2); } };
        who.Changed += () => { if (!busy) { follow.On = false; LoadClass(); Recalculate(); } };
        cls.Changed += () => { if (!busy) { SaveClass(); Recalculate(); } };
        tier.Changed += () => { if (busy) return;
            try { Directory.CreateDirectory(settings); File.WriteAllText(Path.Combine(settings, "compare.txt"), tier.Index == 0 ? "tradeskill" : "drops"); } catch { }
            Recalculate(); };
        follow.Changed += () => { if (!busy && follow.On) Reload(true); };
        timer.Tick += (s, e) => { CloseWithParent(); Reload(false); OpenWindows(); };
        // nothing moves while another program (the game) is in front, so it costs the game nothing
        anim.Tick += (s, e) => {
            double now = clock.Elapsed.TotalSeconds; float dt = (float)Math.Min(.1, now - last); last = now;
            if (WindowState == FormWindowState.Minimized || Form.ActiveForm != this) return;
            map.Tick(dt, true); freeList.Tick(); getList.Tick(); details.Tick();
        };
        Tab(0); Arrange();
        Shown += (s, e) => {
            Native.DarkTitleBar(Handle);
            if (place > 0) Location = new Point(Left + Skin.P(36) * place, Math.Max(area.Top, Top) + Skin.P(30) * place);
            folder = startFolder ?? FindFolder();
            if (folder == null) ChooseFolder();
            Reload(true); timer.Start(); anim.Start();
            // only the main window looks; the extra ones close and reopen with it
            if (parent == 0) { LookForNewVersion(startFolder); CheckUpdates(true); }
        };
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); if (map.Parent != null && WindowState != FormWindowState.Minimized) Arrange(); }

    int Head { get { return Skin.P(92); } }
    void Arrange() {
        int w = ClientSize.Width, h = ClientSize.Height, m = Skin.P(12), top = Head, bottom = h - Skin.P(40);
        Skin.NewScene(ClientSize);
        int y = Skin.P(34), bh = Skin.P(40), x = Skin.P(350);
        who.SetBounds(x, y, Skin.P(180), bh); x += Skin.P(190);
        cls.SetBounds(x, y, Skin.P(170), bh); x += Skin.P(180);
        tier.SetBounds(x, y, Skin.P(212), bh); x += Skin.P(222);
        follow.SetBounds(x, y, Skin.P(230), bh);
        pick.SetBounds(w - Skin.P(172), y, Skin.P(160), bh);
        aaButton.SetBounds(w - Skin.P(172), Skin.P(3), Skin.P(160), Skin.P(28));
        updateButton.SetBounds(w - Skin.P(342), Skin.P(3), Skin.P(164), Skin.P(28));
        if (follow.Right > pick.Left) follow.SetBounds(x, y, Math.Max(Skin.P(60), pick.Left - x - 4), bh);
        int mapW = Math.Max(Skin.P(640), Math.Min((w - 3 * m) * 59 / 100, Skin.P(1100)));
        map.SetBounds(m, top, mapW, bottom - top);
        panel.SetBounds(m, top, mapW, bottom - top);
        int rx = mapW + 2 * m, rw = w - rx - m;
        advanced.SetBounds(rx + Skin.P(2), top, Skin.P(150), Skin.P(30));
        pickerButton.SetBounds(rx + rw - Skin.P(133), top, Skin.P(130), Skin.P(30));
        trophyButton.SetBounds(rx + rw - Skin.P(267), top, Skin.P(130), Skin.P(30));
        for (int i = 0; i < 3; i++) tabs[i].SetBounds(rx + rw * i / 3, top + Skin.P(34), rw / 3 - Skin.P(3), Skin.P(44));
        foreach (var c in new Control[] { freeList, getList, details }) c.SetBounds(rx, top + Skin.P(84), rw, bottom - top - Skin.P(84));
        Invalidate(true);
    }

    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics; Skin.Slice(g, this, ClientRectangle); Skin.Quality(g);
        using (var b = new SolidBrush(Color.FromArgb(150, 6, 6, 10))) g.FillRectangle(b, 0, 0, Width, Head - Skin.P(8));
        Skin.Rule(g, 0, Head - Skin.P(9), ClientSize.Width);
        Skin.Draw(g, Skin.Art("logo.png"), new Rectangle(Skin.P(10), Skin.P(8), Skin.P(68), Skin.P(68)));
        Skin.Title(g, "EQ Gear Advisor", 27, new Rectangle(Skin.P(88), Skin.P(22), Skin.P(245), Skin.P(26)), 0);
        Skin.Text(g, "version " + AppUpdate.Number, Skin.Body(12), Skin.Dim, new Rectangle(Skin.P(89), Skin.P(52), Skin.P(200), Skin.P(18)), Skin.Left);
        var labels = new[] { "Character", "Class", "Compare to" }; var at = new Control[] { who, cls, tier };
        for (int i = 0; i < 3; i++) Skin.Text(g, labels[i], Skin.Body(12), Skin.Dim, new Rectangle(at[i].Left + Skin.P(4), Skin.P(12), at[i].Width, Skin.P(18)), Skin.Left);
        int fy = ClientSize.Height - Skin.P(32), x = Skin.P(14);
        var names = new[] { "FREE: you own it", "Upgrade to get", "Nothing better", "Not compared" }; var cols = new[] { Skin.Free, Skin.Get, Skin.Best, Skin.None };
        for (int i = 0; i < 4; i++) { using (var br = new SolidBrush(cols[i])) g.FillEllipse(br, x, fy + Skin.P(7), Skin.P(10), Skin.P(10)); int tw = Skin.Width(names[i], Skin.Body(12.5)); Skin.Text(g, names[i], Skin.Body(12.5), Skin.Ink, new Rectangle(x + Skin.P(15), fy, tw + 4, Skin.P(24)), Skin.Left); x += tw + Skin.P(34); }
        Skin.Text(g, status, Skin.Body(12.5), Skin.Ink, new Rectangle(x + Skin.P(16), fy - Skin.P(4), ClientSize.Width - x - Skin.P(30), Skin.P(19)), Skin.Right);
        Skin.Text(g, "Item stats: items.sodeq.org, EQ Resource, EQ Traders", Skin.Body(11), Skin.Dim, new Rectangle(x + Skin.P(16), fy + Skin.P(15), ClientSize.Width - x - Skin.P(30), Skin.P(17)), Skin.Right);
    }
    void Status(string s) { status = s; Invalidate(new Rectangle(0, ClientSize.Height - Skin.P(36), ClientSize.Width, Skin.P(36)), false); }

    // quiet: the check made at startup, which only speaks up in the button when something came in
    void CheckUpdates(bool quiet = false) {
        if (updating) return;
        updating = true; updateButton.Text = "Checking..."; updateButton.Invalidate();
        System.Threading.ThreadPool.QueueUserWorkItem(_ => {
            ItemUpdate.Result result = null; Exception problem = null;
            try { result = ItemUpdate.Run(settings); } catch (Exception ex) { problem = ex; }
            try { BeginInvoke((Action)(() => Updated(result, problem, quiet))); } catch (InvalidOperationException) { }   // the window was closed
        });
    }

    void Updated(ItemUpdate.Result result, Exception problem, bool quiet) {
        updating = false; updateButton.Text = "Check item updates"; updateButton.Invalidate();
        if (quiet) {
            // no box in the player's face at every start; no internet just means trying again next time
            if (problem != null || result.NothingNew) return;
            FullData.Apply(ItemUpdate.FileIn(settings));
            if (result.Added.Count + result.Changed.Count > 0) { updateButton.Text = "Items updated"; updateButton.Invalidate(); Recalculate(); }
            return;
        }
        if (problem != null) { MessageBox.Show(this, "The item list couldn't be checked. Your data is unchanged.\n\n" + problem.Message, "Item updates"); return; }
        FullData.Apply(ItemUpdate.FileIn(settings));
        var text = "items.sodeq.org's list was last updated " + result.Dumped.ToString("MMM d, yyyy") + ".\n\n";
        if (result.NothingNew) text += "Nothing has changed since your last check.";
        else if (result.Added.Count + result.Changed.Count == 0) text += "Nothing is new or changed compared with this app's data.";
        else {
            Func<List<string>, string> some = list => string.Join("\n", list.Take(12).Select(n => "   " + n).ToArray()) + (list.Count > 12 ? "\n   and " + (list.Count - 12).ToString("N0") + " more" : "");
            if (result.Added.Count > 0) text += result.Added.Count.ToString("N0") + " new items and augs:\n" + some(result.Added) + "\n\n";
            if (result.Changed.Count > 0) text += result.Changed.Count.ToString("N0") + " with changed stats:\n" + some(result.Changed) + "\n\n";
            text += "Your advice now uses them. New items count when you wear or own them; the list doesn't say where they drop, so they aren't suggested as upgrades to get.";
        }
        MessageBox.Show(this, text, "Item updates");
        Recalculate();
    }

    // reads only while the box is open, on a low-priority thread, saving its place as it goes
    void ReadAas(string key, string path, AaForm form) {
        var found = Aa.Load(settings, key);
        long size = Game.Length(path);
        Action<bool> pass = done => {
            var copy = new Aa.Ranks { Read = found.Read, From = found.From };
            foreach (var p in found.Log) copy.Log[p.Key] = p.Value;
            var text = done && copy.From == 0 ? "" : "Reading your log, newest first: " + ((size - copy.From) / 1e9).ToString("N1") + " of " + (size / 1e9).ToString("N1") + " GB. Save any time; it carries on next time.";
            try { BeginInvoke((Action)(() => {
                var saved = Aa.Load(settings, key); saved.TakeLog(copy); Aa.Save(settings, key, saved);
                if (!form.IsDisposed) form.FromLog(copy, text); else if (done) Recalculate();
            })); } catch (InvalidOperationException) { }   // the window was closed
        };
        var thread = new System.Threading.Thread(() => { Aa.ReadLog(path, found, () => form.IsDisposed, () => pass(false)); pass(true); });
        thread.IsBackground = true; thread.Priority = System.Threading.ThreadPriority.BelowNormal; thread.Start();
    }

    void EditAas() {
        if (shownKey == null || currentClass == null) return;
        var key = shownKey; var r = Aa.Load(settings, key);
        using (var form = new AaForm(who.Show(key), currentClass, r)) {
            if (File.Exists(LogPath(key))) form.Shown += (s, e) => ReadAas(key, LogPath(key), form);
            if (form.ShowDialog(this) == DialogResult.OK) {
                var saved = Aa.Load(settings, key);
                if (saved.From < r.From || r.Read == 0) r.TakeLog(saved);
                Aa.Save(settings, key, r);
            }
        }
        Recalculate();
    }

    void Tab(int n) {
        for (int i = 0; i < 3; i++) { tabs[i].Active = i == n; tabs[i].Invalidate(); }
        freeList.Visible = n == 0; getList.Visible = n == 1; details.Visible = n == 2;
    }

    // ---- guild tag, remembered so it stays after the /who line scrolls out of reach ----
    // null when no /who line has ever said, "" when the newest one shows no guild
    readonly HashSet<string> searched = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    string GuildOf(string key, string name) {
        var path = Path.Combine(settings, "guild_" + key + ".txt");
        var found = File.Exists(LogPath(key)) ? Game.Guild(LogPath(key), name) : null;
        string kept = null;
        // versions before 17 could leave the file empty after an anonymous line, so an empty one counts as not known
        try { kept = File.ReadAllText(path).Trim(); if (kept == "") kept = null; } catch { }
        if (found == null && kept == null && File.Exists(LogPath(key)) && searched.Add(key)) found = Game.OlderGuild(LogPath(key), name);
        if (found == null) return kept;
        try { Directory.CreateDirectory(settings); File.WriteAllText(path, found); } catch { }
        return found;
    }

    // a logo is built in for a guild when art/guild_<name, letters only>.png exists
    static Image CrestOf(string guild) {
        var file = "guild_" + new string(guild.ToLowerInvariant().Where(char.IsLetter).ToArray()) + ".png";
        return System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceNames().Contains(file) ? Skin.Art(file) : null;
    }

    // the few stats shown as bars; the score itself counts more
    static string[] BarStats(string cls) {
        return ("WAR PAL SHD".Contains(cls) ? "hdex hsta hagi ac hp" : "CLR DRU SHM".Contains(cls) ? "heal_amount hwis hsta ac hp" : "WIZ MAG ENC NEC".Contains(cls) ? "spell_damage hint hsta luck hp" : "hdex atk luck ac hp").Split(new[] { ' ' });
    }

    // ---- deity, remembered per character ----
    string DeityPath(string key) { return Path.Combine(settings, "deity_" + key + ".txt"); }
    void DeityMenu() {
        var key = who.Value; if (key == null) return;
        var menu = DarkMenu.Make(Skin.P(200));
        foreach (var d in Deity.All) { var n = d.Name; DarkMenu.Add(menu, n, Skin.P(200), () => { try { Directory.CreateDirectory(settings); File.WriteAllText(DeityPath(key), n); } catch { } map.God = Deity.Find(n); map.Invalidate(); }); }
        menu.MaximumSize = new Size(0, Skin.P(560)); menu.Show(Cursor.Position);
    }
    void LoadDeity(string key) {
        var n = "Agnostic"; try { if (key != null) n = File.ReadAllText(DeityPath(key)).Trim(); } catch { }
        map.God = Deity.Find(n);
    }

    // ---- character picture ----
    string PortraitPath(string key) { return Path.Combine(settings, "portrait_" + key + ".png"); }
    static Image LoadPicture(string path) { using (var ms = new MemoryStream(File.ReadAllBytes(path))) using (var i = Image.FromStream(ms)) return new Bitmap(i); }
    void PortraitMenu() {
        var key = who.Value; if (key == null) return;
        if (map.Portrait == null) { ChoosePicture(key); return; }
        var menu = DarkMenu.Make(Skin.P(220));
        DarkMenu.Add(menu, "Choose another picture...", Skin.P(220), () => ChoosePicture(key));
        DarkMenu.Add(menu, "Use the class figure", Skin.P(220), () => { try { File.Delete(PortraitPath(key)); } catch { } LoadPortrait(key); });
        menu.Show(Cursor.Position);
    }
    void ChoosePicture(string key) {
        using (var d = new OpenFileDialog { Title = "Pick a picture for " + who.Show(key), Filter = "Pictures|*.png;*.jpg;*.jpeg;*.bmp;*.gif" }) {
            if (d.ShowDialog(this) != DialogResult.OK) return;
            try {
                Directory.CreateDirectory(settings);
                using (var img = LoadPicture(d.FileName)) {
                    double k = Math.Min(1.0, 1200.0 / Math.Max(img.Width, img.Height));
                    using (var small = new Bitmap(img, Math.Max(1, (int)(img.Width * k)), Math.Max(1, (int)(img.Height * k)))) small.Save(PortraitPath(key), ImageFormat.Png);
                }
                LoadPortrait(key);
            } catch (Exception ex) { MessageBox.Show(this, "That picture couldn't be opened.\n\n" + ex.Message, "EQ Gear Advisor"); }
        }
    }
    void LoadPortrait(string key) {
        var old = map.Portrait; map.Portrait = null;
        try { if (key != null && File.Exists(PortraitPath(key))) map.Portrait = LoadPicture(PortraitPath(key)); } catch { }
        if (old != null) old.Dispose();
        map.Rebuild();
    }

    // ---- finding files ----
    static bool HasData(string dir) {
        try { return dir != null && Directory.Exists(dir) && (Directory.GetFiles(dir, "*-Inventory.txt").Length > 0 || File.Exists(Path.Combine(dir, "eqgame.exe"))); }
        catch { return false; }
    }
    string FindFolder() {
        var tries = new List<string>();
        try { tries.Add(File.ReadAllText(Path.Combine(settings, "folder.txt")).Trim()); } catch { }
        var pub = Environment.GetEnvironmentVariable("PUBLIC");
        if (pub != null) {
            tries.Add(Path.Combine(pub, @"Daybreak Game Company\Installed Games\EverQuest"));
            tries.Add(Path.Combine(pub, @"Sony Online Entertainment\Installed Games\EverQuest"));
        }
        var pf = Environment.GetEnvironmentVariable("ProgramFiles(x86)");
        if (pf != null) tries.Add(Path.Combine(pf, @"Steam\steamapps\common\Everquest F2P"));
        return tries.FirstOrDefault(HasData);
    }
    bool ChooseFolder() {
        using (var d = new FolderBrowserDialog { Description = "Pick your EverQuest folder" }) {
            if (d.ShowDialog(this) != DialogResult.OK) return false;
            folder = d.SelectedPath; logSizes.Clear(); active = null;
            try { Directory.CreateDirectory(settings); File.WriteAllText(Path.Combine(settings, "folder.txt"), folder); } catch { }
            return true;
        }
    }
    string LogPath(string key) { return Path.Combine(Path.Combine(folder, "Logs"), "eqlog_" + key + ".txt"); }
    string ExportPath(string key) { return Path.Combine(folder, key + "-Inventory.txt"); }
    string AchievementsPath(string key) { return Path.Combine(folder, key + "-Achievements.txt"); }

    // A character is playing while the game writes to its log. With one game running the window follows it.
    // With several running, each character gets a window of its own (see OpenWindows).
    void FindActive() {
        if (pinned != null) active = pinned;
        var dir = Path.Combine(folder, "Logs");
        if (!Directory.Exists(dir)) return;
        var files = Directory.GetFiles(dir, "eqlog_*_*.txt");
        bool first = logSizes.Count == 0;
        var now = DateTime.Now;
        var writing = new List<string>();
        foreach (var f in files) {
            var key = Path.GetFileNameWithoutExtension(f).Substring(6);
            var len = Game.Length(f);
            if (first) { var written = File.GetLastWriteTime(f); if ((now - written).TotalSeconds < 60) grew[key] = written; }
            else if (logSizes.ContainsKey(key) && len > logSizes[key]) { grew[key] = now; writing.Add(key); }
            logSizes[key] = len;
        }
        if (pinned != null) return;
        if (active == null && files.Length > 0)
            active = Path.GetFileNameWithoutExtension(files.OrderByDescending(f => File.GetLastWriteTime(f)).First()).Substring(6);
        else if (writing.Count > 0 && !writing.Contains(active, StringComparer.OrdinalIgnoreCase) && Clients() < 2) active = writing[0];
    }

    static int Clients() {
        var games = Process.GetProcessesByName("eqgame");
        foreach (var p in games) p.Dispose();
        return games.Length;
    }

    // One more copy of the app for each other character in game. It stays on that character.
    void OpenWindows() {
        if (pinned != null || Clients() < 2) return;
        var now = DateTime.Now;
        // a window closed by hand comes back only after that character has been away for five minutes
        foreach (var k in opened.Keys.ToList()) if (opened[k].HasExited && (!grew.ContainsKey(k) || (now - grew[k]).TotalMinutes > 5)) opened.Remove(k);
        foreach (var k in grew.Keys.ToList()) {
            if ((now - grew[k]).TotalSeconds > 60 || opened.ContainsKey(k) || k.Equals(who.Value, StringComparison.OrdinalIgnoreCase)) continue;
            var exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
            var dir = folder.TrimEnd('\\'); if (dir.EndsWith(":")) dir += "\\\\";
            var args = "--folder \"" + dir + "\" --character \"" + k + "\" --parent " + Process.GetCurrentProcess().Id + " --place " + (opened.Count + 1);
            bool mono = Path.DirectorySeparatorChar == '/';
            var start = new ProcessStartInfo(mono ? "mono" : exe, mono ? "\"" + exe + "\" " + args : args) { UseShellExecute = false };
            try { opened[k] = Process.Start(start); } catch (Exception ex) { Status("Couldn't open a window for " + who.Show(k) + ": " + ex.Message); }
        }
    }

    // a character's window closes along with the main one
    void CloseWithParent() {
        if (parent == 0) return;
        try { using (var p = Process.GetProcessById(parent)) if (!p.HasExited) return; } catch { }
        Close();
    }

    // A dated copy of each inventory export, so gear can later be matched to the fights in the log.
    readonly Dictionary<string, DateTime> kept = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
    void KeepHistory(string key) {
        try {
            var path = ExportPath(key);
            if (!File.Exists(path)) return;
            var time = File.GetLastWriteTime(path);
            DateTime seen;
            // wait until the game has finished writing
            if ((kept.TryGetValue(key, out seen) && seen == time) || (DateTime.Now - time).Duration().TotalSeconds < 2) return;
            var text = File.ReadAllBytes(path);
            var dir = Path.Combine(Path.Combine(settings, "history"), key);
            Directory.CreateDirectory(dir);
            var last = Directory.GetFiles(dir, "*.txt").OrderBy(f => f).LastOrDefault();
            if (last == null || !File.ReadAllBytes(last).SequenceEqual(text)) File.WriteAllBytes(Path.Combine(dir, time.ToString("yyyyMMdd-HHmmss") + ".txt"), text);
            kept[key] = time;
        } catch { }   // tried again on the next tick
    }

    void Reload(bool force) {
        if (folder == null || !Directory.Exists(folder)) { Status("Pick your EverQuest folder with the button at the top right."); return; }
        try {
            icons.SetFolder(folder);
            FindActive();
            var keys = Directory.GetFiles(folder, "*-Inventory.txt").Select(f => Path.GetFileName(f)).Select(f => f.Substring(0, f.Length - "-Inventory.txt".Length)).ToList();
            if (active != null && !keys.Contains(active, StringComparer.OrdinalIgnoreCase)) keys.Add(active);
            if (pinned != null && !keys.Contains(pinned, StringComparer.OrdinalIgnoreCase)) keys.Add(pinned);
            if (pinned == null) foreach (var k in keys) KeepHistory(k);
            busy = true;
            var previous = who.Value;
            if (!keys.SequenceEqual(who.Items)) { who.Items.Clear(); who.Items.AddRange(keys); who.Invalidate(); }
            var want = follow.On && active != null ? active : previous ?? pinned;
            var index = want == null ? -1 : keys.FindIndex(k => k.Equals(want, StringComparison.OrdinalIgnoreCase));
            if (index < 0 && keys.Count > 0) index = keys.IndexOf(keys.OrderByDescending(k => File.Exists(ExportPath(k)) ? File.GetLastWriteTime(ExportPath(k)) : DateTime.MinValue).First());
            who.Index = index;
            busy = false;
            var key = who.Value;
            var stamp = key + "|" + (key != null && File.Exists(ExportPath(key)) ? File.GetLastWriteTimeUtc(ExportPath(key)).Ticks : 0) + "|" + active
                + "|" + (key != null && File.Exists(AchievementsPath(key)) ? File.GetLastWriteTimeUtc(AchievementsPath(key)).Ticks : 0);
            if (force || stamp != lastStamp) { lastStamp = stamp; LoadClass(); Recalculate(); }
        } catch (IOException) { lastStamp = ""; }   // the game is still writing; try again shortly
        catch (Exception ex) { Status("Problem reading the folder: " + ex.Message); }
        finally { busy = false; }
    }

    void SaveClass() {
        var key = who.Value; if (key == null) return;
        try { Directory.CreateDirectory(settings); File.WriteAllText(Path.Combine(settings, "class_" + key + ".txt"), cls.Value); } catch { }
    }
    void LoadClass() {
        var key = who.Value; if (key == null) return;
        var value = "Auto";
        try { value = File.ReadAllText(Path.Combine(settings, "class_" + key + ".txt")).Trim(); } catch { }
        busy = true; cls.Index = Math.Max(0, cls.Items.IndexOf(value)); busy = false;
    }

    static string DetectClass(Export x) {
        List<string> left = null;
        foreach (var g in x.Gear) {
            var it = Data.Find(g.Name);
            if (it == null || it.Classes[0] == "*") continue;
            left = left == null ? it.Classes.ToList() : left.Intersect(it.Classes).ToList();
        }
        return left != null && left.Count == 1 ? left[0] : null;
    }

    static int IconOf(string name) { var i = Data.Find(name); if (i != null) return i.Icon; var a = Data.FindAug(name); return a == null ? 0 : a.Icon; }

    void Recalculate() {
        var key = who.Value;
        Trophies.Load(settings, key);
        results = new List<SlotResult>(); augs = new List<AugSwap>(); getAugs = new List<AugSwap>(); musts = new List<Must>(); changes = new List<Change>(); export = null; currentClass = null; source = null;
        map.Slots.Clear(); map.Bars.Clear(); map.Message = map.Sub = map.ClassTag = ""; map.Heading = ""; map.Crest = null;
        LoadDeity(key);
        try { Fill(key); }
        finally {
            Text = (key == null ? "" : who.Show(key) + " - ") + "EQ Gear Advisor - version " + AppUpdate.Number;
            LoadPortrait(key); freeList.Invalidate(); getList.Invalidate();
            if (export == null || currentClass == null) { freeList.Empty = getList.Empty = "Getting started\n\n1. In game, type /outputfile inventory (and /outputfile achievements for cloak quests)\n2. Type /log on, then /who yourself\n3. Pick your EverQuest folder at the top right if nothing shows\n\nThis app only reads those files. It never touches the game."; freeList.SetRows(new List<Row>()); getList.SetRows(new List<Row>()); details.Clear(); tabs[0].Text = "FREE upgrades"; tabs[1].Text = "Upgrades to get"; }
        }
    }

    void Fill(string key) {
        if (key == null) { map.Message = "No characters found yet.\n\nIn game type:\n/outputfile inventory"; return; }
        var name = key.Split(new[] { '_' })[0];
        map.Heading = name;
        var live = key.Equals(active, StringComparison.OrdinalIgnoreCase) && Process.GetProcessesByName("eqgame").Length > 0;
        if (!File.Exists(ExportPath(key))) {
            map.Message = name + (live ? " is logged in" : "") + ", but has no gear file yet.\n\nIn game type:\n/outputfile inventory";
            Status("Waiting for " + name + "'s gear file."); return;
        }
        export = Game.ReadExport(ExportPath(key));
        var seen = File.Exists(LogPath(key)) ? Game.Who(LogPath(key), name) : null;
        var chosen = cls.Value;
        currentClass = chosen != "Auto" ? chosen : seen != null ? seen[0] : DetectClass(export);
        Status((live ? name + " is logged in. " : "") + "Gear as of " + export.Time.ToString("MMM d, h:mm tt") + ". To refresh: /outputfile inventory" +
            (active == null ? ". For auto-follow: /log on" : "") + (icons.Found ? "" : ". No item pictures"));
        if (currentClass == null) { map.Message = "I couldn't tell the class.\nPick it in the Class box, or type\n/who " + name + " in game."; return; }

        var full = Rules.ClassNames.First(p => p.Value == currentClass).Key;
        map.Sub = (seen == null ? "" : "Level " + seen[1] + " ") + full; map.ClassTag = currentClass;
        var guild = GuildOf(key, name); map.Crest = CrestOf(guild ?? "");
        if (guild == null) map.Sub += "   (type /who to show your guild)";
        else if (guild != "" && map.Crest == null) map.Sub = "<" + guild + ">   " + map.Sub;
        level = 0; if (seen != null) int.TryParse(seen[1], out level);
        // what you already wear proves a level, in case the last /who is old
        if (level > 0) level = Math.Max(level, export.Gear.Select(g => Data.Find(g.Name)).Where(it => it != null).Select(it => it.Level).DefaultIfEmpty(0).Max());
        shownKey = key; achieved = Achievements.Read(AchievementsPath(key)); ranks = Aa.Load(settings, key); Advisor.AttackCap = Aa.AttackCap(ranks);
        Aa.Totals(ranks, currentClass, out aaHp, out aaMana, out aaAc);
        results = Advisor.Gear(export, currentClass, tier.Index == 0 ? "T2" : "T1", level);
        goals = panel.Waiting && panelKey == key ? panel.Current : Goals.Load(settings, key); panelKey = key;
        heroics = Advisor.HeroicTotals(export);
        if (advanced.On) {
            augs = goals.Any ? Advisor.Augs(export, currentClass, level, goals) : new List<AugSwap>();
            getAugs = goals.Any ? Advisor.Augs(Advisor.After(export, augs), currentClass, level, goals, true) : new List<AugSwap>();
            panel.Show(goals, heroics, Advisor.HeroicTotals(Advisor.After(export, augs)), Advisor.HeroicTotals(Advisor.After(export, augs.Concat(getAugs).ToList())));
        } else { augs = Advisor.Augs(export, currentClass, level); getAugs = new List<AugSwap>(); }
        musts = Advisor.MustHaves(export, currentClass);
        changes = Advisor.Conversions(export, currentClass, level);
        var free = new List<Row>(); var get = new List<Row>();

        foreach (var g in export.Gear) {
            var v = new SlotView { Item = g.Name, Icon = IconOf(g.Name), Tip = g.Label + ": " + g.Name };
            var r = results.FirstOrDefault(q => q.Now == g);
            int freeAugs = augs.Count(a => a.Slot == g.Label);
            if (r != null && r.Old != null) {
                if (r.Free != null) { v.Kind = 1; v.Edge = Skin.Free; v.Badge = "FREE"; v.Tip += "\nFREE: " + r.Free.Item.Name + "\nin " + r.Free.Where; }
                else if (r.Get != null) { v.Kind = 2; v.Edge = Skin.Get; v.Badge = Rules.Pct(r.Get.Gain); }
                else { v.Kind = 3; v.Edge = Skin.Best; }
                if (r.Get != null) v.Tip += "\nTo get: " + r.Get.Item.Name + "  " + Rules.Pct(r.Get.Gain) + (currentClass == "WIZ" ? "" : " estimated");
            }
            if (freeAugs > 0) { v.Kind = 1; v.Edge = Skin.Free; v.Badge = r != null && r.Free != null ? "FREE" : "FREE aug"; v.Tip += "\nFREE: better aug in your bags or bank"; }
            // say so on the map, so a box with initials doesn't read as "nothing better"
            else if (r != null && r.Old == null && g.Name != "Empty") { v.Badge = "NO STATS"; v.Edge = Skin.None; v.Tip += "\nNo stats on file, so no advice for this slot"; }
            map.Slots[g.Label] = v;
        }
        var kind = SpecialAugs.MustHave(currentClass);
        var tips = Tips();
        for (int i = 0; i < tips.Count; i++)
            get.Add(new Row { Slot = "tip:" + i, Title = tips[i][1], Icon = 0, Badge = "TIP", Line1 = tips[i][2], Line2 = "Click to see why", Accent = Skin.Get });
        foreach (var m in musts) {
            var row = new Row { Slot = "aug:" + m.Aug, Title = m.Aug, Icon = IconOf(m.Aug), Badge = "MUST",
                Line1 = m.Where != null ? In(m.Where) : "You don't own one for this spot",
                Line2 = "Missing " + MustType(m).ToLowerInvariant() + " aug" + (m.Effect > 0 ? ". Effect about " + Rules.Pct(m.Effect.Value) + ", estimated" : ""), Accent = m.Where != null ? Skin.Free : Skin.Get };
            (m.Where != null ? free : get).Add(row);
        }
        foreach (var r in results.Where(r => r.Free != null).OrderByDescending(r => r.Free.Gain))
            free.Add(new Row { Slot = r.Now.Label, Title = r.Free.Item.Name, Icon = r.Free.Item.Icon, Badge = r.Now.Label + "  " + Rules.Pct(r.Free.Gain), Line1 = "In " + r.Free.Where + ". Replaces " + r.Now.Name, Parts = Parts(Changed(r.Old, r.Free.Item)), Accent = Skin.Free });
        foreach (var a in augs)
            free.Add(new Row { Slot = a.Slot, Title = a.New, Icon = IconOf(a.New), Badge = a.Slot + " aug" + (advanced.On ? "" : "  " + Rules.Pct(a.Gain)), Line1 = In(a.Where) + (a.Old == "Empty" ? ". Fills an empty slot" : ". Replaces " + a.Old), Parts = Parts(a.Changes, a.Old == "Empty" ? null : "Needs a distiller", a.Unsure ? "Check it fits" : null), Accent = Skin.Free });
        for (int i = 0; i < changes.Count; i++)
            free.Add(new Row { Slot = "convert:" + i, Title = changes[i].To, Icon = IconOf(changes[i].To), Badge = "CONVERT", Line1 = "Convert your " + changes[i].From,
                Line2 = changes[i].Where + (changes[i].Note != "" ? ". " + changes[i].Note : ""), Accent = Skin.Free });
        var ps = export.Gear.FirstOrDefault(g => g.Base == "Power Source");
        if (ps != null && ps.Name == "Empty") {
            var mainStat = Scoring.MainStat(currentClass);
            Func<string, int> worth = n => Data.FindAug(n) != null ? Data.FindAug(n).Get(mainStat) : Data.Find(n).S[mainStat];
            source = export.Spare.Where(s => s.Name.EndsWith(" Source") && (Data.FindAug(s.Name) != null || (Data.Find(s.Name) != null && Data.Find(s.Name).Fits(currentClass, "Power Source")))).OrderByDescending(s => worth(s.Name)).FirstOrDefault();
            if (source != null) {
                free.Add(new Row { Slot = ps.Label, Title = source.Name, Icon = IconOf(source.Name), Badge = "Power Source", Line1 = In(source.Where), Line2 = "Slot is empty. Check your class can use it.", Accent = Skin.Free });
                map.Slots[ps.Label] = new SlotView { Item = "Empty", Badge = "FREE", Kind = 1, Edge = Skin.Free, Tip = "Power Source: empty\nFREE: " + source.Name + "\nin " + source.Where };
            }
        }
        // the next step of anything that levels up as you wear it
        foreach (var g in export.Gear) {
            var e = Evolving.Of(g.Name);
            if (e == null || e.Next == null) continue;
            get.Add(new Row { Slot = g.Label, Title = e.Next.Item.Name, Icon = 0, Badge = "LEVEL UP",
                Line1 = e.Quest == "" ? "Wear yours and gain item experience" : "Quest: " + e.Quest + ". " + AchievementShort(e),
                Parts = Parts(Changed(e.Item, e.Next.Item)), Accent = Skin.Get });
        }
        foreach (var r in results.Where(r => r.Get != null).OrderByDescending(r => r.Get.Gain))
            get.Add(new Row { Slot = r.Now.Label, Title = r.Get.Item.Name, Icon = r.Get.Item.Icon, Badge = r.Now.Label + "  " + Rules.Pct(r.Get.Gain), Line1 = "Replaces " + r.Now.Name, Parts = Parts(Changed(r.Old, r.Get.Item)), Accent = Skin.Get });

        // aug slots with nothing in them that no spare aug above fills
        var open = OpenAugSlots();
        if (open.Count > 0) {
            int n = open.Sum(o => o.Value.Count);
            get.Add(new Row { Slot = "open:", Title = n + (n == 1 ? " empty aug slot" : " empty aug slots"), Icon = 0, Badge = "Augs", Line1 = string.Join(", ", open.Select(o => o.Key).ToArray()), Line2 = "Any aug there is a gain. Click for the slot types.", Accent = Skin.Get });
        }
        foreach (var g in export.Gear.Where(g => g.Name != "Empty" && results.Any(r => r.Now == g && r.Old == null)))
            get.Add(new Row { Slot = g.Label, Title = g.Name, Icon = 0, Badge = g.Label, Line1 = "No stats on file for this item", Line2 = "So this slot gets no advice", Accent = Skin.None });
        freeList.Empty = "Nothing in your bags or bank beats what you're wearing."; getList.Empty = "Nothing on file scores higher than what you're wearing.";
        if (advanced.On) { free = SwapRows(augs, true); get = SwapRows(getAugs, false); }
        int owned = free.Count;
        shareText = "EQ Gear Advisor - " + who.Show(who.Value) + Environment.NewLine + Listed(advanced.On ? "Aug swaps with augs you own" : "FREE upgrades (already yours)", free) + Listed(advanced.On ? "Augs to get" : "Upgrades to get", get);
        foreach (var list in new[] { free, get })
            if (list.Count > 0) list.Add(new Row { Slot = "copy:", Title = "Copy your upgrade list", Badge = "COPY", Line1 = "Puts both lists on the clipboard", Line2 = "Paste it anywhere to share or keep it", Accent = Skin.Gold });
        freeList.SetRows(free); getList.SetRows(get);
        if (advanced.On) {
            freeList.Empty = goals.Any ? "No aug you own gets you closer to your targets." : "Set your targets on the left, for example Set all to 4000.";
            getList.Empty = goals.Any ? "No newer aug on file gets you closer." : freeList.Empty;
        }
        tabs[0].Text = "FREE upgrades (" + owned + ")"; tabs[1].Text = "Upgrades to get (" + get.Count(r => r.Accent != Skin.None && r.Slot != "open:" && r.Slot != "copy:" && r.Badge != "TIP") + ")";
        if (advanced.On) { tabs[0].Text = "Swaps you own (" + augs.Count + ")"; tabs[1].Text = "Augs to get (" + getAugs.Count + ")"; }

        var known = results.Where(r => r.Old != null).ToList();
        foreach (var k in BarStats(currentClass))
        {
            int flat = (k == "hp" ? aaHp : k == "ac" ? aaAc : 0) + (int)Trophies.Of(k);
            map.Bars.Add(new StatBar { Name = Rules.Labels[k], Now = flat + known.Sum(r => r.Old.S[k]), Free = flat + known.Sum(r => (r.Free == null ? r.Old : r.Free.Item).S[k]),
                All = flat + known.Sum(r => (r.Get != null ? r.Get.Item : r.Free != null ? r.Free.Item : r.Old).S[k]) });
        }
        var extra = new[] { aaHp + aaAc > 0 ? "AAs" : null, Trophies.Sum.Values.Any(v => v != 0) ? "trophies" : null }.Where(t => t != null).ToArray();
        map.Ids = export.Gear.SelectMany(g => new[] { g.Id }.Concat(g.AugIds.Values)).ToList();
        map.PlusNote = "Gear and augs" + (extra.Length > 0 ? ", plus " + string.Join(" and ", extra) : "") + " counted";
        var plus = new Dictionary<string, double>();
        plus["hp"] = aaHp + Trophies.Of("hp"); plus["mana"] = aaMana; plus["ac"] = aaAc + Trophies.Of("ac"); plus["attack"] = Trophies.Of("atk");
        plus["spelldmg"] = Trophies.Of("spell_damage"); plus["healamt"] = Trophies.Of("heal_amount");
        foreach (var k in new[] { "str", "sta", "agi", "dex", "wis", "int" }) plus["heroic_" + k] = Trophies.Of("h" + k);
        plus["heroic_cha"] = Trophies.Of("hcha");
        map.Plus = plus;
        if (selected == "" || !map.Slots.ContainsKey(selected)) selected = free.Select(r => r.Slot).FirstOrDefault(map.Slots.ContainsKey) ?? "Head";
        ShowSlot(selected);
    }

    string shareText = "";

    string panelKey;
    // a window of its own, holding a copy of the gear as it was when opened
    void LookForNewVersion(string startFolder) {
        var exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
        var thread = new System.Threading.Thread(() => {
            AppUpdate.CleanUp(exe);
            AppUpdate.Release found;
            // no internet or a changed page just means no offer this time
            try { found = AppUpdate.Newer(); } catch { return; }
            if (found == null) return;
            try { BeginInvoke((Action)(() => OfferVersion(found, exe, startFolder))); } catch (InvalidOperationException) { }
        }) { IsBackground = true };
        thread.Start();
    }

    void OfferVersion(AppUpdate.Release found, string exe, string startFolder) {
        if (MessageBox.Show(this, "Version " + found.Version + " is out. You have version " + AppUpdate.Current + ".\n\nDownload and install it now? The app will restart.", "New version",
                MessageBoxButtons.YesNo, MessageBoxIcon.Information) != DialogResult.Yes) return;
        Status("Downloading version " + found.Version + "...");
        var thread = new System.Threading.Thread(() => {
            Exception failed = null;
            try { AppUpdate.Install(found, exe); } catch (Exception ex) { failed = ex; }
            BeginInvoke((Action)(() => {
                if (failed != null) {
                    if (MessageBox.Show(this, "Couldn't install it: " + failed.Message + "\n\nOpen the download page instead?", "New version", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                        try { Process.Start(AppUpdate.FolderLink); } catch { }
                    return;
                }
                var args = startFolder == null ? "" : "--folder \"" + startFolder.TrimEnd('\\') + "\"";
                bool mono = Path.DirectorySeparatorChar == '/';
                try { Process.Start(new ProcessStartInfo(mono ? "mono" : exe, mono ? "\"" + exe + "\" " + args : args) { UseShellExecute = false }); Close(); }
                catch (Exception ex) { MessageBox.Show(this, "Installed. Close the app and open it again to use version " + found.Version + ". (" + ex.Message + ")", "New version"); }
            }));
        }) { IsBackground = false };
        thread.Start();
    }

    void EditTrophies() {
        var key = who.Value; if (key == null) return;
        using (var form = new TrophyForm(who.Show(key), Trophies.Picked(settings, key))) {
            if (form.ShowDialog(this) != DialogResult.OK) return;
            Trophies.Load(settings, key); var before = Trophies.Sum;
            Trophies.Save(settings, key, form.Picked); Trophies.Load(settings, key);
            // a number typed from the Stats window already had the trophies in it, so it stays as typed
            var typed = Goals.Load(settings, key);
            foreach (var k in Goals.Keys) if (typed.Extra[k] != 0) typed.Extra[k] -= (int)(Trophies.Of(k) - before[k]);
            typed.Save(settings, key);
        }
        if (picker != null && !picker.IsDisposed) picker.Close();
        Recalculate();
    }
    void OpenPicker() {
        if (export == null || currentClass == null) return;
        if (picker != null && !picker.IsDisposed) picker.Close();
        picker = new AugPicker(who.Show(who.Value), export, currentClass, level);
        picker.Show(this);
    }
    // one row per swap, in the order of the worn slots: what to take out and what to put in
    List<Row> SwapRows(List<AugSwap> swaps, bool owned) {
        var order = export.Gear.Select(g => g.Label).ToList();
        return swaps.OrderBy(a => order.IndexOf(a.Slot)).ThenBy(a => a.Number).Select(a => new Row { Slot = a.Slot, Title = a.New, Icon = IconOf(a.New), Badge = a.Slot + " slot " + a.Number,
            Line1 = (a.Old == "Empty" ? "Empty now, put this in" : "Take out " + a.Old + ", put this in") + (owned ? " (" + (a.Where.StartsWith("inside") ? a.Where : "in " + a.Where) + ")" : ""),
            Parts = Parts(a.Changes, a.Unsure ? "Check it fits" : null), Accent = owned ? Skin.Free : Skin.Get }).ToList();
    }
    void TabNames() { if (advanced.On) { tabs[0].Text = "Swaps you own"; tabs[1].Text = "Augs to get"; } }
    static string Listed(string heading, List<Row> rows) {
        var lines = rows.Where(r => r.Badge != "TIP" && r.Accent != Skin.None).Select(r => "  [" + r.Badge + "] " + r.Title + " - " + r.Line1).ToArray();
        return Environment.NewLine + heading + Environment.NewLine + (lines.Length == 0 ? "  none" : string.Join(Environment.NewLine, lines)) + Environment.NewLine;
    }
    void CopyList() {
        try { Clipboard.SetText(shareText); } catch (Exception ex) { MessageBox.Show(this, "The clipboard is busy. Try again.\n\n" + ex.Message, "Copy list"); return; }
        MessageBox.Show(this, "Your upgrade list is on the clipboard. Press Ctrl+V to paste it.", "Copy list");
    }

    static string In(string where) { return where.StartsWith("inside") ? "I" + where.Substring(1) : "In " + where; }

    // every stat that differs, ups first
    static List<StatChange> Changed(Item a, Item b) {
        var list = Data.Keys.Where(k => a.S[k] != b.S[k]).Select(k => new StatChange { Key = k, Old = a.S[k], New = b.S[k] }).OrderBy(c => c.New < c.Old).ToList();
        TotalHp.Put(list, a.S["hp"], a.S["hsta"], b.S["hp"], b.S["hsta"]);
        return list;
    }
    static List<KeyValuePair<string, Color>> Parts(List<StatChange> changes, params string[] notes) {
        return changes.Select(c => new KeyValuePair<string, Color>(Rules.Labels[c.Key].Replace("Heroic ", "H. ") + " " + (c.New > c.Old ? "+" : "") + (c.New - c.Old).ToString("N0"), c.New > c.Old ? Skin.Best : Skin.Bad))
            .Concat(notes.Where(n => n != null).Select(n => new KeyValuePair<string, Color>(n, Skin.Dim))).ToList();
    }
    void StatLine(StatChange c) {
        Line("    " + Rules.Labels[c.Key] + (c.Key == "thp" ? " (about)" : "") + ": " + c.Old.ToString("N0") + " \u2192 " + c.New.ToString("N0") + "  (" + (c.New > c.Old ? "+" : "") + (c.New - c.Old).ToString("N0") + ")", false, c.New > c.Old ? Skin.Best : Skin.Bad);
    }

    void Line(string text, bool bold = false, Color? color = null) {
        details.Add(text, bold, color ?? Skin.Ink);
    }

    void ShowSlot(string slot) {
        selected = slot; map.Selected = slot; map.Rebuild(); details.Clear();
        if (export == null || currentClass == null) return;
        if (slot.StartsWith("aug:")) { ShowMust(slot.Substring(4)); return; }
        if (slot.StartsWith("tip:")) {
            var tips = Tips(); int at = int.Parse(slot.Substring(4));
            if (at < tips.Count) { Line(tips[at][1], true, Skin.Gold); Line(tips[at][3]); }
            return;
        }
        if (slot.StartsWith("convert:")) {
            int at = int.Parse(slot.Substring(8));
            if (at >= changes.Count) return;
            var c = changes[at];
            Line("Convert this one", true, Skin.Gold);
            Line(c.Where + ": " + c.From);
            Line("\nTo: " + c.To, true, Skin.Free);
            Line("Effect: " + c.Effect + (c.Value != null ? ", about " + Rules.Pct(c.Value.Value) + ", estimated" : ""));
            if (c.Note != "") Line(c.Note, false, Skin.Dim);
            return;
        }
        if (slot == "open:") {
            Line("Empty aug slots", true, Skin.Gold);
            foreach (var o in OpenAugSlots()) Line(o.Key + ": " + string.Join(", ", o.Value.ToArray()));
            return;
        }
        var g = export.Gear.FirstOrDefault(x => x.Label == slot);
        if (g == null) return;
        var old = Data.Find(g.Name);
        var card = ItemCard.For(g, folder, level, icons);
        if (card != null) details.Add(card);
        else { Line(slot, true, Skin.Gold); Line(g.Name, true); }
        if (card == null && old != null) {
            if (old.Focus != "") Line("Focus: " + old.Focus, false, Skin.Dim);
            if (old.Effect != "") Line("Effect: " + old.Effect, false, Skin.Dim);
        }
        if (g.Base == "Primary" || (g.Base == "Secondary" && IsSecondWeapon(g))) ShowWeaponAugs(g);
        // every aug slot: its number, the type it accepts, and what's in it
        if (card == null && g.AugSlots.Count > 0) Line("\nAug slots", true, Skin.Gold);
        foreach (var n in g.AugSlots.OrderBy(p => p.Key).Where(p => card == null)) {
            var t = old != null && n.Key <= old.AugTypes.Length ? old.AugTypes[n.Key - 1] : "";
            Line("\nSlot " + n.Key + (t == "" ? ": type not on file" : ": type " + t + " (" + TypeTakes(t, g) + ")"), true);
            var a = n.Value;
            if (a == "Empty") { Line("    Empty", false, Skin.Get); continue; }
            var s = Data.FindAug(a);
            var stat = s == null ? "" : string.Join(", ", Rules.Weights(currentClass).Keys.Where(k => s.Get(k) > 0).Select(k => Rules.Labels[k] + " " + s.Get(k).ToString("N0")).ToArray());
            Line("    " + a); if (stat != "") Line("    " + stat, false, Skin.Dim);
            string weapon; if (Data.WeaponAugs.TryGetValue(a, out weapon)) Line("    " + weapon, false, Skin.Dim);
        }
        foreach (var t in Tips().Where(t => t[0] == slot)) { Line("\n" + t[1], true, Skin.Get); Line(t[3]); }
        ShowNextStep(g);
        // melee classes need damage to rank a weapon
        var now = Data.Find(g.Name);
        if (now != null && Advisor.IsHand(g) && Data.Items.Values.Any(c => c.New && c.Slots.Contains(g.Base) && c.Fits(currentClass, g.Base) && c.Style == now.Style && Advisor.WeaponGain(export, currentClass, g, now, c) == null))
            Line("\nSome newer weapons have no damage on file yet, so they aren't ranked.", false, Skin.Get);
        var r = results.FirstOrDefault(x => x.Now == g);
        if (source != null && g.Base == "Power Source") Line("\nFREE: " + source.Name + " is in " + source.Where + ".", true, Skin.Free);
        else if (r == null) Line("\nThis slot isn't compared.", false, Skin.Dim);
        else if (r.Old == null) Line("\nNo stats on file for this item, so it isn't compared.", false, Skin.Dim);
        else {
            if (r.Free != null) Compare(r, r.Free, "FREE: you own it (" + r.Free.Where + ")", Skin.Free);
            if (r.Get != null) Compare(r, r.Get, "To get: " + (r.Get.Item.Tier == "T2" ? "raid tradeskill (needs a dropped lining)" : "raid drop"), Skin.Get);
            if (r.Free == null && r.Get == null) Line("\nNo better item on file for your class.", true, Skin.Best);
        }
        foreach (var a in getAugs.Where(a => a.Slot == slot)) {
            Line("\nAug to get: " + a.New, true, Skin.Get);
            Line((a.Old == "Empty" ? "Goes in empty aug slot " : "Replaces " + a.Old + " in aug slot ") + a.Number + ".");
            foreach (var c in a.Changes) StatLine(c);
        }
        foreach (var a in augs.Where(a => a.Slot == slot)) {
            Line("\nFREE aug: " + a.New, true, Skin.Free);
            if (!advanced.On) Line("About " + Rules.Pct(a.Gain) + ", estimated.");
            Line(In(a.Where) + (a.Old == "Empty" ? ". Goes in empty aug slot " + a.Number : ". Replaces " + a.Old + " in aug slot " + a.Number) + ".");
            Line(a.Unsure ? "    Check it fits in game: its slot types aren't confirmed." : "    Fits this slot type. " + (Fit.Level(a.New) > 0 ? "Needs level " + Fit.Level(a.New) + "." : "Required level isn't on file."), false, a.Unsure ? Skin.Get : Skin.Dim);
            foreach (var c in a.Changes) StatLine(c);
            if (a.Old != "Empty") Line("Taking " + a.Old + " out safely uses a distiller.", false, Skin.Get);
        }
    }

    // worn slot, then "slot 5 (type 8)" for each one left open
    List<KeyValuePair<string, List<string>>> OpenAugSlots() {
        var list = new List<KeyValuePair<string, List<string>>>();
        foreach (var g in export.Gear) {
            var item = Data.Find(g.Name);
            if (item == null) continue;
            var open = g.AugSlots.Where(p => p.Value == "Empty" && p.Key <= item.AugTypes.Length && (item.AugTypes[p.Key - 1] == "3" || item.AugTypes[p.Key - 1] == "5" || item.AugTypes[p.Key - 1] == "7" || item.AugTypes[p.Key - 1] == "8")
                    && !augs.Concat(getAugs).Any(a => a.Slot == g.Label && a.Number == p.Key))
                .Select(p => "slot " + p.Key + " (type " + item.AugTypes[p.Key - 1] + ")").ToList();
            if (open.Count > 0) list.Add(new KeyValuePair<string, List<string>>(g.Label, open));
        }
        return list;
    }

    // 1 or 2 for a one- or two-handed main weapon, 0 when the export gives no way to tell
    int HandsOf(Worn g) {
        if (g == null || g.Name == "Empty") return 0;
        if (g.Augs.Any(a => a.Contains(" Sharpened "))) return 2;
        if (g.Augs.Any(a => a.Contains(" Honed ")) || export.Gear.Any(o => o.Base == "Secondary" && o.Name != "Empty")) return 1;
        if (Regex.IsMatch(g.Name, @"\b(Staff|Greatstaff|Battlestaff|Greatsword|Greataxe|Claymore|Spear|Halberd|Maul)\b")) return 2;
        return Regex.IsMatch(g.Name, @"\b(Wand|Athame|Dagger|Dirk|Mace|Rapier)\b") ? 1 : 0;
    }

    // a weapon in the off hand, as opposed to a shield or another held item
    static bool IsSecondWeapon(Worn g) {
        if (g.Name == "Empty") return false;
        var item = Data.Find(g.Name);
        if (item != null) return item.Slots.Contains("Primary") && !item.Slots.Contains("Range");
        return g.Augs.Any(a => a.Contains(" Honed ")) || Regex.IsMatch(g.Name, @"(?i)(sword|blade|dagger|dirk|mace|axe|rapier|scimitar|hammer|club|fist|claw|katana)\b");
    }

    // the best augs for a weapon by class, from primary-augs.tsv. A blank cell means none is known.
    void ShowWeaponAugs(Worn g) {
        var cells = new Dictionary<string, string>();
        using (var sr = new StreamReader(System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("primary-augs.tsv"))) {
            var head = sr.ReadLine().Split(new[] { '\t' });
            string line;
            while ((line = sr.ReadLine()) != null) {
                var f = line.Split(new[] { '\t' });
                if (f[0] == currentClass) for (int i = 1; i < f.Length && i < head.Length; i++) cells[head[i]] = f[i].Trim();
            }
        }
        Func<string, string> cell = k => cells.ContainsKey(k) ? cells[k] : "";
        Func<string, string> mark = aug => g.Augs.Contains(aug, StringComparer.OrdinalIgnoreCase) ? " (in your weapon)"
            : export.Spare.Any(x => x.Name.Equals(aug, StringComparison.OrdinalIgnoreCase)) ? " (FREE: you own it)" : "";
        var weapon = Data.Find(g.Name);
        if (weapon == null || !weapon.AugTypes.Any(t => t == "4" || t == "8")) Line("\nCheck in game that these fit your weapon: its aug slots aren't on file.", false, Skin.Get);
        if (g.Base == "Secondary") {
            var dpsOff = cell("dps_off"); var healOff = cell("heal_off");
            if (dpsOff == "") return;
            Line("");
            Line("Best DPS aug for your off hand: " + dpsOff + mark(dpsOff));
            Line("    Your main hand fires procs about twice as often.", false, Skin.Dim);
            if (healOff != "") { Line("Or a healing aug here: " + healOff + mark(healOff)); Line("    Pair it with the DPS aug in your main hand.", false, Skin.Dim); }
            if (currentClass == "WAR") Line("Tanking: put " + cell("heal") + " in your main hand and " + dpsOff + " here.");
            return;
        }
        var hands = HandsOf(g);
        foreach (int h in hands == 0 ? new[] { 1, 2 } : new[] { hands }) {
            var two = h == 2 ? "_2h" : "";
            var dps = cell("dps" + two);
            var heal = cell("heal" + two);
            if (hands == 0) { if (dps == "" && heal == "") continue; Line("\n" + (h == 1 ? "If it is one-handed" : "If it is two-handed"), true, Skin.Gold); }
            else Line("");
            Action damage = () => {
                Line("Best DPS aug: " + (dps == "" ? "not known for your class yet" : dps + mark(dps)), false, dps == "" ? Skin.Dim : Skin.Ink);
            };
            Action healing = () => {
                if (currentClass == "CLR") { Line("Healing aug: no weapon aug proc helps a cleric who only heals.", false, Skin.Dim); return; }
                // melee classes that only want damage augs
                if (heal == "" && "MNK ROG BER BRD BST RNG".Contains(currentClass)) return;
                Line("Best healing aug: " + (heal == "" ? "not known for your class yet" : heal + mark(heal)), false, heal == "" ? Skin.Dim : Skin.Ink);
                if (heal != "") Line("    The one players call a life tap. It heals whoever your target is attacking.", false, Skin.Dim);
            };
            // caster staffs hold two weapon augs; never the same one twice
            Action second = () => {
                if (h != 2 || weapon == null || weapon.AugTypes.Count(t => t == "8") < 2 || !"WIZ MAG ENC NEC".Contains(currentClass)) return;
                const string other = "Harmonious Sharpened Gem of Unraveling Order";
                if (dps != other) { Line("Second weapon aug slot: " + other + mark(other)); Line("    Needs Challenger of Shattering of Ro. Not compared with a stat aug there.", false, Skin.Dim); }
            };
            // priests don't melee, so healing comes first and both need a damaging spell to fire
            if (cell("main") == "heal") {
                healing(); damage();
                Line(currentClass == "CLR" ? "    It only fires when you cast a damaging spell." : "    Both only fire when you cast a damaging spell, so they do nothing while you only heal.", false, Skin.Dim);
            } else { damage(); second(); healing(); }
        }
    }

    // Things an experienced player would spot at a glance. Slot, headline, short line, and the reason in full.
    List<string[]> Tips() {
        var list = new List<string[]>();
        var cls = currentClass;
        var primary = export.Gear.FirstOrDefault(g => g.Base == "Primary");
        var off = export.Gear.FirstOrDefault(g => g.Base == "Secondary");
        var weapons = export.Gear.Where(g => g.Base == "Primary" || g.Base == "Secondary").ToList();
        var augNames = export.Gear.SelectMany(g => g.Augs).ToList();
        Action<Worn, string, string, string> add = (g, head, brief, why) => list.Add(new[] { g == null ? "" : g.Label, head, brief, why });
        Func<string, bool> among = set => set.Split(' ').Contains(cls);
        Func<string, bool> shield = n => new[] { "Shield", "Buckler", "Aegis", "Bulwark" }.Any(n.Contains);
        int hands = HandsOf(primary);

        if (off != null && among("WIZ MAG ENC NEC") && shield(off.Name))
            add(off, "A shield on a caster? Really?", "A two-handed staff does more damage",
                "A two-handed staff has a proc about 2.5 times as big and holds the bigger two-handed proc aug. The one-hander and shield can show a little more raw stats, so this is about damage.");
        if (off != null && off.Name == "Empty" && hands == 1) {
            if (among("WIZ MAG ENC NEC CLR DRU SHM")) add(off, "Your off hand is empty", "Add an off-hand item, or use a staff", "A one-hander with nothing beside it gives up a whole item.");
            if (among("WAR MNK ROG RNG BRD BST")) add(off, "Your off hand is empty", "You can dual wield", "The second weapon's swings are missing.");
        }
        if (among("WIZ MAG ENC NEC CLR DRU SHM")) {
            var hit = weapons.FirstOrDefault(g => g.Augs.Any(a => a.StartsWith("Reactive ")));
            if (hit != null)
                add(hit, "That proc only works if you swing", "Use a Harmonious aug instead", "Reactive augs fire on weapon hits. Harmonious ones fire when you cast a damaging spell.");
            var assault = export.Gear.FirstOrDefault(g => g.Augs.Any(a => a.Contains("Assaulting")));
            if (assault != null) add(assault, "Combat-skill aug on a caster", "It fires only on combat skills", "In a real wizard's logs an Assaulting aug was 0.014% of damage.");
        }
        if (among("WAR MNK ROG BER")) {
            var hit = weapons.FirstOrDefault(g => g.Augs.Any(a => a.StartsWith("Harmonious ")));
            if (hit != null) add(hit, "That proc needs a spell", "Use a Reactive aug instead", "Harmonious augs fire on damaging spells, which your class doesn't cast.");
        }
        if (augNames.Count(a => a.Contains("Ventral Defense")) > 1)
            add(null, "Two Ventral Defense augs", "Only the best one counts", "The other slot is free for something else.");
        if (among("WAR PAL SHD RNG MNK BRD ROG BST BER")) {
            var attack = export.Gear.Sum(g => (Data.Find(g.Name) == null ? 0 : Data.Find(g.Name).S["atk"]) + g.Augs.Select(a => Data.FindAug(a)).Where(a => a != null).Sum(a => a.Get("atk")));
            if (attack > Advisor.AttackCap) add(null, ranks.Of("Hero's Fortitude") == null ? "Attack may be past the cap" : "Attack is past the cap", attack.ToString("N0") + " from gear and augs, cap " + Advisor.AttackCap.ToString("N0"), ranks.Of("Hero's Fortitude") == null ? "Each rank of Hero's Fortitude raises the cap by 10. Set your ranks under AAs at the top right. Attacker augs are separate and still count." : "Attack from items above the cap does nothing. Attacker augs are separate and still count.");
        }
        foreach (var g in export.Gear) {
            var item = Data.Find(g.Name);
            if (item != null && item.Classes[0] != "*" && !item.Classes.Contains(cls)) add(g, "This item isn't for you", g.Name, "Your class isn't on this item's list, so it gives you nothing.");
        }
        foreach (var g in export.Gear.Where(g => g.Name == "Empty" && g.Base != "Secondary"))
            add(g, cls == "RNG" && g.Base == "Range" ? "No bow equipped" : "Empty gear slot: " + g.Label, "Even a modest item gives stats", cls == "RNG" && g.Base == "Range" ? "Bow damage is a main part of ranger damage." : "Power Source and Charm are the ones most often forgotten.");
        if (among("WAR PAL SHD") && hands == 2 && !export.Gear.Select(g => g.Name).Concat(export.Spare.Select(x => x.Name)).Any(shield))
            add(primary, "No shield in your bags", "Carry one for hard hits", "In live raid logs a shield made monster hits up to about 7% smaller. Two-handers are fine for damage, but keep a shield for hard hits.");
        if (cls == "BER" && hands == 1) add(primary, "Berserkers want two hands", "Your skills need a two-handed weapon", "Berserker skills need a two-handed weapon.");
        var waist = export.Gear.FirstOrDefault(g => g.Base == "Waist");
        var belt = waist == null ? null : Data.Find(waist.Name);
        if (belt != null && among("WIZ MAG ENC NEC CLR DRU SHM") && belt.Effect.Contains("Boon of the Seeress"))
            add(waist, "That's a melee belt", "Its effect only helps weapon procs", "Its effect adds 500 damage to weapon procs. Belts with Treaded Boon of Potential add 5,000 to each damage spell and can add a heal when you heal.");
        if (belt != null && among("WAR MNK ROG BER") && belt.Effect.Contains("Treaded Boon of Potential"))
            add(waist, "That's a caster belt", "Its effect needs spells you don't have", "Belts with Boon of the Seeress add 500 damage to weapon procs.");
        return list;
    }

    static string MustType(Must m) { return m.Set == "A" || m.Set == "B" ? "Type 18" : "Type 19"; }

    void ShowMust(string name) {
        var m = musts.FirstOrDefault(q => q.Aug == name);
        if (m == null) return;
        var kind = SpecialAugs.MustHave(currentClass);
        Line(MustType(m) + " " + kind + " aug", true, Skin.Gold);
        Line(m.Aug, true);
        var a = Data.FindAug(m.Aug);
        if (a != null) Line("    " + string.Join(", ", Rules.Weights(currentClass).Keys.Where(k => a.Get(k) > 0).Select(k => Rules.Labels[k] + " " + a.Get(k).ToString("N0")).ToArray()), false, Skin.Dim);
        Line("\n" + (m.Where != null ? "FREE: you own it. " + In(m.Where) + "." : "You don't have this one."), true, m.Where != null ? Skin.Free : Skin.Get);
        Line("Players treat four " + kind + " augs as a must, so this comes before ordinary stat gains. It goes in a " + MustType(m).ToLowerInvariant() + " slot, and may mean taking another aug out.");
    }

    static string Swing(Item i) { return i.Damage == 0 || i.Delay == 0 ? "not on file" : i.Damage + " / " + i.Delay; }

    string AchievementShort(Evolving e) {
        if (achieved == null) return "Needs " + e.Needs + " of 7 expansion achievements";
        int need, have = achieved.Have.Length; int.TryParse(e.Needs, out need);
        return have >= need ? "You have the " + need + " achievements it needs" : "You have " + have + " of the " + need + " achievements it needs";
    }

    void ShowAchievements(Evolving e) {
        if (achieved == null) { Line("Type /outputfile achievements in game and I'll check yours.", false, Skin.Dim); return; }
        int need; int.TryParse(e.Needs, out need);
        var have = achieved.Have;
        Line("You have " + have.Length + (have.Length == 0 ? "." : ": " + string.Join(", ", have) + "."), false, have.Length >= need ? Skin.Best : Skin.Ink);
        if (have.Length >= need) Line("That's enough for this quest.", false, Skin.Best);
        else Line("You need " + (need - have.Length) + " more. Not done yet: " + string.Join(", ", achieved.Missing) + ".", false, Skin.Bad);
        if (achieved.Did(e.Quest)) Line("Your achievements show this quest as done. Type /outputfile inventory again if you have the new cloak.", false, Skin.Get);
    }

    static string TypeTakes(string type, Worn g) {
        switch (type) {
            case "3": return "spell or skill boost augs";
            case "4": return "weapon damage augs";
            case "5": return "heroic stat augs";
            case "7": return "group stat augs";
            case "8": return g.Base == "Primary" || g.Base == "Secondary" ? "raid stat augs or weapon augs" : "raid stat augs";
            case "14": return "potential shards";
            case "18": return "Acolyte augs";
            case "19": return "Acolyte or Devotee augs";
            case "20": return "weapon ornaments";
            case "21": return "armor ornaments";
            case "22": return "charm luck augs";
            default: return "other augs";
        }
    }

    void ShowNextStep(Worn g) {
        var e = Evolving.Of(g.Name);
        if (e == null) return;
        Line("\nStep " + e.Step + " of " + e.Steps, true, Skin.Gold);
        var next = e.Next;
        if (next == null) { Line("Finished. There is nothing left to level."); return; }
        Line("\nNext: " + next.Item.Name, true, Skin.Get);
        if (e.Quest == "") Line("Wear it and gain item experience. Guides say that means group content in Favors of Fortune zones or later.");
        else {
            Line("Quest: " + e.Quest + ". Needs " + e.Needs + " of the 7 expansion achievements.");
            ShowAchievements(e);
            Line("Start with " + e.Npc + " in " + e.Zone + " and say \"" + e.Say + "\".");
            for (int i = 0; i < e.Instructions.Count; i++) Line("    " + (i + 1) + ". " + e.Instructions[i]);
            Line("Fights: " + e.Fights + ".", false, Skin.Dim);
            details.Link("Open the full guide (EQ Traders)", e.Url);
            Line("Steps are from EQ Traders and not checked in game.", false, Skin.Dim);
        }
        Line("\nYours \u2192 next step", true);
        foreach (var c in Changed(e.Item, next.Item)) StatLine(c);
        if (next != e.Last) {
            Line("\nYours \u2192 finished (" + e.Last.Item.Name + ")", true);
            foreach (var c in Changed(e.Item, e.Last.Item)) StatLine(c);
        }
    }

    void Compare(SlotResult r, Pick p, string title, Color color) {
        Line("\n" + title, true, color);
        Line(p.Item.Name + "   (about " + Rules.Pct(p.Gain) + (currentClass == "WIZ" ? ")" : ", estimated)"), true);
        foreach (var c in Changed(r.Old, p.Item)) StatLine(c);
        var item = p.Item;
        if (item.Damage > 0 || r.Old.Damage > 0) Line("    Damage / delay: " + Swing(r.Old) + " \u2192 " + Swing(item));
        if (item.Proc != null && item.Proc != "") Line("    Proc: " + item.Proc + " (not scored)", false, Skin.Dim);
        var notes = new List<string>();
        var worn = export.Gear.Select(g => Data.Find(g.Name)).ToList();
        Rules.EffectScore(currentClass, worn, export.Gear.IndexOf(r.Now), p.Item, Advisor.Clicked(export), notes);
        foreach (var n in notes) Line("    " + n.Replace("->", "\u2192"), false, n.StartsWith("LOSE") ? Skin.Bad : (Color?)null);
        if (p.Item.Effect != "") Line("    New item's effects: " + p.Item.Effect, false, Skin.Dim);
    }

    [STAThread]
    static void Main(string[] args) {
        Native.SharpText();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try {
            Data.Load();
            try { ItemUpdate.Load(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EQGearAdvisor")); } catch { }
            Func<string, string> arg = name => { var i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; };
            int parent, place; int.TryParse(arg("--parent"), out parent); int.TryParse(arg("--place"), out place);
            Application.Run(new MainForm(arg("--folder"), arg("--character"), parent, place));
        } catch (Exception ex) {
            MessageBox.Show(ex.ToString(), "EQ Gear Advisor version " + AppUpdate.Number + " stopped");
        }
    }
}
