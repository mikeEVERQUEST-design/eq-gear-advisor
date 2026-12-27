using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

// Alycin mode: the player says how high each heroic stat should go, and augs are picked to get there.
// Everything is filled to the shared target first; a stat set higher gets the extra after that.
class Goals {
    public static readonly string[] Keys = "hstr hsta hagi hdex hwis hint hcha".Split(' ');
    public static readonly string[] Names = "Heroic Str,Heroic Sta,Heroic Agi,Heroic Dex,Heroic Wis,Heroic Int,Heroic Cha".Split(',');
    public Dictionary<string, int> Target = Keys.ToDictionary(k => k, k => 0);
    // what to add to the app's own count to match the game's Stats window, where the player has typed it in
    public Dictionary<string, int> Extra = Keys.ToDictionary(k => k, k => 0);
    public bool Any { get { return Target.Values.Any(v => v > 0); } }

    // the number most stats are set to: everything is filled to it first, and only then anything set higher
    public int Base { get { var g = Target.Values.Where(v => v > 0).GroupBy(v => v).OrderByDescending(x => x.Count()).ThenBy(x => x.Key).FirstOrDefault(); return g == null ? 0 : g.Key; } }

    // one aug that could go in one slot, and what it would change
    public class Swap {
        public Dictionary<string, double> Change; public string Slot, Name, Lore = "";
        public int Copies; public bool Empty, Single; public object Tag;
    }

    double Worth(double[] x, double[] floor, int[] low) {
        double v = 0;
        for (int i = 0; i < Keys.Length; i++) {
            int t = Target[Keys[i]]; if (t == 0) continue;
            v += 100 * Math.Min(low[i], x[i]) + Math.Min(t, x[i]) - Math.Min(low[i], x[i]);
        }
        return v;
    }

    // Picks at most one aug per slot. A stat that has reached the shared number never drops below it again.
    // Changes one slot at a time while that helps, then tries pairs, where one swap makes up for another's loss.
    public List<Swap> Solve(Dictionary<string, double> totals, List<Swap> all) {
        int n = Keys.Length, shared = Base;
        var low = Keys.Select(k => Math.Min(Target[k], shared)).ToArray();
        var start = Keys.Select(k => totals[k]).ToArray();
        var floor = Keys.Select((k, i) => Math.Min(start[i], low[i])).ToArray();
        var delta = all.ToDictionary(s => s, s => Keys.Select(k => { double d; s.Change.TryGetValue(k, out d); return d; }).ToArray());
        var chosen = new List<Swap>(); var x = (double[])start.Clone(); double now = Worth(x, floor, low);
        // a swap has to be worth the trouble: a point for an empty slot, five where a distiller is needed
        Func<Swap, double> cost = s => s.Empty ? 50 : 450;
        Func<Swap[], double[], List<Swap>> apply = (add, result) => {
            var next = chosen.Where(c => add.All(a => a.Slot != c.Slot)).ToList();
            foreach (var c in chosen) if (!next.Contains(c)) for (int i = 0; i < n; i++) result[i] -= delta[c][i];
            foreach (var a in add) { next.Add(a); for (int i = 0; i < n; i++) result[i] += delta[a][i]; }
            return next;
        };
        Func<List<Swap>, bool> allowed = set => set.GroupBy(s => s.Name, StringComparer.OrdinalIgnoreCase).All(g => g.Count() <= g.First().Copies && (g.Count() == 1 || !g.First().Single))
            && set.Where(s => s.Lore != "").GroupBy(s => s.Lore).All(g => g.Count() == 1);
        var likely = all.Select(s => new { s, v = Worth(start.Select((v, i) => v + delta[s][i]).ToArray(), floor, low) - now }).Where(p => p.v > 0)
            .OrderByDescending(p => p.v).Take(250).Select(p => p.s).ToList();
        for (int round = 0; round < 200; round++) {
            List<Swap> best = null; double[] bestX = null; double bestGain = 0;
            Action<Swap[]> attempt = add => {
                var result = (double[])x.Clone(); var set = apply(add, result);
                for (int i = 0; i < n; i++) if (result[i] < floor[i]) return;
                double gain = Worth(result, floor, low) - now - set.Sum(cost) + chosen.Sum(cost);
                if (gain > bestGain && allowed(set)) { best = set; bestX = result; bestGain = gain; }
            };
            foreach (var s in all) if (!chosen.Contains(s)) attempt(new[] { s });
            if (best == null)
                for (int i = 0; i < likely.Count; i++)
                    for (int j = i + 1; j < likely.Count; j++)
                        if (likely[i].Slot != likely[j].Slot) attempt(new[] { likely[i], likely[j] });
            if (best == null) break;
            chosen = best; x = bestX; now = Worth(x, floor, low);
        }
        return chosen.OrderByDescending(s => Worth(start.Select((v, i) => v + delta[s][i]).ToArray(), floor, low)).ToList();
    }

    static string FileIn(string settings, string key) { return Path.Combine(settings, "targets_" + key + ".txt"); }
    public static Goals Load(string settings, string key) {
        var g = new Goals();
        try {
            foreach (var line in File.ReadAllLines(FileIn(settings, key))) {
                var f = line.Split('='); int v;
                if (f.Length != 2 || !int.TryParse(f[1], out v)) continue;
                if (g.Target.ContainsKey(f[0])) g.Target[f[0]] = Math.Max(0, Math.Min(99999, v));
                else if (f[0].StartsWith("extra_") && g.Extra.ContainsKey(f[0].Substring(6))) g.Extra[f[0].Substring(6)] = v;
            }
        } catch { }
        return g;
    }
    public void Save(string settings, string key) {
        try { Directory.CreateDirectory(settings); File.WriteAllLines(FileIn(settings, key), Keys.Select(k => k + "=" + Target[k]).Concat(Keys.Where(k => Extra[k] != 0).Select(k => "extra_" + k + "=" + Extra[k])).ToArray()); } catch { }
    }
}

// Alycin mode's own screen, where the gear picture sits in normal mode: one row per heroic stat.
class GoalPanel : Painted {
    public event Action Changed;
    Goals goals = new Goals();
    readonly NumericUpDown all = Number();
    readonly NumericUpDown[] now = Goals.Keys.Select(k => Number()).ToArray(), target = Goals.Keys.Select(k => Number()).ToArray();
    readonly Btn apply = new Btn { Text = "Apply to all" }, reread = new Btn { Text = "Use the app's count" };
    double[] counted = new double[7], free = new double[7], every = new double[7];
    bool filling;
    // typing "4000" passes through 4, 40 and 400, so the lists are worked out once the typing pauses
    readonly Timer pause = new Timer { Interval = 700 };

    static NumericUpDown Number() { return new NumericUpDown { Maximum = 99999, Increment = 50, BackColor = Color.FromArgb(10, 9, 10), ForeColor = Skin.Ink, BorderStyle = BorderStyle.FixedSingle, Font = Skin.Body(14) }; }

    public GoalPanel() {
        all.Value = 4000; Controls.Add(all); Controls.Add(apply); Controls.Add(reread);
        pause.Tick += (s, e) => { pause.Stop(); if (Changed != null) Changed(); };
        for (int i = 0; i < 7; i++) {
            int n = i; var k = Goals.Keys[i];
            Controls.Add(now[i]); Controls.Add(target[i]);
            // the number boxes only report a typed value on leaving them, so read the keys as they go
            int typed;
            target[i].KeyUp += (s, e) => { if (int.TryParse(target[n].Controls[1].Text.Replace(",", ""), out typed) && typed >= 0 && typed <= 99999 && typed != goals.Target[k]) { goals.Target[k] = typed; Later(); } };
            now[i].KeyUp += (s, e) => { if (int.TryParse(now[n].Controls[1].Text.Replace(",", ""), out typed) && typed >= 0 && typed <= 99999 && typed - (int)counted[n] != goals.Extra[k]) { goals.Extra[k] = typed - (int)counted[n]; Later(); } };
            // arriving in a box selects its number, so typing replaces it
            foreach (var b in new[] { now[n], target[n] }) { var box = b; box.Enter += (s, e) => BeginInvoke((Action)(() => box.Select(0, box.Text.Length))); }
            now[i].ValueChanged += (s, e) => { if (!filling) { goals.Extra[k] = (int)(now[n].Value - (decimal)counted[n]); Later(); } };
            target[i].ValueChanged += (s, e) => { if (!filling) { goals.Target[k] = (int)target[n].Value; Later(); } };
        }
        apply.Click += (s, e) => { filling = true; for (int i = 0; i < 7; i++) { target[i].Value = all.Value; goals.Target[Goals.Keys[i]] = (int)all.Value; } filling = false; Later(); };
        reread.Click += (s, e) => { foreach (var k in Goals.Keys) goals.Extra[k] = 0; Later(); };
    }
    void Later() { pause.Stop(); pause.Start(); Invalidate(); }

    // counted: the app's total from worn gear and augs; the others are totals after the swaps, without any correction
    public void Show(Goals set, Dictionary<string, double> fromGear, Dictionary<string, double> afterFree, Dictionary<string, double> afterAll) {
        goals = set; filling = true;
        for (int i = 0; i < 7; i++) {
            var k = Goals.Keys[i];
            counted[i] = Read(fromGear, k); free[i] = Read(afterFree, k) + set.Extra[k]; every[i] = Read(afterAll, k) + set.Extra[k];
            decimal have = (decimal)Math.Max(0, Math.Min(99999, counted[i] + set.Extra[k]));
            if (now[i].Value != have) now[i].Value = have;
            if (target[i].Value != set.Target[k]) target[i].Value = set.Target[k];
        }
        if (set.Base > 0 && !all.Focused) all.Value = set.Base;
        filling = false; Invalidate();
    }
    static double Read(Dictionary<string, double> d, string k) { double v = 0; if (d != null) d.TryGetValue(k, out v); return v; }
    // anything still waiting on the pause, so another character never gets these numbers
    public void Settle() { if (pause.Enabled) { pause.Stop(); if (Changed != null) Changed(); } }
    public Goals Current { get { return goals; } }
    public bool Waiting { get { return pause.Enabled; } }

    // column edges, in design pixels from the left
    int X(double share) { return Skin.P(18) + (int)((Width - Skin.P(36)) * share); }
    const double Name = 0, Now = .19, Goal = .36, Free = .53, Every = .69, Short = .85;
    int RowY(int i) { return Skin.P(176) + i * Skin.P(Math.Max(40, Math.Min(52, (int)((Height / Skin.S - 290) / 7)))); }

    protected override void OnLayout(LayoutEventArgs e) {
        base.OnLayout(e);
        if (now == null || Width < 100) return;
        all.SetBounds(Skin.P(122), Skin.P(96), Skin.P(96), Skin.P(30));
        apply.SetBounds(Skin.P(228), Skin.P(92), Skin.P(130), Skin.P(34));
        reread.SetBounds(Width - Skin.P(208), Skin.P(92), Skin.P(190), Skin.P(34));
        for (int i = 0; i < 7; i++) {
            now[i].SetBounds(X(Now), RowY(i), X(Goal) - X(Now) - Skin.P(16), Skin.P(30));
            target[i].SetBounds(X(Goal), RowY(i), X(Free) - X(Goal) - Skin.P(16), Skin.P(30));
        }
    }

    protected override void Draw(Graphics g) {
        Skin.Glass(g, ClientRectangle);
        Skin.Title(g, "Your heroic stats", 24, new Rectangle(Skin.P(18), Skin.P(14), Width - Skin.P(36), Skin.P(32)), 0);
        Skin.Text(g, "Everything is filled to the number most targets share. Set one or two higher and they get what is left.", Skin.Body(13), Skin.Dim, new Rectangle(Skin.P(18), Skin.P(48), Width - Skin.P(36), Skin.P(40)), Skin.Wrap);
        Skin.Text(g, "Set all to", Skin.Body(14), Skin.Ink, new Rectangle(Skin.P(18), Skin.P(96), Skin.P(100), Skin.P(30)), Skin.Left);
        var heads = new[] { "Stat", "Now", "Target", "After owned", "After all", "Short by" }; var at = new[] { Name, Now, Goal, Free, Every, Short };
        for (int i = 0; i < 6; i++) Skin.Text(g, heads[i], Skin.Body(12.5, true), Skin.Gold, new Rectangle(X(at[i]), Skin.P(142), Skin.P(120), Skin.P(22)), Skin.Left);
        Skin.Rule(g, Skin.P(12), Skin.P(166), Width - Skin.P(24));
        for (int i = 0; i < 7; i++) {
            int y = RowY(i), t = goals.Target[Goals.Keys[i]];
            Func<double, Color> tone = v => t == 0 ? Skin.Dim : v >= t ? Skin.Best : Skin.Ink;
            Action<double, string, Color, bool> cell = (share, text, color, bold) => Skin.Text(g, text, Skin.Body(15, bold), color, new Rectangle(X(share), y, Skin.P(110), Skin.P(30)), Skin.Left);
            cell(Name, Goals.Names[i], Skin.Ink, true);
            cell(Free, free[i].ToString("N0"), tone(free[i]), false);
            cell(Every, every[i].ToString("N0"), tone(every[i]), true);
            cell(Short, t == 0 ? "-" : every[i] >= t ? "done" : (t - every[i]).ToString("N0"), t == 0 ? Skin.Dim : every[i] >= t ? Skin.Best : Skin.Bad, true);
        }
        int below = RowY(7) + Skin.P(8);
        Skin.Text(g, "\"Now\" is counted from your worn gear, augs and trophies. If the game's Stats window shows another number (the yellow one), type it in. " + (pause.Enabled ? "Working it out..." : "The augs to swap are listed on the right."),
            Skin.Body(13), Skin.Dim, new Rectangle(Skin.P(18), below, Width - Skin.P(36), Skin.P(60)), Skin.Wrap);
    }
}
