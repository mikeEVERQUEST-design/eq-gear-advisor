using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

// What /outputfile achievements says about the evolving cloak: the expansion achievements its quests ask for.
class Achievements {
    // the seven top achievements of Favors of Fortune
    static readonly string[] Seven = { "Explorer of Favors of Fortune", "Champion of Favors of Fortune", "Paragon of Favors of Fortune", "Challenger of Favors of Fortune",
        "Conqueror of Favors of Fortune", "Vanquisher of Favors of Fortune", "Fortune Finder" };

    readonly HashSet<string> done = new HashSet<string>(StringComparer.OrdinalIgnoreCase), listed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    readonly List<string> parts = new List<string>();   // completed sub-steps, which include the cloak quests

    // null when there's no file, or it doesn't list these achievements
    public static Achievements Read(string path) {
        if (!File.Exists(path)) return null;
        var a = new Achievements();
        using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        using (var sr = new StreamReader(fs, Encoding.GetEncoding(28591))) {
            string line;
            while ((line = sr.ReadLine()) != null) {
                var f = line.Split('\t');
                if (f.Length == 2) { a.listed.Add(f[1]); if (f[0] == "C") a.done.Add(f[1]); }
                else if (f.Length >= 3 && f[0] == "C" && f[1] == "") a.parts.Add(f[2]);
            }
        }
        return Seven.Any(a.listed.Contains) ? a : null;
    }

    static string Short(string name) { return name.Replace(" of Favors of Fortune", ""); }
    public string[] Have { get { return Seven.Where(done.Contains).Select(Short).ToArray(); } }
    public string[] Missing { get { return Seven.Where(n => !done.Contains(n)).Select(Short).ToArray(); } }
    public bool Did(string quest) { return parts.Any(p => p.StartsWith(quest + " - from ", StringComparison.OrdinalIgnoreCase)); }
}
