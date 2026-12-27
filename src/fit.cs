using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

// Whether an aug goes where it is being suggested, from aug-slots.tsv: name, types, worn_slots, classes, req_level, lore_group.
// A blank cell means not known. "No" is never suggested; "not known" is shown with a plain "check it fits in game".
static class Fit {
    class Info { public string[] Types, Worn, Classes; public int Level; public string Lore, Source; }
    static Dictionary<string, Info> table;

    static Info Get(string name) {
        // the full item list is the better source for types, slots, classes and level
        var full = Data.FindAug(name);
        var mine = Filed(name);
        if (full == null || full.Types == null) return mine;
        return new Info { Types = full.Types.Length == 0 ? null : full.Types, Worn = full.Slots, Classes = full.Classes, Level = full.Level, Lore = mine == null ? "" : mine.Lore, Source = "listed" };
    }

    static Info Filed(string name) {
        if (table == null) {
            table = new Dictionary<string, Info>(StringComparer.OrdinalIgnoreCase);
            using (var sr = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("aug-slots.tsv"), Encoding.UTF8)) {
                sr.ReadLine(); string line;
                while ((line = sr.ReadLine()) != null) {
                    var f = line.Split(new[] { '\t' });
                    if (f.Length < 2) continue;
                    Func<int, string> cell = i => i < f.Length ? f[i].Trim() : "";
                    Func<int, string[]> list = i => cell(i) == "" ? null : cell(i).Split(',').Select(s => s.Trim()).ToArray();
                    int level; int.TryParse(cell(4), out level);
                    table[cell(0)] = new Info { Types = list(1), Worn = list(2), Classes = list(3), Level = level, Lore = cell(5), Source = cell(6) };
                }
            }
        }
        Info info; return table.TryGetValue(name, out info) ? info : null;
    }

    // 0 when not on file
    public static int Level(string name) { var i = Get(name); return i == null ? 0 : i.Level; }

    public static string Lore(string name, string fallback) { var i = Get(name); return i != null && i.Lore != "" ? i.Lore : fallback; }

    // false: it can't go there. true: the slot type, worn slot and class are all on file and fit. null: something isn't known.
    // type is the number of the aug slot on that item ("" when not known), level is the character's (0 when not known).
    // Required level is on file for very few augs, so it only ever rules one out.
    public static bool? Check(string name, string type, string worn, string cls, int level) {
        var i = Get(name);
        var a = Data.FindAug(name);
        var slots = i != null && i.Worn != null ? i.Worn : a == null ? null : a.Slots;
        var classes = i != null && i.Classes != null ? i.Classes : a == null ? null : a.Classes;
        if (slots != null && worn != "" && !slots.Contains(worn)) return false;
        if (classes != null && !classes.Contains("*") && !classes.Contains(cls)) return false;
        if (i != null && level > 0 && i.Level > level) return false;
        bool listed = i != null && i.Types != null && type != "";
        // "seen" only records the one slot it was found in, so another type may fit too
        if (listed && !i.Types.Contains(type)) return i.Source == "seen" ? (bool?)null : false;
        return listed && i.Source != "inferred" && slots != null && classes != null ? true : (bool?)null;
    }

    // whether the file says which aug slot types take it
    public static bool Listed(string name) { var i = Get(name); return i != null && i.Types != null && i.Source != "seen"; }
}
