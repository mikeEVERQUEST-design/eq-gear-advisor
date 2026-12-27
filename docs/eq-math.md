# How EverQuest does the math, and how sure I am

Written 2026-12-24 for the gear advisor. Files: `scoring.cs` (weights, focus values, tooltips, goals), `luck.tsv` (item, low roll, high roll for 589 items).
One point = 0.001% of what the class is there to do.

Updated the same day with six months of real fights: 139.8 million combat events covering all 16 classes (**R** below, class totals only).

Live EverQuest only: mike does not want fan-server data (EQEmu, Project 1999). Everything that came from there was removed or replaced on Dec 24, 2026; see "Fan-server data removed" near the end.

Confidence: **G** game data file, **D** developer statement or formula, **L** measured in a real level 130 wizard log (50,805 hits, Dec 10 to 24), **P** one player's test, **E** my estimate.

## Direct damage spells
- Hit = boosted base, plus damage focus, plus Spell Damage. A crit multiplies the boosted base (with critical damage focus) but not the ordinary damage focus. (D, fits L)
- Crits land on about 67% of hits, and fixed-damage procs crit for exactly 7.2 or 7.7 times. (L)
- An average hit is 26 to 38 times the spell's listed damage. (L)
- Spell Damage added = SD x (cast + the longer of recast and recovery) / 7; 25% under 2.5 seconds; 0.167 x (seconds - 1) between 2.5 and 7. It cannot exceed the spell's base damage. (D)
- **Spell Damage does crit.** Pyromancy (66,000 base) hit for 67,669 and Cryomancy (80,000 base) for 81,669: both exactly +1,669, a quarter of about 6,676 SD, and the plain Pyromancy crit was exactly 7.2 times the total. Some web sources say it doesn't crit. (L, G)
- All of that Spell Damage came to about 1.2% of the damage. (L with D formula)
- Heroic Int and Wis give mana only: +82 per 4 points, +1 regen per 25. (D)

## The solved wizard formula (L)
An ordinary hit = E x total% + Spell Damage x T x (1 + p) + about 5,000, and 22,000 more on some hits.
- E = listed base x effectiveness x (1 + p). p is a roll of 5 to 8% that matches the Improved Familiar buff. T is the time factor above.
- Effectiveness is 1.98 for Ethereal Fire and 1.89 for the other main spells. Each Focus AA rank adds 0.03 to its spell.
- total% was 431 to 456 without burn buffs, on fire, magic and cold alike.
- On 1,119 hits held back from the fit, 73 to 75% were predicted within 5 points (2 to 3% by chance).
- A crit multiplies the base, effectiveness, the critical focus roll and Spell Damage. It does not multiply the main focus roll. Not every crit is explained yet.

Worth on an ordinary Ethereal Fire cast: +100 Spell Damage 0.01 to 0.02%; +1 point of the main focus roll 0.11%; +1 point of the critical focus roll 0.46%; +0.05 crit multiplier 0.42%; +1% crit rate 1.0%; one Focus AA rank 1.5%; +9% effectiveness 4.8%. The app uses values between these and raid-buffed play for focus.

## What the gear dates showed (L)
- Resonant Fracture sleeves against Shattered Dominion sleeves: no change in fire damage, as the equal focus ranges predict.
- Robe of Resonant Fracture: Ethereal Fire effectiveness went from 1.83 to 1.92 between March 31 and June 2, while magic and cold stayed at 1.83. The robe (April 4) is the only fitting change found.
- Newer jewelry raised the lucky bonus by about 0.01 per piece. The bonus went from 0.65-0.68 to 0.68-0.71 between June and November 2026.
- Destructive Fury AA on the magician: +0.05 crit multiplier per rank, in step with the purchases.
- Other players' upgrades (84 usable cases) only show Spell Damage, and about one step in three may be a false alarm. They cannot value single items and were not used in the scoring.

## Sympathetic procs (L)
- Shares of wizard damage over two weeks: Blaze of Fire 0.91%, Hammer of Magic II 0.36%, Strike of Ice I 0.32%, Hammer of Magic 0.29%, Spike of Ice 0.20%. Each fired 45 to 47 times per 100 casts, so different procs stack.
- Two identical procs both fire. See the live proc measurements at the end. (R)

## Focus
- Gilded Thorns: 195 to 220% damage and 42 to 47% critical damage. Resonant Fracture and Shattered Dominion: 180 to 205% and 38 to 44%. (G)
- Veiled Whispers is assumed equal to Gilded Thorns. (E)
- Arms = fire, Head = magic, Hands = cold, Wrist = poison, Range = disease. (G plus raidloot)
- Wizard damage by type: fire 57%, magic 31%, cold 5%. (L) Over six months, with other wizards included, it is about 56%, 29% and 7%, which is what the scoring uses. The other casters' shares also come from measured fights. (R, G)
- Class robes: the wizard robe focus adds 9% base damage to Ethereal Fire. The gear dates suggest the Resonant Fracture robe already gives it, so a newer robe gets no focus credit. (G, L)

## Luck
- About half of crits are lucky at 10+ luck (49% measured). It works in steps of 10. (D, L)
- Lucky crits added 68 to 71% of base damage. The worn gear added up to about 390 luck, which fits a steady +1.2 per 10 luck with no cap in sight. The published cap of 240 may be out of date. (L, E)
- In that log all luck was worth about 4% of damage, so 10 more luck is about 0.07%. (L, E)

## AC and mitigation
- Item AC x 4/3, plus skill and buffs. Above the soft cap each point returns: WAR 35%, PAL/SHD 33%, RNG 31.5%, CLR/MNK/BRD 30%, ROG/SHM/BST/BER 28%, DRU 26.5%, cloth 25%. (G, D)
- How much a point of mitigation lowers an average hit on live is not known. The AC weight uses 1 AC = 10 HP for knights, scaled by each class's return above. Two live players gave that in 2011. It is a rule of thumb, not a test; see "AC from live logs" at the end. (P)
- Shield AC returns far more: about 2.4 times ordinary AC for a warrior. (D)

## Avoidance and heroic stats
- 25 heroic Dex = +1 point riposte, parry and block; 25 heroic Agi = +1 point dodge. Monsters' heroic strikethrough cancels some or all of it. Fanra's page also says 0.1% in one place, but its own worked example gives 1 point. (D)
- Item mods fed by heroic stats stop growing at 4,000. (D) The app gives a quarter of the weight past that. (E)
- Warrior test, 10 minutes on a raid dragon, two weapons, damage taken / DPS: hDex 90k/215k, hAgi 96k/195k, hSta 98k/189k. With a shield: 85k/120k, 89k/109k, 98k/106k. (P) This, with the measured crit rates below, sets the tank and melee weights.
- Players disagree on raid tanks: many prefer HP and heroic Sta. The weights lean toward heroic Dex and AC.

## All 16 classes, measured (R)
| Class | Players | Main damage | Main crit rate | Crit x / lucky x |
|---|---|---|---|---|
| Warrior | 28 | melee 89% | 96% | 3.65 / 4.28 |
| Paladin | 8 | melee 85% | 82% | 5.45 / 6.05 |
| Shadow Knight | 27 | melee 66% | 82% | 5.35 / 6.01 |
| Ranger | 27 | bow 76% | 97%, bow 100% | 5.45 / 6.02 |
| Rogue | 21 | melee 89% | 93% | 3.60 / 4.26 |
| Monk | 20 | melee 92% | 84% | 3.69 / 4.28 |
| Berserker | about 1 | melee 93% | 98% | 3.78 / 4.35 |
| Beastlord | 28 | melee 57%, pet 17% | 84% | 5.41 / 5.97 |
| Bard | 39 | melee 55%, over time 22%, direct 21% | 77% | 5.52 / 6.00 |
| Cleric | 26 | healing | heals 65% | heals 2.00 / 2.67 |
| Druid | 11 | over time 67%, direct 31% | 68% | heals 2.00 / 2.6 to 2.67 |
| Shaman | 49 | over time 80% | 76% | heals 2.00 / 2.67 |
| Wizard | 6 | direct 99% | 77% | 7.20 / 7.89 |
| Magician | 38 | direct 66%, pet 33% | 76% | 6.00 / 6.57 |
| Necromancer | 18 | over time 89% | 77% | 6.29 / 6.68 |
| Enchanter | 11 | direct 51%, over time 49% | 78% and 54% | 6.00 / 6.69 |

- Half of all crits are lucky for every class. A lucky crit adds about 0.4 to 0.7 times the base hit, so luck matters most where the crit multiplier is small: melee classes and healers.
- Rates include raid buffs and burns. One group-geared warrior crit on 61% of hits, so Heroic Dex is worth more than the table says for a character far below the raid rate.
- Focus shares by element come from each class's top spells and the resist type in the game file.
- About 90% of healing was overheal, so bigger heals matter less than the numbers suggest.

## Tanks in the same fights (R)
- Warriors took 12% less damage per swing than Shadow Knights (419 fights) and 14% less than Paladins (100 fights). Paladins and Shadow Knights were level (109 fights).
- The gap came from fewer hits landing and more full absorbs. Hits that landed were about the same size. Discs, buffs and gear are mixed in, so this neither proves nor disproves the AC return table.
- Dodge was 0.1 to 0.3% of swings and parry 2 to 3%. About three quarters of ripostes were struck through. That is why Heroic Agi and the defensive half of Heroic Dex were cut.

## Caps, and stats that get nothing
- Accuracy, Avoidance, Combat Effects, Shielding, Strikethrough, Stun Resist, Spell and DoT Shielding, and damage shield mods have come only from heroic stats since May 2016. They grow evenly from 400 to 4,000 of the heroic stat: Accuracy and Avoidance to 300, the 35% mods to 45% (one step at 401, 801 and so on). (D)
- Attack from items: 250 (P, Fanra's live wiki) plus 600 from Enhanced Aggression at rank 60 (G, AA text). A full raid set carries 1,000 or more, so it scores nothing past 850.
- Destructive Fury tops out at rank 50 for magicians on raidloot. (G)
- No points for regen, resists, plain stats, haste, Clairvoyance, Purity, skill damage bonuses or Charisma. Reasons are in `NotScored` in scoring.cs. Purity could not be confirmed.
- Not compared at all yet: weapon damage and delay, shields, pet focuses, bard instruments.

## Melee crits and misses, raid fights Sep 23 to Dec 24, 2026 (R)
- Crit formula, from Galvanize's "Crit Chance Calc" sheet: (bonus/100 + 1) x (45 + first 255 Dex + 0.2 x rest of Dex + 0.2 x heroic Dex) / 89, times 3/5 unless warrior or berserker. About +1 point of crit per 100 heroic Dex and no stop at 4,000. With 5,000 heroic Dex it gives 73% plain and 97% with a ranger's Auspice, which brackets the measured rates.
- Crit rates, and share of 10-second blocks at 99% or more: WAR 97.8% (60%), PAL 87.7% (25%), SHD 90.8% (35%), ROG 98.7% (91%), MNK 92.7% (4%), BER 98.9% (82%), BST 88.1% (5%), BRD 81.8% (2%). Heroic Dex weights were cut to match, most of all for ROG, BER and RNG. PAL and BER are one player, ROG two.
- Misses in fights over 10 billion: WAR, PAL and SHD 4.4%, BRD 3.1%, BST and BER 2.2%, RNG bow 2.1%, ROG 1.8%, MNK 1.7%. In December, fights over 1 billion: 5.6% overall, from 2.5 to 5% before (WAR 10%, BRD 9.7%, MNK 3.7%, BST 4.2%).
- Monsters missed tanks on 22 to 25% of swings.

## Type 18 and 19 augs (special-augs.cs)
- Sets and most picks: Zarax, "Type 18/19 Aug Information". Adjusted for the lore change announced Dec 17, 2026 for the January update.
- Attacker = +6% or +8.5% of accuracy, stacking (G: the live spell text reads "Increases your Accuracy by #1%"; the live developer niente lists it in the to-hit steps, Test forum, Sep 2019). It is the second ATK number, not Offense, so the 850 item cap does not touch it.
- Value of accuracy: on live a hit needs the attacker's roll to beat the defender's, and accuracy raises the attacker's side. (D) If those rolls are even, which is not confirmed, that makes four Attackers about 0.6 to 3% damage (E). Players rate them a must, so the app asks for all four first whatever this says.
- Casting augs: 0.062% of wizard damage per 1,000 listed damage, from Hammer of Magic II 0.36% and Strike of Ice I 0.32%. (L)
- Assaulting augs fire on weapon skills: Hammer of Magic III was 0.014% of a wizard's damage. (L, G)
- Ventral Defense 0.8% or 1.1%, best one only. (P)
- Defense augs raise the AC soft cap by 6 or 8%; Soothing is 3 or 4% healing taken. No points yet.

## Type 3 augs
- List: Zarax, "Suggested Type 3 Augs". 1,553 "Type3 FC" entries in the spell file; none covers a spell above level 125. (G)
- Type 3 augs are not scored.

## Magician recheck (L)
- A Magician's fire total is 146 to 157% with no short buffs, up to about 428% with Conjurer's Synergy and Flames of Power. The 180 to 205 part of the sleeve focus does not show in any block, and the reason is not known. Treat the Magician sleeve focus value as unproven.

## Weak spots
- Logs never show gear or stats. What one point of a stat is worth still comes from formulas and player tests, now scaled to how much room each class really has.
- ATK, mana and Heal Amount are the softest numbers. In the raid table berserker is one player and paladin 8 (Zarax's logs, at the end, add 27 and 37 seen); cleric and druid damage samples are thin.
- fof-augs.tsv: numbers come from the Allakhazam wiki. Steadfast Gem of Mirrored Coins heroic Int is listed as 26 (75 used). Acrobat's and Protector's list uneven Heal Amount and Spell Damage (119 used for both). Comrade's Chalice and the unnamed type 5 were not checked elsewhere. Casting Ice of Unspoken Odds is assumed to share Attacker's stats.
- 1 AC = 10 HP rests on old player advice. A test with known AC would settle it.
- Shield against two weapons could not be told apart in the logs.

## Sources
- Zarax: https://docs.google.com/spreadsheets/d/1kwLn79RtRPGlUNssOPp8weE5RlQHXizX3c7Y1d9iuBw/ and https://docs.google.com/spreadsheets/d/169FrG6VhhkDSNQJHNfCkdf-WIFBXkC7mZT898tkuol4/
- Galvanize: https://docs.google.com/spreadsheets/d/1dyHpsXQl4AWqnPQJ7wOct5KD9RVGgoNWIOaPE8DN_w8/
- https://everquest.allakhazam.com/wiki/eq:Favors_of_Fortune_Augments
- https://everquest.allakhazam.com/story.html?story=36712 (heroic stat change, 2016)
- https://www.redguides.com/community/threads/heroic-stat-mod2-calculation-fix-jul-21-2021.78314/
- https://www.raidloot.com/aa/warrior
- https://github.com/rumstil/eqspellparser (developer notes on nukes, AC, luck, misses)
- https://github.com/kauffman12/eqlogparser
- https://everquest.fanra.info/wiki/Skill_Modifiers_and_Combat_Effects (live caps and proc rules)
- https://www.redguides.com/community/threads/ac-vs-hp.23713/ and https://forums.eqfreelance.net/index.php?topic=458.0 (AC against HP)
- https://www.redguides.com/community/threads/bards-and-procs.90155/ (proc against damage augs, 2024)
- https://everquest.fanra.info/wiki/Heroic_Characters and https://everquest.fanra.info/wiki/Luck
- https://www.redguides.com/community/threads/spell-damage-stat-is-it-even-good.91103/
- https://www.redguides.com/community/threads/best-heroic-stat-for-a-warrior.94562/
- https://www.redguides.com/community/threads/hsta-or-hagi-for-your-tank.89609/
- https://www.redguides.com/community/threads/overall-dexterity-or-only-hdex.92489/

## Weapon augs (Dec 24, 2026)
- Source for names and effects: Allakhazam augment pages for Burning Lands through Favors of Fortune. Sizes: the game's spell file.
- One-handed procs are 2,000 to 4,000 by rank, two-handed 5,000 to 10,000. Magic, fire and ice versions are the same size, so the newest gem wins on weapon damage only.
- No weapon aug on those pages has a life tap. The biggest life tap aug found anywhere is 175 (Teenta's Striking Stone, level 80), which is nothing at 130. Real life taps come on weapons: Vampiric Draw / Vampiric Consumption, returning 71.5% of their damage.
- "Remote Healing" procs heal the target's target for 2,000 to 4,000 (Blessing) or 5,000 to 10,000 (Flood) by rank. When you are tanking that is you; otherwise it is whoever is tanking. That is the closest thing to a survival aug.
- gear-tips.tsv: common gear mistakes to detect, each marked established or opinion.
- Harmonious against Reactive (named by mike's experienced friend, Dec 24): Harmonious Hollow Soulgem carries Sympathetic Remote Healing Flood, Reactive Hollow Soulgem carries Remote Healing Blessing. At every rank in the spell file the Flood heals 2.5 times as much (5,000 to 10,000 against 2,000 to 4,000). Both heal the target's target.
- The Harmonious version needs a damaging spell that costs 10 or more mana, and combat abilities do not count (limits in the spell file). WAR, MNK, ROG and BER have no such spell from level 110 to 130, so it can never fire for them. Bards only have their insults and one summon. PAL, SHD, RNG and BST have them, but in real fights only SHD casts enough; see the live measurements.
- Priests (mike: "priests dont melee"): no weapon aug found fires on heal casts. Every Harmonious one needs a damaging spell, so a priest who only heals gets nothing from its proc. The healing aug is still their main pick and the damage aug the option (main column in primary-augs.tsv).
- Heal-cast procs do exist on priest weapons: Sympathetic Invigorating Hand returns mana (490 at rank XXI) when you cast a heal. It is on the Spiked Mace, Scimitar and Ritual Spear lines. Sympathetic Hand of Holy Wrath (Flanged Mace line) is unclear: the spell file's limit says beneficial spells, its description says damaging ones.
- Checked: no melee stat (Heroic Dex, Heroic Str, Attack) has any weight for CLR, DRU or SHM, and Assaulting augs score 0 for them.

## Fan-server data removed (Dec 24, 2026)
- AC against HP: 1 AC was worth 23 HP for tanks, from a simulation of EQEmu's combat model. Removed. Now 10, from live players' advice in 2011. AC weights are 0.88 (WAR) and 0.83 (PAL, SHD).
- Off-hand proc chance: EQEmu's half rate dropped. Fanra's live wiki says the same thing, so the picks stand.
- One proc per weapon per round: now from Fanra's live wiki and a 2024 player post.
- Two copies of the same proc both firing: now measured in live logs.
- Attacker aug effect: confirmed by the live spell text and a live developer post.
- The four-Attacker damage estimate: the hit steps are now from a live developer post; the even rolls are still an assumption.

## Off hand (Dec 24, 2026)
- Dual wield classes: WAR, MNK, ROG, RNG, BRD, BST. Others get no off-hand pick.
- Fanra's live wiki: every proc rate is doubled in the primary hand, and a weapon can fire only one proc per combat round. Live logs agree: one warrior's two procs ran 2.1 to 1 on two servers, a bard's off hand ran at about 60%. The hand is worked out from the rates, since the log never names it. (P, R)
- Live players in 2024 (RedGuides): a proc aug is slightly better or equal in the main hand, and plain weapon damage clearly wins in the off hand. The gems picked here have the top or next to top weapon damage as well as a proc. (P)
- Two copies of the same proc both fire. (R)
- Not confirmed: whether two copies of the same aug can be worn. Allakhazam's list shows no lore group for these, but its item pages could not be read. The off-hand damage pick is therefore the Unraveling Order gem: same proc size, 1 less weapon damage (25 against 26), and never a clash.

## Convertible augs, and effects that beat stats (Dec 24, 2026)
- Velium Empowered Gem (types 7 and 8, level 115, one worn at a time) converts Freezing, Soothing, Striking and back (item windows from mike; Bonzz's quest page). Best version by class is in convertible-augs.tsv.
- Freezing fires Spike of Ice "as level 19". The unranked procs do 100 + 100 per level of the item's setting, so 2,000, the same as rank I. A second Spike of Ice adds the same again. (G, R)
- Striking is Boon of the Restless: +500 after crits, on instant, no-mana, damaging spells of level 254 or higher. All our recommended damage procs match, weapon-hit and spell-cast. Healing procs don't. (G; not yet seen in logs)
- Soothing fires a party heal of 1,733 when you cast heals. It is the only 7/8 aug found that works on heal casts. (G)
- Wizard value of Freezing is about 200 points (Spike of Ice, measured 0.20%), scaled by ProcScale for the others. A Defender's Gem of Mirrored Coins beats its plain stats by about 70 points for a wizard, so one Freezing is still worth wearing. For a tank the newer gem's HP is worth more than +500 on procs.
- Belts: Boon of the Seeress (+500 to weapon procs, spell effect 286) and Treaded Boon of Potential (+5,000 to damage spells costing 100+ mana, spell effect 462, and a 5,000 heal chance when casting helpful spells). The +5,000 fits the "about 5,000" constant in the solved wizard formula. Not scored yet: worth roughly 0.2% to a wizard. (G, E)

## Live proc measurements (R, Zarax's 41 logs plus mike's, Jan to Dec 2026)
- Harmonious Flood: over 98% of 137,000 procs came within 3 seconds of the caster starting a spell, nearly always a damaging one. 0.25 to 0.53 procs per damaging cast. Songs, disciplines and pure heals don't set it off. Clerics: 14 procs in all logs.
- Reactive Blessing: 4.4 to 7.8 procs per fighting minute by class. 64 to 72% of both heals is overheal. Most go to whoever is being hit.
- Typical non-crit heal: Flood 10,500 to 22,100, Blessing 5,100 to 11,900, by class.
- Damaging spells per fighting minute: BRD 12.6 (songs, which don't count), SHD 10.8, BST 5.0, RNG 1.7, PAL 0.8. Healing per minute, Flood against Blessing: SHD about 53,000 against 26,000 (Flood size scaled 2.5 times from Blessing), BST 43,000 against 67,000, RNG 14,000 against 76,000, PAL under 10,000 against 54,000. So SHD gets Harmonious, and PAL gets Reactive. BST and RNG get no healing aug pick: mike's rule (Dec 24) is damage augs only for both, in both hands. MNK, ROG, BER and BRD follow the same rule by our choice, not yet confirmed by mike.
- Two copies: an enchanter's proc with one copy landed twice in a second about once in 11,800; with two apparent copies in 20 to 30% of the seconds it fired, at twice the rate. The log does not record the aug swap, so "two copies" is read from the pattern.
- Boon of the Restless: a clean 500 step on one warrior's procs. Not seen in any caster, so the bonus on spell-cast procs rests on the spell file only.
- Life taps: Vampiric Draw 4,000 to 7,000 damage with 73 to 93% of the healing wasted; Vampiric Consumption 13,000 to 21,000 with 84 to 92% wasted.
- Hand of Holy Wrath heals (same family as the Soothing gem): 94 to 95% overheal. Heals against damaging spells per casting minute: CLR 16.3 and 0, SHM 6.5 and 2.2, DRU 3.5 and 7.5. So DRU moves to Freezing.

## AC from live logs (R, Dec 24, 2026)
- No log states AC and there are no inventory exports with them, so no exact number is possible.
- A landed monster hit is a flat amount plus 1 to 20 even steps. AC lowers the step rolled.
- Warriors with a shield on against off, same monster and day: each step is 6.82% smaller (a fixed effect, not AC), and the average step falls by about 1.35 (0.4 to 2.3) from about 12.4. 42 of 60 monster-days, about 3,000 shield hits.
- Do not turn that 1.35 into a value per AC. It pools several tanks with different or unknown shields. An attempt gave about 38 HP per AC and a weight of 20 HP, and was withdrawn the same day. On the one tank whose shield could be named, the change was -1.85 with a range of -3.7 to +0.7, so it proves nothing alone.
- Around dated armor: five pieces made on one day moved the average step by -0.06 (-0.25 to +0.22) over 60 days each side. Two other dates were unclear or contradictory.
- Months of upgrades did not visibly move the average step on any tank (within about 0.3).
- Same monster and day, average step against warriors: SHD +0.10 (0.32), PAL +0.26 (0.43), MNK +1.19 (0.91), BRD +1.85 (0.22), BER +3.21 (0.62), BST +3.53 (1.21). Knights roll like warriors.

## Zarax's 41 logs, class check (R, Dec 24, 2026)
- Middle player of each class, every fight once. Melee crit (ranger includes bow): WAR 98% (72 seen), BER 98% (27), MNK 92 (45), RNG 87 (62), ROG 86 (36), SHD 80 (57), BST 78 (67), PAL 76 (37), BRD 71 (104). Lower than the raid table above, which used the best-geared raiders.
- So berserker is no longer resting on one player, and rogue and ranger have more room than two rogues suggested. Heroic Dex went ROG 2.5 to 5.5, RNG 2.5 to 3.5, PAL 5 to 6, and ROG and RNG keep more of it past 4,000. These sizes are my judgement between the two sets. Warriors stay as they were: their crit part was already cut.
- 49 to 51% of crits are lucky in every class, for melee, spells and heals.
- Two small fixed heals changed by the same amount 98% of the time across 30 clerics, which fits Heal Amount being added, not multiplied. The time scaling could not be tested.
- 91 to 93% of priests' healing is overheal.
- Not testable, because logs never show stats: crits per Dexterity, the 850 Attack cap, the Attacker percentage, the bonus per 10 Luck, Ventral Defense.
- Hits after dated upgrades: one player +46% and another +32% in the month after new weapons, a third +7 and +12% after armor, a raid warrior no visible change. Buffs differ between months, so these are not pure gear.

## Aug slot types (Dec 24, 2026)
- `aug-slots.tsv`: types from Allakhazam's expansion augment pages (live items), checked against the three inventory exports. Its source column says listed, screenshot, seen (only the slot it was worn in, so other types may fit too) or inferred.
- Weapon augs are type 4 and 8. The Honed kind goes in one-handers and the Sharpened kind in two-handers. Stat augs with AC or HP are 7 and 8, heroic-only ones 5: that rule matched all 170 augs we could check.
- Acolyte's augs fit 18 and 19, Devotee's only 19.
- Caster staffs and priest two-handed hammers have two type 8 slots, so they hold two weapon augs (Allakhazam's Arcane Staff page, both exports). mike's wizard wears a Reactive and a Harmonious version of the same gem, so different versions can be worn together. `item-aug-slots.tsv` lists the slots our item file dropped.
- Allakhazam lists only one type 8 slot on the two-handed Maul. Dual-wield weapons show one on file; not checked further.

## Attack against Heroic Dex (Dec 24, 2026)
- mike asked why a beastlord swap favored Attack. The app gave Attack full weight for a whole swap whenever the worn total was under 850, so 840 to 940 counted as 100 useful Attack instead of 10. `Scoring.Worth` and `SwapScore` now count only the part under the cap, and do the same for heroic stats at 4,000.
- BST Heroic Dex went 5 to 6 and BRD 5.3 to 5.8. Using the crit formula, 1% more crits is worth more at the typical rate (BST 78%, BRD 71%) than at the best raiders' 88% and 82%. (E)
- No live evidence sets the size of a point of Attack for any class. 2 (BST, BRD) against 3.5 (pure melee) only follows how much of their damage is melee. (E) So `AttackOverDex` rejects a swap that loses Heroic Dex and wins only through Attack.

## Hit points from Heroic Sta, for a Total HP line (Dec 24, 2026)
- 10 HP a point, the same for every class. (D) The developer niente, March 14, 2019, quoted on Fanra's live wiki: HP from normal Stamina by class and level, then percent HP buffs, then flat HP buffs, then "HSTA * 10" last. So percent buffs do not multiply it. We could not open the original post (the forum blocks us) and nobody has checked it at level 130.
- mike reported 16 HP per Heroic Sta on a beastlord (Dec 24, 2026; buffs not stated). (P) The app uses it for every class: Total HP change = item HP + 16 x Heroic Sta. The 10 is the part before normal Stamina. If Heroic Sta also raises normal Stamina, which our sources do not say, there is up to 4 to 5.4 HP more a point before percent buffs: half (the over-255 rule) of the level 130 HP per Stamina in the live file basedata.txt (casters and DRU 8, WAR 10, RNG 10.8, the rest between). Fanra's own guess is 15 to 29 in all, untested.
- The post does not say where item HP goes in, so percent buffs may or may not multiply item HP.
- Past 4,000: heroic stats have had diminishing returns there since June 2021. (D) Whether that cuts the 10 HP is unknown.
- Where the other 6 may come from (E): Heroic Sta also raising normal Stamina, times percent HP buffs. A beastlord gets 8.5 HP per Stamina, halved past 255, so 4.25; with about 41% HP buffs that is 6, plus 10 makes 16. The same buffs would give 15.6 for casters and DRU, 16.0 MNK BER BST SHM, 16.2 CLR BRD, 16.8 PAL SHD ROG, 17.1 WAR, 17.6 RNG. Unbuffed it is 14 to 15.4. Only the beastlord figure is measured, so the app keeps 16 for all.
- Scoring check at 16 HP: tanks 1.33 HP + 1.9 to 3.1 Shielding = 3.2 to 4.4 (weights 3.5 to 3.6); other melee 0.72 to 0.95 (0.8); priests 0.64 HP + 0.4 to 1.25 = 1.0 to 1.9 (1.1); casters 0.37 HP + 0.2 to 0.6 = 0.57 to 1.0 (0.5, a touch low). The lower Shielding ends for priests and casters assume half their damage taken is melee. Weights stay.
- Earlier check at 10 HP: 10 HP is 0.83 of the 3.5 to 3.6 tanks get per Heroic Sta, 0.4 of 1.1 for priests, 0.2 of 0.8 for other melee, 0.23 of 0.5 for casters. The rest is Shielding: 1% per 400 is worth about 1.9 to 3.1 (tanks), 0.75 to 1.25 (priests), 0.4 to 0.6 (others), depending on whether it is taken from all damage or from what is left at 45%. Nothing counts twice, so weights stay.

## Evolving cloak, Cloak of Fortune's Fool (Dec 24, 2026)
- `evolving-items.tsv`: all 15 steps with stats, aug slot types in order and what comes next. Read from EQ Traders' item and quest pages (live items). It writes stats as base (+heroic), the way the game window does; the file holds the heroic part. Game ids of the Tarnished to Lustrous Drained steps are inferred from the run of numbers; the rest were read. The page lists no Luck for the Rusted steps, so that is blank.
- The three things that match mike's exports: ids 174819 and 174823, four aug slots on Tarnished, five on Smudged with type 18 augs in slots 4 and 5.
- Scores with our weights and no augs: Glinting beats every other cloak on file for all 16 classes; Smudged is slightly under the best raid cloak on file (WIZ 1,180 to 1,233), Pristine about level (1,228).
- Not known: what the focuses Fortified Willpower, Fool's Willpower and Fool's Discipline and the effect Jester's Biting Wit do, and how much item experience each step takes. None are scored.
- `evolving-steps.tsv`: the eight cloak quests as short steps, reworded from EQ Traders' guides. Not checked in game.

## Group augs from Favors of Fortune (Dec 24, 2026)
- Allakhazam's Favors of Fortune augment page names 46 group augs: 14 weapon, 20 type 5 and 12 type 7/8. All are on file (`fof-augs.tsv`, `fof-weapon-augs.tsv`). Item numbers run without a gap in both group tiers (178166 to 178178, 178368 to 178380), so no other drop is likely missing.
- The page's "Infinite Perception" is item 178379, which both of mike's exports call Infinite Acuity. Our files now use the game's name.
- Missing a name: item 178378, tier 2, type 5: Heroic Sta 160, Int, Wis, Agi and Cha 75, Str and Dex 49. Missing stats: Lucky Deck (type 5, Vanquisher achievement, which needs raids) and most Unspoken Odds type 18/19 augs, Enhancement included. Required levels are not published.

## All gear, augs and weapons (Dec 24, 2026)
- `all-gear.tsv.gz` (14,805 items) and `all-augs.tsv.gz` (3,200 augs) come from the full live item file that items.sodeq.org offers for download (Dec 24, 2026; mike approved the download). It is read from the live game by players. They hold level 100 and up, plus anything already in the app or in the exports. Summoned and temporary items and rows with broken HP or AC are left out.
- Check against the app's older data: 4,514 of the 4,529 items in both had identical stats, and all 341 shared augs did. The 15 that differ include the power sources, where our data left out the stats they take away.
- Tier (group or raid) is worked out from the aug slots: type 8 means raid, type 4 or 7 means group. Blank when neither is there.
- Expansions up to Shattering of Ro look complete by slot (32 pieces per armor slot in each tier). Favors of Fortune is not: `gear-missing.tsv` lists the weapons, and group and raid jewelry and armor have gaps too. The site is updated by players, so the gaps should shrink.
- Focus names: common ones are translated to the in-game name; focus_internal says what it does. Infernal Revelation is 180 to 205% fire damage on spells to level 135. The evolving cloak's focus is 26% longer helpful buffs (Fortified Willpower to level 135, Fool's Willpower to 140).
- Type 22 is the luck slot in charms.

## Weapon damage (Dec 24, 2026)
- `Scoring.WeaponScore` compares damage divided by delay, weapon aug damage included, times the share of the class's job that comes from swings. (E) The shares are measured (R). That swing damage follows weapon damage one for one is assumed, not tested: logs never show the weapon.
- Live players: ratio is what counts, weapons of one tier have the same ratio, small differences in delay don't matter (RedGuides, 2023). (P)
- 62/38 between hands rests on one bard's proc rates. Rogue main hand counts half ratio, half backstab damage (guess). Ranger bow 0.65 of the job, from 76% bow damage.
- Not valued: procs on weapons, and two-hander against two weapons or against a shield. The warrior test above had 215k damage a second with two weapons and 120k with a shield, taking about 6% more damage.

## Alternate abilities (Dec 24, 2026)
- `aas.tsv` lists each AA that changes a stat, limit, damage, healing or pet, with ranks, value, source and confidence. The server fills in most numbers, so the game files don't have them. The main ones come from mike's AA window screenshots of a level 130 caster (G). Armor of Wisdom and Combat Stability may differ for other classes.
- **The Attack cap was wrong for characters with Hero's Fortitude.** Each of its 122 ranks adds 10 to the Attack that counts from items: 94 ranks show 940 (G). The cap runs from 850 to 2,070. `Scoring.AttackCap` works it out; without a known rank it stays at 850. This replaces "it scores nothing past 850" above.
- HP at max: 90,000 from General Sturdiness (100 ranks), plus 34% of the HP that comes from class, level and Stamina (Natural Durability). On base HP alone that is 1,234 (casters) to 1,545 (warrior). Then 250 from Veteran's Enhancement, up to 3,050 from Hero's Vitality and up to 3,300 from Form of Endurance. Warriors also get at least 1,000 from Sturdiness.
- Mana at max: 50,000 from Mental Stamina (63 ranks, seen on a caster), 250 from Veteran's Enhancement, up to 3,050 from Hero's Vitality and up to 3,800 from Expanding Mind.
- AC at max, in the game's effective AC: 245 from Armor of Wisdom (2,940 base, so 12 base = 1 effective) and about 101 from Hero's Fortitude (78 at rank 94). Which unit Gnoll Reaver's 545, Form of Defense and Prismatic Ward use is unknown.
- An earlier version of this section guessed 13,000 HP for General Sturdiness and 41% for Natural Durability by carrying old ranks forward. Both were wrong, so no unknown rank is extended that way now.
- Soft cap: Combat Stability is +145%. On the level 130 base values in ACMitigation.txt that is 845 to 2,070 (WAR), 812 to 1,989 (PAL, SHD), 734 to 1,798 (CLR) and 676 to 1,656 (cloth), before Physical Enhancement, shields and defense augs. The best level 120 to 130 pieces add up to about 10,000 AC for plate and 6,000 for cloth, before augs. If item AC counts in the same unit as the cap (E), gear is far past it with the AA too, so the AC weights stay.
- Heroic Sta and mike's 16 HP: 10 plus the Stamina part times 1.34 gives BST, MNK, BER and SHM 15.7, casters and DRU 15.4, CLR and BRD 15.9, PAL and SHD 16.4, ROG 16.5, WAR 16.7, RNG 17.2. (E) It needs no HP buffs to come out near 16, so 16 stays for all. These replace the figures in the Total HP section.
- None of the flat amounts change which item is better. The weights were fitted to level 130 raid logs, so they already describe characters with most AAs.
- Buying every AA does not give the Hero's ranks (achievements) or the "Item:" ranks (clicking items).
- Log lines: `You have gained the ability "NAME" at a cost of N ability points.` is rank 1, `You have improved NAME RANK at a cost of N ability points.` is the new rank. A missing line proves nothing. `/outputfile` has no AA option (live game text).
