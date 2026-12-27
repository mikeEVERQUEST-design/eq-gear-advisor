using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

// What each stat and focus is worth. One point = 0.001% of what the class is there to do
// (damage, healing or staying alive), so 1000 points is about a 1% better character.
// Sources and confidence for every number: eq-math.md in this folder.
static class Scoring {
    // survival counts 75% for tanks, 30% for priests, 15% for everyone else
    // 1 AC = 10 HP for knights, live players' usual rule (raid logs could not confirm or refute it), scaled by how much of each point the class keeps past the soft cap
    static readonly Dictionary<string, string> Table = new Dictionary<string, string> {
        {"WAR", "hdex:3.7 hagi:1.5 hsta:3.6 hstr:0.5 hwis:0.4 ac:0.88 hp:0.083 atk:1 luck:4"},
        {"PAL", "hdex:6 hagi:1.5 hsta:3.5 hstr:0.5 hwis:0.4 ac:0.83 hp:0.083 atk:1 luck:3"},
        {"SHD", "hdex:4.3 hagi:1.5 hsta:3.5 hstr:0.5 hint:0.4 ac:0.83 hp:0.083 atk:1 luck:3"},
        {"MNK", "hdex:7 hagi:0.4 hsta:0.8 hstr:0.3 hwis:0.2 atk:3.5 ac:0.18 hp:0.02 luck:11"},
        {"ROG", "hdex:5.5 hagi:0.4 hsta:0.8 hstr:0.3 hwis:0.2 atk:3.5 ac:0.17 hp:0.02 luck:12"},
        {"BER", "hdex:2.5 hagi:0.4 hsta:0.8 hstr:0.3 hwis:0.2 atk:3.5 ac:0.17 hp:0.02 luck:12"},
        {"RNG", "hdex:3.5 hagi:0.4 hsta:0.8 hstr:0.3 hwis:0.3 atk:3 ac:0.19 hp:0.02 luck:7.5"},
        {"BST", "hdex:6 hagi:0.4 hsta:0.8 hstr:0.2 hwis:0.3 spell_damage:0.03 atk:2 ac:0.17 hp:0.02 luck:7"},
        {"BRD", "hdex:5.8 hagi:0.4 hsta:0.8 hstr:0.2 hint:0.3 spell_damage:0.03 atk:2 ac:0.18 hp:0.02 luck:7"},
        {"CLR", "heal_amount:0.25 hwis:0.8 hsta:1.1 hagi:0.2 ac:0.36 hp:0.04 luck:14"},
        {"DRU", "heal_amount:0.12 spell_damage:0.04 hwis:0.8 hsta:1.1 hagi:0.2 ac:0.32 hp:0.04 luck:9"},
        {"SHM", "heal_amount:0.15 spell_damage:0.01 hwis:0.8 hsta:1.1 hagi:0.2 ac:0.34 hp:0.04 luck:9"},
        {"WIZ", "spell_damage:0.15 hint:0.5 hsta:0.5 hagi:0.1 ac:0.17 hp:0.023 luck:9"},
        {"MAG", "spell_damage:0.1 hint:0.5 hsta:0.5 hagi:0.1 ac:0.17 hp:0.023 luck:6"},
        {"ENC", "spell_damage:0.08 hint:0.5 hsta:0.5 hagi:0.1 ac:0.17 hp:0.023 luck:5.5"},
        {"NEC", "spell_damage:0.01 hint:0.5 hsta:0.5 hagi:0.1 ac:0.17 hp:0.023 luck:6"} };

    // parsed once per class: swaps are scored many thousands of times. Callers don't change what they get.
    static readonly Dictionary<string, Dictionary<string, double>> parsed = new Dictionary<string, Dictionary<string, double>>();
    public static Dictionary<string, double> Weights(string cls) {
        Dictionary<string, double> w;
        if (!parsed.TryGetValue(cls, out w)) parsed[cls] = w = Table[cls].Split(new[] { ' ' }).Select(p => p.Split(new[] { ':' })).ToDictionary(p => p[0], p => double.Parse(p[1], CultureInfo.InvariantCulture));
        return w;
    }

    // The stat to name in aug rows and to rank power sources by. Not the biggest weight: that would be luck, which few items have.
    public static string MainStat(string cls) {
        return "CLR DRU SHM".Contains(cls) ? "hwis" : "WIZ MAG ENC NEC".Contains(cls) ? "spell_damage" : "hdex";
    }

    // Share of a class's damage by the slot whose focus boosts it, from six months of real fights. Druid and shaman are halved, since they also heal.
    static readonly Dictionary<string, string> Shares = new Dictionary<string, string> {
        {"WIZ", "Arms:0.56 Head:0.29 Hands:0.07"}, {"MAG", "Arms:0.56 Head:0.03"}, {"ENC", "Wrist:0.75 Head:0.03"},
        {"NEC", "Arms:0.36 Head:0.23 Wrist:0.2 Range:0.06"}, {"DRU", "Arms:0.34 Head:0.05 Hands:0.03"}, {"SHM", "Head:0.16 Wrist:0.12 Range:0.1"} };

    // Middle of the damage focus roll, then middle of the critical damage focus roll, by the gear set's name.
    // Veiled Whispers is assumed equal to Gilded Thorns, as Shattered Dominion was to Resonant Fracture.
    static readonly Dictionary<string, double[]> Sets = new Dictionary<string, double[]> {
        {"Gilded Thorns", new[] { 207.5, 44.5 }}, {"Veiled Whispers", new[] { 207.5, 44.5 }},
        {"Resonant Fracture", new[] { 192.5, 41 }}, {"Shattered Dominion", new[] { 192.5, 41 }} };

    static bool NewSet(string item) { return item.EndsWith("Gilded Thorns") || item.EndsWith("Veiled Whispers"); }

    // Points gained by swapping one set piece's damage focus for another; null when either focus is unknown, so the app should flag it instead.
    public static double? FocusGain(string cls, string slot, string oldItem, string newItem) {
        // Class robes add 9% base damage to the class's main spell line. Resonant Fracture already does this for the wizard's level 130 fire spell:
        // it rose from 1.83 to 1.92 times base after that robe, while magic and cold did not move. A newer robe is not known to add more.
        if (slot == "Chest") {
            if ("WIZ MAG ENC NEC".IndexOf(cls) < 0 || !NewSet(newItem)) return null;
            if (oldItem.EndsWith("Resonant Fracture") || NewSet(oldItem)) return 0;
            return cls == "WIZ" && oldItem.EndsWith("Rebellion") ? 2000 : (double?)null;
        }
        string row; if (!Shares.TryGetValue(cls, out row)) return null;
        var share = row.Split(new[] { ' ' }).Select(p => p.Split(new[] { ':' })).Where(p => p[0] == slot).Select(p => double.Parse(p[1], CultureInfo.InvariantCulture)).FirstOrDefault();
        if (share == 0) return null;
        var a = Sets.Where(s => oldItem.EndsWith(s.Key)).Select(s => s.Value).FirstOrDefault();
        var b = Sets.Where(s => newItem.EndsWith(s.Key)).Select(s => s.Value).FirstOrDefault();
        if (a == null || b == null) return null;
        // From the solved wizard formula: one point of the main roll is worth about 0.085% of that element's damage and one point
        // of the critical roll about 0.37%, halfway between ordinary play and raid buffs.
        return share * ((b[0] - a[0]) * 85 + (b[1] - a[1]) * 370);
    }

    // Average worth of a sympathetic proc to a wizard. Measured, except Surge of Ice, which is scaled from its size next to Blaze of Fire on other classes.
    static readonly Dictionary<string, double> Procs = new Dictionary<string, double> {
        {"Sympathetic Blaze of Fire", 900}, {"Sympathetic Surge of Ice", 800}, {"Sympathetic Hammer of Magic", 290}, {"Sympathetic Spike of Ice", 200} };
    // Blaze of Fire's share of damage next to a wizard's: magician and enchanter measured, necromancer a guess
    public static readonly Dictionary<string, double> ProcScale = new Dictionary<string, double> { {"WIZ", 1}, {"MAG", 0.65}, {"ENC", 0.7}, {"NEC", 0.3} };

    // Points for a sympathetic proc. A second copy of a proc you already wear counts in full: in live logs an enchanter with two copies
    // fired the proc twice as often, often twice in the same second. Null when the proc or class was not measured, so the app should show it without a value.
    public static double? ProcValue(string cls, string focus, IEnumerable<string> otherWornFocuses) {
        double worth, scale;
        if (!Procs.TryGetValue(focus, out worth) || !ProcScale.TryGetValue(cls, out scale)) return null;
        return worth * scale;
    }

    // Stats on file that get no points, and why. Keys are the names the item data uses.
    public static readonly Dictionary<string, string> NotScored = new Dictionary<string, string> {
        {"HP Regen", "Raid gear is far over the most you can gain from items."},
        {"Mana Regen", "Raid gear is over the most you can gain from items."},
        {"End Regen", "Only 1 per piece on current gear."},
        {"Clairvoyance", "Gives mana back now and then. It adds no damage or healing."},
        {"Purity", "What it does could not be confirmed, and current raid armor all has the same amount."},
        {"Haste", "Worn haste is capped and raid buffs reach the cap."},
        {"Resists", "Raid gear is far over the resist caps."},
        {"Strength, Stamina, Agility, Dexterity, Wisdom, Intelligence", "The plain stats are capped, and raid gear is over the cap. Only the heroic part counts."},
        {"Charisma", "Only matters for charm, some crowd control and vendor prices."},
        {"Backstab, Kick, Bash, Frenzy, Flying Kick, Tiger Claw", "Adds a flat 12 to 20 to hits in the tens or hundreds of thousands."} };

    // Heroic stats feed their item mods (Accuracy, Avoidance, Shielding and so on) up to 4,000, then those mods stop growing.
    public const int HeroicSoftCap = 4000;
    // Attack from items: 250, plus 600 from the Enhanced Aggression AA. Hero's Fortitude raises it further, see AttackCap.
    public const int ItemAttackCap = 850;

    // How much Attack from items counts for one character: 10 a rank from Enhanced Aggression (60 ranks) and from Hero's Fortitude (114 ranks
    // through Shattering of Ro, earned from achievements, so few characters have them all). Leave a rank out when it isn't known.
    public static int AttackCap(int? enhancedAggression = null, int? herosFortitude = null) {
        return 250 + 10 * (enhancedAggression ?? 60) + 10 * (herosFortitude ?? 0);
    }

    // How much of a stat's weight still counts at the total you wear, augs included: 1 is all of it, 0 is none.
    // Heroic Dex keeps adding critical hits past 4,000 (the crit formula in the "Crit Chance Calc" sheet has no stop), so it keeps more
    // of its weight for classes that don't already crit on nearly every swing.
    static readonly Dictionary<string, double> DexPastCap = new Dictionary<string, double> {
        {"MNK", 0.9}, {"BST", 0.9}, {"BRD", 0.9}, {"WAR", 0.4}, {"PAL", 0.4}, {"SHD", 0.4}, {"ROG", 0.7}, {"BER", 0.3}, {"RNG", 0.4} };

    public static double CapFactor(string cls, string stat, double wornTotal, int attackCap = ItemAttackCap) {
        double keep;
        if (stat == "atk") return wornTotal >= attackCap ? 0 : 1;
        if (stat == "hdex" && wornTotal >= HeroicSoftCap && DexPastCap.TryGetValue(cls, out keep)) return keep;
        if (stat.StartsWith("h") && stat.Length == 4 && stat != "heal") return wornTotal >= HeroicSoftCap ? 0.25 : 1;
        return 1;
    }

    // Weights with every stat that is already past its cap turned down. 'worn' is the total of each stat on the gear and augs you wear.
    public static Dictionary<string, double> Weights(string cls, IDictionary<string, double> worn, int attackCap = ItemAttackCap) {
        return Weights(cls).ToDictionary(p => p.Key, p => p.Value * (worn.ContainsKey(p.Key) ? CapFactor(cls, p.Key, worn[p.Key], attackCap) : 1));
    }

    // Points for moving one stat from one worn total to another, up or down. Only the part under the cap counts in full:
    // going from 840 to 940 Attack with a cap of 850 is 10 useful Attack, not 100.
    public static double Worth(string cls, string stat, double from, double to, int attackCap = ItemAttackCap) {
        double weight;
        if (from == to || !Weights(cls).TryGetValue(stat, out weight)) return 0;
        if (from > to) return -Worth(cls, stat, to, from, attackCap);
        double cap = stat == "atk" ? attackCap : HeroicSoftCap;
        double under = Math.Max(0, Math.Min(to, cap) - Math.Min(from, cap));
        return weight * (under * CapFactor(cls, stat, 0, attackCap) + (to - from - under) * CapFactor(cls, stat, cap, attackCap));
    }

    // Points for a swap. 'worn' is the total of each stat you wear, 'change' is the new piece minus the old one.
    public static double SwapScore(string cls, IDictionary<string, double> worn, IDictionary<string, double> change, int attackCap = ItemAttackCap) {
        return change.Sum(c => { double now; worn.TryGetValue(c.Key, out now); return Worth(cls, c.Key, now, now + c.Value, attackCap); });
    }

    // True when a swap gives up Heroic Dex and only comes out ahead because of Attack. What a point of Attack is worth
    // could not be measured, so Heroic Dex wins those: don't suggest them.
    public static bool AttackOverDex(string cls, IDictionary<string, double> worn, IDictionary<string, double> change, int attackCap = ItemAttackCap) {
        double dex, attack;
        if (!change.TryGetValue("hdex", out dex) || dex >= 0 || !change.TryGetValue("atk", out attack) || attack <= 0) return false;
        return SwapScore(cls, worn, change.Where(c => c.Key != "atk").ToDictionary(c => c.Key, c => c.Value), attackCap) <= 0;
    }

    // Weapon damage. The share of a class's job that rides on each hand's weapon: measured share of its damage from swings (eq-math.md),
    // times how much of its job is damage (25% tanks, 85% the rest). Two one-handers split it 62/38, since main-hand swings land more.
    // Priests and casters aren't listed: their weapon swings are worth nothing, so only the item's stats count.
    static readonly Dictionary<string, double> SwingShare = new Dictionary<string, double> {
        {"WAR", 0.22}, {"PAL", 0.21}, {"SHD", 0.16}, {"MNK", 0.78}, {"ROG", 0.76}, {"BER", 0.79}, {"BST", 0.48}, {"BRD", 0.47}, {"RNG", 0.09} };
    const double RangerBowShare = 0.65;

    // hand: "Primary", "Secondary" or "Range". dualWield: a weapon, not a shield, is in the other hand.
    // Damage and backstab are the weapon's own plus its weapon aug's. Returns points, or null when a number is missing, which must not be read as 0.
    // Only for two weapons used the same way: never a two-hander against two one-handers, or either against a one-hander and shield.
    public static double? WeaponScore(string cls, string hand, bool dualWield, double oldDamage, double oldDelay, double oldBackstab, double newDamage, double newDelay, double newBackstab) {
        double share;
        if (hand == "Range") { if (cls != "RNG") return 0; share = RangerBowShare; }
        else if (!SwingShare.TryGetValue(cls, out share)) return 0;
        else if (dualWield) share *= hand == "Secondary" ? 0.38 : 0.62;
        if (oldDamage <= 0 || oldDelay <= 0 || newDamage <= 0 || newDelay <= 0) return null;
        double change = newDamage / newDelay / (oldDamage / oldDelay) - 1;
        if (cls == "ROG" && hand == "Primary" && oldBackstab > 0) change = (change + newBackstab / oldBackstab - 1) / 2;
        return 100000 * share * change;
    }

    public static readonly Dictionary<string, string> Help = new Dictionary<string, string> {
        {"Heroic Int", "Adds mana: every 4 points is about 82 mana, and every 25 is 1 mana regen. Every 400 also cuts the spell damage you take by 1% (your higher of Int and Wis counts). It does not make spells hit harder."},
        {"Heroic Wis", "Adds mana for priests and hybrids: every 4 points is about 82 mana, and every 25 is 1 mana regen. Every 400 also cuts the spell damage you take by 1% (your higher of Int and Wis counts). It does not make heals bigger."},
        {"Heroic Dex", "Raises your chance to hit, critical hit and proc. Every 25 points is also about +1% riposte, parry and block, if your class has them. The best stat for melee damage until you crit on nearly every hit."},
        {"Heroic Sta", "Adds about 16 hit points a point, and melee damage reduction: Shielding goes up 1% for every 400 points, to 45% at 4,000."},
        {"Heroic Agi", "Every 25 points is about +1% dodge, plus a little AC and avoidance. Monsters cancel most of the dodge: raid tanks dodge under 1% of swings."},
        {"Heroic Str", "Every 10 points adds only 1 melee damage, and 1 AC if you hold a shield. The weakest heroic stat for most classes."},
        {"Spell Dmg", "Added to each direct damage spell, and it can crit. Slow spells get all of it or more, fast ones about a quarter. Procs get a quarter. Damage over time spells get none."},
        {"Heal Amt", "Added to each direct heal. Slow heals get all of it or more, fast heals about a quarter."},
        {"AC", "Lowers the average melee hit you take. Past a soft cap each point counts for only part: 35% for warriors, 33% for knights, about 30% for chain and monks, 25% for cloth. It never stops helping. Shield AC counts far more. Most spells ignore AC."},
        {"HP", "How much you can take before you drop. Tank players usually count 1 AC as about 10 HP."},
        {"Attack", "Feeds the first ATK number in your inventory window (Offense): melee hits land nearer their maximum. It does nothing for spells, and only so much from items counts. Attacker augs are different: they raise the second ATK number (Accuracy)."},
        {"Luck", "Half of your critical hits become lucky and hit harder. It does not make you crit more often. It works on spells, heals and melee, counts in steps of 10, and is worth the most to healers and to warriors, rogues, monks and berserkers."},
        {"Clairvoyance", "Gives some mana back after you cast a spell. It does not add damage."},
        {"Mana", "How long you can keep casting. It does not change how hard you hit."},
        {"Accuracy", "Raises your chance to land a melee or bow hit. Heroic Dex adds to it. The second ATK number in your inventory window is your full chance to hit, and Attacker augs raise that one by a percentage."},
        {"Avoidance", "Lowers the chance that you are hit in melee. Heroic Agi adds to it."},
        {"Combat Effects", "Makes your weapons proc more often. Heroic Dex adds to it."},
        {"Shielding", "Cuts the melee damage you take. Heroic Sta adds to it."} };

    // "CLS/Stat" wins over the plain "Stat" line
    public static readonly Dictionary<string, string> Target = new Dictionary<string, string> {
        {"Heroic Int", "steps of 25. No damage goal, so don't trade a better focus for it."},
        {"Heroic Wis", "steps of 25. Enough mana to last the fight, then stop."},
        {"Heroic Dex", "steps of 25. Accuracy stops growing at 4,000, but critical hits keep coming: about 1% more per 100 points until you crit every time."},
        {"WAR/Heroic Dex", "enough to crit on about 95% of melee hits in your usual group. Raid warriors are already there, so AC, HP and Heroic Sta come next."},
        {"BER/Heroic Dex", "enough to crit on about 95% of melee hits. Past that it adds little."},
        {"RNG/Heroic Dex", "enough to crit on about 95% of hits. The typical ranger measured crits on about 87%. Bow shots by the best raid rangers already crit every time."},
        {"BST/Heroic Dex", "no stop yet. The typical beastlord measured crits on about 78% of melee hits, the best raiders on 88%, so more still helps, even past 4,000."},
        {"MNK/Heroic Dex", "no stop yet. Raid monks crit on about 93% of melee hits, so more still helps, even past 4,000."},
        {"BRD/Heroic Dex", "no stop yet. The typical bard measured crits on about 71% of melee hits, the best raiders on 82%, so more still helps, even past 4,000."},
        {"ROG/Heroic Dex", "enough to crit on about 95% of hits. The typical rogue measured crits on about 86%, the best raid rogues on 99%."},
        {"Heroic Sta", "steps of 400 (401, 801 and so on), up to 4,000."},
        {"Heroic Agi", "steps of 25, up to 4,000 on your character sheet."},
        {"Heroic Str", "no number worth chasing."},
        {"Spell Dmg", "no break number. More is always a little better, but it is a small part of your damage."},
        {"WIZ/Spell Dmg", "no break number. In a real raid wizard's log, 100 more adds about 0.015% to a main nuke. A better focus is worth far more."},
        {"MAG/Spell Dmg", "no break number. More is always a little better, but it is a small part of your damage."},
        {"NEC/Spell Dmg", "not worth chasing. About 89% of necromancer damage is over time, which ignores it."},
        {"SHM/Spell Dmg", "not worth chasing. About 80% of shaman damage is over time, which ignores it."},
        {"Heal Amt", "no break number. More is always a little better."},
        {"AC", "no cap to reach. At level 130 raid gear is far past the soft cap, and more still helps."},
        {"HP", "enough to live through the biggest hit you expect. No break number."},
        {"Attack", "850 from gear and augs with all 60 ranks of Enhanced Aggression, plus 10 for each rank of Hero's Fortitude. More from items does nothing."},
        {"Luck", "10 first, where half of crits turn lucky, then every full 10. Current raid gear reaches about 400."},
        {"Accuracy", "300, which you reach at 4,000 Heroic Dex."},
        {"Avoidance", "300, which you reach at 4,000 Heroic Agi."} };
}
