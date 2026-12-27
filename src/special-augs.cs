using System;
using System.Collections.Generic;
using System.Linq;

// Type 18 and 19 augs: which ones can be worn together, and what their effects are worth.
// Lore sets and the suggested picks come from Zarax's "Type 18/19 Aug Information" sheet. Effect sizes come from the game's spell file.
// The sets follow the January 2027 change the developers announced: Enduring Harmony moves in with Harbinger, and Unspoken Odds with Legacies Lost.
// Until that update more combinations work, but a set picked by these rules is legal before and after it.
static class SpecialAugs {
    public static readonly string[] Kinds = { "Attacker", "Casting", "Assaulting", "Assault", "Defending", "Ventral Defense", "Dorsal Defense", "Defense",
        "Soothing", "Protecting", "Warding", "Enhancement", "Fortification", "Stealth", "Strategy" };

    // "Attacker", "Casting" and so on; "" when the aug is not a type 18 or 19 aug
    public static string Kind(string aug) {
        if (Set(aug) == "") return "";
        if (aug.EndsWith(" Defender")) return "Defense";
        return Kinds.FirstOrDefault(k => (" " + aug + " ").Contains(" " + k + " ")) ?? "";
    }

    // A and B are type 18, C and D are type 19. Only one aug of a kind can be worn from each set.
    public static string Set(string aug) {
        if (aug.StartsWith("Whispering Midnight ")) return "A";
        if (aug.StartsWith("Blazing Euphoria ") || aug.EndsWith(" of Jubilation")) return "C";
        if (aug.StartsWith("Rallos Zek Acolyte's ")) return "B";
        if (aug.StartsWith("Rallos Zek Devotee's ")) return "D";
        bool acolyte = aug.StartsWith("Acolyte's "), devotee = aug.StartsWith("Devotee's ");
        if (!acolyte && !devotee) return "";
        if (aug.EndsWith(" of Legacies Lost") || aug.EndsWith(" of Unspoken Odds")) return acolyte ? "B" : "D";
        if (aug.EndsWith(" of the Selenelion") || aug.EndsWith(" of the Harbinger") || aug.EndsWith(" of Enduring Harmony")) return acolyte ? "A" : "C";
        return "";
    }

    // Two augs that can't be worn together
    public static bool Clash(string a, string b) {
        return a == b || (Kind(a) != "" && Kind(a) == Kind(b) && Set(a) == Set(b));
    }

    static readonly string[] Melee = { "WAR", "PAL", "SHD", "MNK", "ROG", "BER", "RNG", "BST", "BRD" };
    static readonly string[] Casters = { "WIZ", "MAG", "ENC", "NEC" };

    // The kind to own in all four sets before looking at plain stats. "" for priests, who have no agreed one.
    public static string MustHave(string cls) { return Melee.Contains(cls) ? "Attacker" : Casters.Contains(cls) ? "Casting" : ""; }

    // Best current pick per set
    static readonly Dictionary<string, string> Best = new Dictionary<string, string> {
        {"Attacker A", "Acolyte's Attacker of the Harbinger"}, {"Attacker B", "Acolyte's Attacker of Legacies Lost"},
        {"Attacker C", "Devotee's Attacker of Enduring Harmony"}, {"Attacker D", "Devotee's Attacker of Legacies Lost"},
        {"Casting A", "Acolyte's Casting Fire of the Harbinger"}, {"Casting B", "Acolyte's Casting Ice of Unspoken Odds"},
        {"Casting C", "Devotee's Casting Magic of Enduring Harmony"}, {"Casting D", "Devotee's Casting Ice of Unspoken Odds"} };

    // The must-have augs a character is missing: set letter and the aug to get. Empty when all four are worn.
    public static List<KeyValuePair<string, string>> Missing(string cls, IEnumerable<string> wornAugs) {
        var kind = MustHave(cls);
        var list = new List<KeyValuePair<string, string>>();
        if (kind == "") return list;
        var have = new HashSet<string>(wornAugs.Where(a => Kind(a) == kind).Select(Set));
        foreach (var set in new[] { "A", "B", "C", "D" }) if (!have.Contains(set)) list.Add(new KeyValuePair<string, string>(set, Best[kind + " " + set]));
        return list;
    }

    // Damage of the spell a Casting aug fires. Two augs with the same proc both count (live logs).
    static readonly Dictionary<string, KeyValuePair<string, int>> Procs = new Dictionary<string, KeyValuePair<string, int>> {
        {"Acolyte's Casting Fire of the Harbinger", P("Burst of Flames X", 6000)}, {"Devotee's Casting Fire of the Harbinger", P("Burst of Flames X", 6000)},
        {"Acolyte's Casting Magic of the Selenelion", P("Hammer of Magic II", 6000)}, {"Devotee's Casting Magic of Enduring Harmony", P("Hammer of Magic III", 7000)},
        {"Acolyte's Casting Ice of Legacies Lost", P("Strike of Ice I", 5000)}, {"Devotee's Casting Ice of Legacies Lost", P("Strike of Ice II", 6000)},
        {"Acolyte's Casting Ice of Unspoken Odds", P("Strike of Ice III", 7000)}, {"Devotee's Casting Ice of Unspoken Odds", P("Strike of Ice IV", 8000)} };
    static KeyValuePair<string, int> P(string name, int damage) { return new KeyValuePair<string, int>(name, damage); }

    // Accuracy an Attacker aug adds, in percent
    public static double Accuracy(string aug) { return Kind(aug) != "Attacker" ? 0 : aug.StartsWith("Whispering") ? 5 : aug.StartsWith("Blazing") ? 7.14 : Set(aug) == "C" || Set(aug) == "D" ? 8.5 : 6; }

    // Points for 1% more accuracy, from how often raid melee missed (Sep to Dec 2026, leaning toward the harder December fights), assuming
    // even rolls. A developer has confirmed that a hit needs the attacker's roll to beat the defender's and that accuracy raises it, but not
    // how even the rolls are, so this is an estimate. Small, because raid melee rarely miss. Use Missing() for the four-Attacker rule: players rank those augs higher than this does.
    static readonly Dictionary<string, double> PerAccuracy = new Dictionary<string, double> {
        {"WAR", 15}, {"PAL", 14}, {"SHD", 11}, {"MNK", 20}, {"ROG", 16}, {"BER", 21}, {"RNG", 17}, {"BST", 15}, {"BRD", 28} };

    // Points for an aug's effect on top of its plain stats. Null when it can't be valued: show those without a number.
    public static double? EffectValue(string cls, string aug, IEnumerable<string> otherWornAugs) {
        var kind = Kind(aug); var others = otherWornAugs.ToList();
        if (kind == "" || kind == "Assault" || kind == "Enhancement" || kind == "Fortification" || kind == "Stealth" || kind == "Strategy") return 0;
        if (kind == "Attacker") { double per; return PerAccuracy.TryGetValue(cls, out per) ? Accuracy(aug) * per : 0; }
        if (kind == "Casting") {
            KeyValuePair<string, int> p; double scale;
            if (!Procs.TryGetValue(aug, out p) || !Scoring.ProcScale.TryGetValue(cls, out scale)) return null;
            // Two weeks of a raid wizard's log: Hammer of Magic II (6000) gave 0.36% and Strike of Ice I (5000) 0.32%
            return p.Value * 0.062 * scale;
        }
        // Fires only when a weapon skill or basic combat ability is used
        if (kind == "Assaulting") return Casters.Contains(cls) || cls == "CLR" || cls == "DRU" || cls == "SHM" ? 0 : (double?)null;
        // 0.8% or 1.1% less melee damage from the front. Two of them don't add up.
        if (kind == "Ventral Defense") {
            double cut = Set(aug) == "C" || Set(aug) == "D" ? 1.1 : 0.8;
            double worn = others.Where(o => Kind(o) == kind).Select(o => Set(o) == "C" || Set(o) == "D" ? 1.1 : 0.8).DefaultIfEmpty(0).Max();
            return "WAR PAL SHD".Contains(cls) ? Math.Max(0, cut - worn) * 750 : 0;
        }
        return null;
    }
}
