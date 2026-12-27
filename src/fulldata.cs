using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;

// Every item and aug from the public item list: stats, weapon damage, aug slots and required levels.
static class FullData {
    // names shared by more than one item, told apart by the id in the export
    public static readonly Dictionary<string, Dictionary<int, Item>> Variants = new Dictionary<string, Dictionary<int, Item>>(StringComparer.OrdinalIgnoreCase);

    // the built-in numbers, kept so an update is always worked out against them and not against an earlier update
    static readonly Dictionary<string, string> builtIn = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string, int> augIds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    static readonly string[] Compared = "req_level damage delay backstab".Split(' ');

    static string Sorted(IEnumerable<string> list) { return string.Join(",", list.Where(s => s != "").OrderBy(s => s).ToArray()); }
    static string Signature(IEnumerable<string> slots, IEnumerable<string> classes, IEnumerable<string> augTypes, IEnumerable<int> numbers) {
        return Sorted(slots) + "|" + Sorted(classes) + "|" + Sorted(augTypes) + "|" + string.Join(",", numbers.Select(n => n.ToString()).ToArray());
    }

    // whether the app already has this item or aug, and whether its numbers differ from the built-in ones
    public static void Differs(Dictionary<string, string> row, out bool known, out bool changed) {
        var name = Clean(row["name"]); int id = Number(row["id"]); bool aug = row["kind"] == "aug";
        known = false; changed = false;
        if (Evolving.Of(name) != null) { known = true; return; }
        string key;
        if (aug) {
            int had;
            if (!augIds.TryGetValue(name, out had)) { known = Data.Augs.ContainsKey(name); return; }
            known = true; if (had != id) return;
            key = "aug " + name;
        } else {
            Dictionary<int, Item> same;
            if (!Variants.TryGetValue(name, out same)) { known = Data.Items.ContainsKey(name); changed = known && row["damage"] != "0"; return; }
            known = true; if (!same.ContainsKey(id)) return;
            key = "gear " + id;
        }
        string old;
        if (!builtIn.TryGetValue(key, out old)) return;
        changed = old != Signature(row["worn_slots"].Split(','), row["classes"].Split(','), row["aug_types"].Split(','), Data.Keys.Concat(Compared).Select(k => Number(row[k])));
    }

    // lays the last update over the built-in data; safe to run again after a newer one
    public static void Apply(string path) {
        if (!File.Exists(path)) return;
        var lines = File.ReadAllLines(path, Encoding.UTF8);
        if (lines.Length == 0) return;
        var head = lines[0].Split('\t').ToList();
        foreach (var line in lines.Skip(1)) {
            var f = line.Split('\t');
            if (f.Length != head.Count) continue;
            Func<string, string> c = column => { int i = head.IndexOf(column); return i < 0 ? "" : f[i].Trim(); };
            var name = Clean(c("name"));
            var effect = c("worn_effect");
            if (c("kind") == "aug") {
                Aug a;
                if (!Data.Augs.TryGetValue(name, out a)) Data.Augs[name] = a = new Aug { Focus = c("focus"), Effect = string.Join(" ", new[] { c("proc"), effect }.Where(s => s != "").ToArray()), Lore = "", Icon = Number(c("icon")) };
                a.Classes = List(c("classes")); a.Slots = List(c("worn_slots")); a.Types = List(c("aug_types"));
                a.Damage = Number(c("damage")); a.Backstab = Number(c("backstab")); a.Level = Number(c("req_level"));
                foreach (var k in Data.Keys) a.S[k] = Number(c(k));
                a.S["hcha"] = Number(c("hcha"));
            } else {
                Dictionary<int, Item> same; Item it = null;
                if (Variants.TryGetValue(name, out same)) same.TryGetValue(Number(c("id")), out it);
                else Data.Items.TryGetValue(name, out it);
                if (it == null) {
                    it = new Item { Name = name, Tier = "", Focus = c("focus"), Effect = effect, Proc = c("proc"), Icon = Number(c("icon")) };
                    it.S["luck"] = (Number(c("luck_min")) + Number(c("luck_max"))) / 2;
                    if (!Variants.TryGetValue(name, out same)) Variants[name] = same = new Dictionary<int, Item>();
                    same[Number(c("id"))] = it;
                    if (!Data.Items.ContainsKey(name)) Data.Items[name] = it;
                }
                it.Classes = List(c("classes")); it.Slots = List(c("worn_slots")); it.AugTypes = c("aug_types").Split(',');
                if (c("weapon") != "") it.Weapon = c("weapon");
                it.Damage = Number(c("damage")); it.Delay = Number(c("delay")); it.Backstab = Number(c("backstab")); it.Level = Number(c("req_level"));
                foreach (var k in Data.Keys) it.S[k] = Number(c(k));
                it.S["hcha"] = Number(c("hcha"));
            }
        }
    }

    static IEnumerable<Func<string, string>> Rows(string resource) {
        using (var res = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
        using (var sr = new StreamReader(new GZipStream(res, CompressionMode.Decompress), Encoding.UTF8)) {
            var head = sr.ReadLine().Split('\t'); var at = new Dictionary<string, int>();
            for (int i = 0; i < head.Length; i++) at[head[i]] = i;
            string line;
            while ((line = sr.ReadLine()) != null) {
                var f = line.Split('\t');
                yield return column => { int i; return at.TryGetValue(column, out i) && i < f.Length ? f[i].Trim() : ""; };
            }
        }
    }

    static int Number(string s) { int v; int.TryParse(s, out v); return v; }
    static string[] List(string s) { return s == "" ? new string[0] : s.Split(',').Select(x => x.Trim()).ToArray(); }
    static string Clean(string s) { return s.Replace('\u2019', '\'').Replace('`', '\'').Trim(); }

    public static void Load() {
        var done = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in Rows("all-gear.tsv.gz")) {
            var name = Clean(c("name"));
            if (Evolving.Of(name) != null) continue;
            Item old; Data.Items.TryGetValue(name, out old);
            var it = new Item { Name = name, Classes = List(c("classes")), Slots = List(c("worn_slots")), Tier = old == null ? "" : old.Tier, New = old != null && old.New,
                Focus = old == null ? c("focus") : old.Focus, Effect = old == null ? c("worn_effect") : old.Effect, Icon = Number(c("icon")), AugTypes = c("aug_types_in_order").Split(','),
                Weapon = c("weapon"), Damage = Number(c("damage")), Delay = Number(c("delay")), Backstab = Number(c("backstab")), Level = Number(c("req_level")), Proc = c("proc") };
            foreach (var k in Data.Keys) it.S[k] = Number(c(k));
            int lo = Number(c("luck_min")), hi = Number(c("luck_max")), luck = (lo + hi) / 2;
            if (old != null && old.S.ContainsKey("luck") && old.S["luck"] > 0) luck = old.S["luck"];
            it.S["luck"] = luck;
            Dictionary<int, Item> same;
            if (!Variants.TryGetValue(name, out same)) Variants[name] = same = new Dictionary<int, Item>();
            same[Number(c("id"))] = it;
            it.S["hcha"] = Number(c("hcha"));
            builtIn["gear " + Number(c("id"))] = Signature(it.Slots, it.Classes, it.AugTypes, Data.Keys.Concat(Compared).Select(k => Number(c(k))));
            if (done.Add(name)) Data.Items[name] = it;
        }
        // weapons newer than the list: take the weapon type from the same kind in the tier below, damage stays unknown
        foreach (var it in Data.Items.Values.Where(i => i.Weapon == null && i.Name.EndsWith(" of Gilded Thorns")).ToList()) {
            Item below;
            if (Data.Items.TryGetValue(it.Name.Replace("Gilded Thorns", "Resonant Fracture"), out below)) { it.Weapon = below.Weapon; it.Level = below.Level; }
        }
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in Rows("all-augs.tsv.gz")) {
            var name = Clean(c("name"));
            if (!seen.Add(name)) continue;
            Aug old; Data.Augs.TryGetValue(name, out old);
            var lore = c("lore_equipped_group") != "" ? c("lore_equipped_group") : c("lore") == "self" ? name : c("lore");
            var a = new Aug { Classes = List(c("classes")), Slots = List(c("worn_slots")), Types = List(c("types")), Lore = old != null && old.Lore != "" ? old.Lore : lore,
                Focus = c("focus"), Effect = string.Join(" ", new[] { c("proc"), c("worn_effect") }.Where(s => s != "").ToArray()), Icon = Number(c("icon")),
                Damage = Number(c("damage")), Backstab = Number(c("backstab")), Level = Number(c("req_level")) };
            foreach (var k in Data.Keys) a.S[k] = Number(c(k));
            a.S["hcha"] = Number(c("hcha"));
            Data.Augs[name] = a;
            augIds[name] = Number(c("id"));
            builtIn["aug " + name] = Signature(a.Slots, a.Classes, a.Types, Data.Keys.Concat(Compared).Select(k => Number(c(k))));
        }
    }
}
