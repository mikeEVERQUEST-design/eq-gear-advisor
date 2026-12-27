using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

// Items that level up as you wear them: every step's real stats, and what it takes to reach the next one.
class Evolving {
    public string Family, NextText; public int Step, Steps; public Item Item;
    // the quest that makes the next step; all blank when you only need to wear it
    public string Quest = "", Needs = "", Npc = "", Zone = "", Say = "", Fights = "", Url = "";
    public List<string> Instructions = new List<string>();

    static readonly Dictionary<string, Evolving> all = new Dictionary<string, Evolving>(StringComparer.OrdinalIgnoreCase);

    // the step you're wearing, or null when it isn't an evolving item
    public static Evolving Of(string name) { Evolving e; return all.TryGetValue(name, out e) ? e : null; }
    // null on the last step
    public Evolving Next { get { return all.Values.FirstOrDefault(e => e.Family == Family && e.Step == Step + 1); } }
    public Evolving Last { get { return all.Values.First(e => e.Family == Family && e.Step == Steps); } }

    static IEnumerable<Func<string, string>> Rows(string resource) {
        using (var sr = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(resource), Encoding.UTF8)) {
            var head = sr.ReadLine().Split('\t').ToList(); string line;
            while ((line = sr.ReadLine()) != null) {
                var f = line.Split('\t');
                yield return column => { int i = head.IndexOf(column); return i >= 0 && i < f.Length ? f[i].Trim() : ""; };
            }
        }
    }

    public static void Load() {
        foreach (var c in Rows("evolving-items.tsv")) {
            var it = new Item { Name = c("name"), Classes = c("classes").Split(','), Slots = c("worn_slot").Split(','), Tier = "", Focus = c("focus"), Effect = c("effect"), AugTypes = c("aug_types_in_order").Split(',') };
            foreach (var k in Data.Keys.Concat(new[] { "luck" })) { int v; int.TryParse(c(k), out v); it.S[k] = v; }
            Data.Items[it.Name] = it;
            all[it.Name] = new Evolving { Family = c("family"), Step = int.Parse(c("step")), Steps = int.Parse(c("steps")), NextText = c("next_step"), Item = it };
        }
        foreach (var c in Rows("evolving-steps.tsv")) {
            var e = Of(c("from_item"));
            if (e == null) continue;
            e.Quest = c("quest"); e.Needs = c("achievements_needed"); e.Npc = c("start_npc"); e.Zone = c("start_zone"); e.Say = c("say"); e.Fights = c("fights"); e.Url = c("source_url");
            e.Instructions.Add(c("step"));
        }
    }
}
