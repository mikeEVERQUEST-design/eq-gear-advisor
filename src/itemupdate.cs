using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;

// "Check for item updates": downloads the public item dump from items.sodeq.org at startup and when the player asks, and keeps
// only what differs from the data built into the app: new level 100+ items and augs, and changed stats.
static class ItemUpdate {
    public const string Url = "https://items.sodeq.org/downloads/items.txt.gz";

    // when the dump behind the built-in data was taken; older entries the app lacks were left out on purpose
    const string BuiltInDate = "2026-12-24 08:00:31";

    public class Result {
        public bool NothingNew;    // the dump hasn't changed since the last check
        public DateTime Dumped;
        public List<string> Added = new List<string>(), Changed = new List<string>();
    }

    static readonly string[] SlotBits = "Charm Ear Head Face Ear Neck Shoulders Arms Back Wrist Wrist Range Hands Primary Secondary Fingers Fingers Chest Legs Feet Waist Power_Source Ammo".Split(' ');
    static readonly string[] ClassBits = "WAR CLR PAL RNG SHD DRU MNK BRD ROG SHM NEC WIZ MAG ENC BST BER".Split(' ');
    static readonly Dictionary<string, string> Types = new Dictionary<string, string> {
        {"0","1HS"}, {"1","2HS"}, {"2","1HP"}, {"3","1HB"}, {"4","2HB"}, {"5","Bow"}, {"8","Shield"}, {"35","2HP"}, {"45","H2H"}, {"27","Arrow"} };
    // our column, the dump's column
    static readonly string[][] Numbers = new[] { "hint heroic_int", "hwis heroic_wis", "hdex heroic_dex", "hsta heroic_sta", "hagi heroic_agi", "hstr heroic_str", "spell_damage spelldmg",
        "heal_amount healamt", "ac ac", "hp hp", "atk attack", "req_level reqlevel", "hcha heroic_cha", "damage damage", "delay delay", "backstab backstabdmg" }.Select(s => s.Split(' ')).ToArray();
    static readonly string[] Columns = new[] { "kind", "id", "name", "worn_slots", "classes", "aug_types", "weapon", "icon", "luck_min", "luck_max", "focus", "worn_effect", "proc" }
        .Concat(Numbers.Select(n => n[0])).ToArray();

    public static string FileIn(string settings) { return Path.Combine(settings, "items-update.tsv"); }
    static string StampIn(string settings) { return Path.Combine(settings, "items-update.stamp"); }

    static string Version { get { return typeof(ItemUpdate).Assembly.GetName().Version + " "; } }

    // at startup: only an update made by this version applies, since a newer app has newer data built in
    public static void Load(string settings) {
        if (File.Exists(StampIn(settings)) && File.ReadAllText(StampIn(settings)).StartsWith(Version)) FullData.Apply(FileIn(settings));
    }

    static int Int(string s) { int v; int.TryParse(s, out v); return v; }

    // one dump row in the shape of the app's own columns
    static Dictionary<string, string> Convert(Func<string, string> d) {
        var r = new Dictionary<string, string>();
        foreach (var n in Numbers) r[n[0]] = Int(d(n[1])).ToString();
        long bits; long.TryParse(d("slots"), out bits);
        r["worn_slots"] = string.Join(",", SlotBits.Where((s, i) => (bits >> i & 1) != 0).Select(s => s.Replace('_', ' ')).Distinct().ToArray());
        int classes = Int(d("classes"));
        r["classes"] = (classes & 65535) == 65535 ? "*" : string.Join(",", ClassBits.Where((c, i) => (classes >> i & 1) != 0).ToArray());
        long augtype; long.TryParse(d("augtype"), out augtype);
        bool aug = augtype > 0;
        r["kind"] = aug ? "aug" : "gear";
        r["aug_types"] = aug ? string.Join(",", Enumerable.Range(0, 32).Where(i => (augtype >> i & 1) != 0).Select(i => (i + 1).ToString()).ToArray())
                             : string.Join(",", Enumerable.Range(1, 6).Select(i => d("augslot" + i + "type")).Where(t => t != "" && t != "0").ToArray());
        string type;
        r["weapon"] = !aug && (Int(d("damage")) > 0 || d("itemtype") == "8") && Types.TryGetValue(d("itemtype"), out type) ? type : "";
        r["id"] = d("id"); r["name"] = d("name"); r["icon"] = d("icon"); r["luck_min"] = d("minluck"); r["luck_max"] = d("maxluck");
        r["focus"] = d("focusname"); r["worn_effect"] = d("wornname"); r["proc"] = d("procname");
        return r;
    }

    public static Result Run(string settings) {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        Directory.CreateDirectory(settings);
        var result = new Result();
        var head = (HttpWebRequest)WebRequest.Create(Url); head.Method = "HEAD"; head.UserAgent = "EQGearAdvisor"; head.Timeout = 30000;
        using (var res = (HttpWebResponse)head.GetResponse()) result.Dumped = res.LastModified;
        var stamp = Version + result.Dumped.ToUniversalTime().Ticks;
        if (File.Exists(StampIn(settings)) && File.ReadAllText(StampIn(settings)) == stamp) { result.NothingNew = true; return result; }
        var temp = Path.Combine(settings, "items.download");
        try {
            using (var web = new WebClient()) { web.Headers[HttpRequestHeader.UserAgent] = "EQGearAdvisor"; web.DownloadFile(Url, temp); }
            using (var fs = File.OpenRead(temp)) Compare(fs, settings, result);
        } finally { try { File.Delete(temp); } catch { } }
        File.WriteAllText(StampIn(settings), stamp);
        return result;
    }

    public static void Compare(Stream gz, string settings, Result result) {
        var lines = new List<string> { string.Join("\t", Columns) };
        int read = 0;
        using (var sr = new StreamReader(new GZipStream(gz, CompressionMode.Decompress), Encoding.UTF8)) {
            var head = sr.ReadLine().Split('|'); var at = new Dictionary<string, int>();
            for (int i = 0; i < head.Length; i++) at[head[i]] = i;
            foreach (var need in new[] { "id", "name", "slots", "classes", "hp", "augtype", "heroic_int" })
                if (!at.ContainsKey(need)) throw new InvalidDataException("The item file's layout has changed (no " + need + " column).");
            string line;
            while ((line = sr.ReadLine()) != null) {
                var f = line.Split('|');
                if (f.Length != head.Length) continue;
                Func<string, string> d = c => { int i; return at.TryGetValue(c, out i) ? f[i].Trim() : ""; };
                read++;
                if (d("slots") == "0" || Math.Abs((long)Int(d("hp"))) > 200000 || Math.Abs((long)Int(d("ac"))) > 20000) continue;
                var row = Convert(d);
                bool known, changed;
                FullData.Differs(row, out known, out changed);
                if (known && !changed) continue;
                if (!known && (Math.Max(Int(d("reqlevel")), Int(d("reclevel"))) < 100 || string.CompareOrdinal(d("created"), BuiltInDate) <= 0 && string.CompareOrdinal(d("updated"), BuiltInDate) <= 0 || d("summonedflag") == "1" || d("norent") == "0")) continue;
                (known ? result.Changed : result.Added).Add(row["name"]);
                lines.Add(string.Join("\t", Columns.Select(c => row[c].Replace('\t', ' ')).ToArray()));
            }
        }
        // a cut-off or wrong download must not replace good data
        if (read < 100000) throw new InvalidDataException("The download looks incomplete (" + read.ToString("N0") + " items).");
        File.WriteAllLines(FileIn(settings), lines.ToArray(), Encoding.UTF8);
    }
}
