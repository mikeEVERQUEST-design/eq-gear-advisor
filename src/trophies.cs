using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

// House and guild hall trophies. No game file says which are switched on, so the player ticks them.
static class Trophies {
    public class Def {
        public string Name; public bool Guild; public Dictionary<string, int> S = new Dictionary<string, int>();
        public int Heroics { get { return Goals.Keys.Sum(k => S[k]); } }
        public override string ToString() {
            var parts = new List<string>();
            var heroic = Goals.Keys.Where(k => S[k] != 0).ToList();
            if (heroic.Count == 7 && heroic.Select(k => S[k]).Distinct().Count() == 1) parts.Add("all heroics +" + S[heroic[0]]);
            else parts.AddRange(heroic.Select(k => Rules.Labels[k].Replace("Heroic ", "H. ") + " +" + S[k]));
            parts.AddRange(new[] { "hp", "ac", "atk", "spell_damage", "heal_amount" }.Where(k => S[k] != 0).Select(k => Rules.Labels[k] + " +" + S[k].ToString("N0")));
            return Name + "   (" + string.Join(", ", parts.ToArray()) + ")";
        }
    }

    static List<Def> all;
    public static List<Def> All {
        get {
            if (all != null) return all;
            all = new List<Def>();
            var keys = Data.Keys.Concat(new[] { "hcha" }).ToArray();
            using (var sr = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("trophies.tsv"), Encoding.UTF8)) {
                string line;
                while ((line = sr.ReadLine()) != null) {
                    var f = line.Split('\t'); if (f.Length != keys.Length + 2) continue;
                    var d = new Def { Name = f[1], Guild = f[0] == "G" };
                    for (int i = 0; i < keys.Length; i++) d.S[keys[i]] = int.Parse(f[i + 2]);
                    all.Add(d);
                }
            }
            // the ones worth most first
            all = all.OrderByDescending(d => d.Heroics).ThenByDescending(d => d.S["hp"]).ThenBy(d => d.Name).ToList();
            return all;
        }
    }

    // what the ticked trophies of the character on screen add, counted into every total
    public static Dictionary<string, double> Sum = new Dictionary<string, double>();
    public static double Of(string key) { double v; return Sum.TryGetValue(key, out v) ? v : 0; }

    static string FileIn(string settings, string key) { return Path.Combine(settings, "trophies_" + key + ".txt"); }
    public static List<Def> Picked(string settings, string key) {
        try { var names = new HashSet<string>(File.ReadAllLines(FileIn(settings, key))); return All.Where(d => names.Contains(d.Name)).ToList(); }
        catch { return new List<Def>(); }
    }
    public static void Save(string settings, string key, IEnumerable<Def> picked) {
        try { Directory.CreateDirectory(settings); File.WriteAllLines(FileIn(settings, key), picked.Select(d => d.Name).ToArray()); } catch { }
    }
    public static void Load(string settings, string key) {
        var picked = key == null ? new List<Def>() : Picked(settings, key);
        Sum = Data.Keys.Concat(new[] { "hcha" }).ToDictionary(k => k, k => (double)picked.Sum(d => d.S[k]));
    }
}

class TrophyForm : Form {
    public readonly HashSet<Trophies.Def> Picked;
    public TrophyForm(string name, IEnumerable<Trophies.Def> picked) {
        Picked = new HashSet<Trophies.Def>(picked);
        Text = "Trophies for " + name; BackColor = Color.FromArgb(24, 23, 28); ForeColor = Skin.Ink; Font = Skin.Body(13);
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterParent;
        var height = Math.Min(Skin.P(640), Screen.PrimaryScreen.WorkingArea.Height - 80);
        ClientSize = new Size(Skin.P(640), height);
        bool guild = false;
        var personalTab = new Button { FlatStyle = FlatStyle.Flat, Bounds = new Rectangle(Skin.P(14), Skin.P(52), Skin.P(190), Skin.P(30)) };
        var guildTab = new Button { FlatStyle = FlatStyle.Flat, Bounds = new Rectangle(Skin.P(210), Skin.P(52), Skin.P(190), Skin.P(30)) };
        Controls.Add(new Label { Text = "Tick the trophies you have switched on, in your house and in your guild hall. The game saves no file that lists them.", ForeColor = Skin.Gold, Bounds = new Rectangle(Skin.P(14), Skin.P(10), Skin.P(612), Skin.P(40)) });
        Controls.Add(new Label { Text = "Find", Bounds = new Rectangle(Skin.P(14), Skin.P(96), Skin.P(40), Skin.P(22)) });
        var find = new TextBox { Bounds = new Rectangle(Skin.P(60), Skin.P(92), Skin.P(300), Skin.P(26)), BackColor = Color.FromArgb(10, 9, 10), ForeColor = Skin.Ink, BorderStyle = BorderStyle.FixedSingle };
        var list = new CheckedListBox { Bounds = new Rectangle(Skin.P(14), Skin.P(126), Skin.P(612), height - Skin.P(222)), CheckOnClick = true, IntegralHeight = false, BackColor = Color.FromArgb(10, 9, 10), ForeColor = Skin.Ink, BorderStyle = BorderStyle.FixedSingle, HorizontalScrollbar = true };
        var count = new Label { Bounds = new Rectangle(Skin.P(14), height - Skin.P(90), Skin.P(612), Skin.P(40)), ForeColor = Skin.Dim };
        Action tell = () => {
            int mine = Picked.Count(d => !d.Guild), theirs = Picked.Count(d => d.Guild);
            personalTab.Text = "Personal (" + mine + " ticked)"; guildTab.Text = "Guild (" + theirs + " ticked)";
            personalTab.ForeColor = guild ? Skin.Dim : Skin.Gold; guildTab.ForeColor = guild ? Skin.Gold : Skin.Dim;
            count.Text = guild ? "The guild hall runs up to 4 trophies." : "You get 4 house trophies, and up to 8 with achievements.";
        };
        bool filling = false;
        Action fill = () => {
            filling = true; list.BeginUpdate(); list.Items.Clear();
            // ticked ones stay at the top
            foreach (var d in Trophies.All.Where(d => d.Guild == guild && d.Name.IndexOf(find.Text.Trim(), StringComparison.OrdinalIgnoreCase) >= 0).OrderByDescending(d => Picked.Contains(d)))
                list.Items.Add(d, Picked.Contains(d));
            list.EndUpdate(); filling = false; tell();
        };
        list.ItemCheck += (s, e) => { if (filling) return; var d = (Trophies.Def)list.Items[e.Index]; if (e.NewValue == CheckState.Checked) Picked.Add(d); else Picked.Remove(d); tell(); };
        find.TextChanged += (s, e) => fill();
        personalTab.Click += (s, e) => { guild = false; fill(); };
        guildTab.Click += (s, e) => { guild = true; fill(); };
        Controls.Add(personalTab); Controls.Add(guildTab);
        var ok = new Button { Text = "Save", DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, Bounds = new Rectangle(Skin.P(408), height - Skin.P(44), Skin.P(104), Skin.P(30)) };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat, Bounds = new Rectangle(Skin.P(522), height - Skin.P(44), Skin.P(104), Skin.P(30)) };
        Controls.Add(find); Controls.Add(list); Controls.Add(count); Controls.Add(ok); Controls.Add(cancel); CancelButton = cancel;
        fill();
        Shown += (s, e) => Native.DarkTitleBar(Handle);
    }
}
