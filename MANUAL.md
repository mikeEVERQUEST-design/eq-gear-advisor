# EQ Gear Advisor - manual (version 1.2)

EQ Gear Advisor reads your EverQuest inventory export and suggests better gear and augments, for any class.

## Getting started
1. Run the installer, `EQGearAdvisor-Setup`. It puts an **EQ Gear Advisor** icon on your desktop and in the Start menu, and needs no administrator rights. Or take the program zip from the Drive folder, extract it all and run `EQGearAdvisor.exe`. Both are unsigned, so Windows may warn you: choose **More info**, then **Run anyway**.
2. In game, type `/log on` once. This lets the app tell who is logged in.
3. In game, type `/outputfile inventory`. Do it again whenever your gear changes. Putting it on a hotbutton you already use saves typing.
4. If the app can't find your game, click **EverQuest folder...** and pick it.

## The window
- **Character:** pick one, or leave **Follow who's logged in** on. Picking one turns following off.
- **Several accounts:** with two or more games running, each character gets its own window as soon as its log gets a new line. The window stays on that character. If you close one, it comes back after that character has been away for five minutes. Closing the first window closes them all. Each character needs `/log on`.
- **Class:** Auto uses your last `/who` in the log, or works it out from your gear. You can set it yourself.
- **Compare to:** raid tradeskill gear (best, needs a dropped lining) or raid drops.
- **Character sheet:** down the left, your totals for HP, mana, AC, attack, stats with heroics in gold, and resists. It counts worn gear and augs, plus the AAs and trophies you have ticked. It does not count base stats or buffs, so it won't match the game's own window.
- **Item map:** your worn slots. Point at one for a summary, click it for details.
- **Deity emblem:** click it to choose a deity. It only changes the light and symbol, not the advice.
- **Guild:** shows under your name after a `/who` whose line for you includes it. An anonymous line without a guild is ignored. Undivided Faith also gets its logo.
- **With upgrades:** bars at the bottom of the sheet show what the suggested upgrades would add. Point at one for an explanation and what to aim for.
- **Portrait:** shows your class figure. Click it to use your own picture, or to go back.

## Colors
| Color | Meaning |
|---|---|
| Blue (FREE) | Something in your bags or bank is better. The list says where it is. |
| Orange (+percent) | An upgrade to go and get, with its rough gain. |
| Green | Nothing on file scores higher. |
| Gray | Not compared. **NO STATS** means the app has nothing on file for that item. |

## The item window

Click a piece of gear to see it the way the game shows it: flags, size, tribute and levels, every stat with your augs added in (heroic stats in gold), resists, and each aug slot with its number and type. Luck shows as a range, because each drop rolls its own and the inventory file doesn't record it.

Click an effect or focus name to read its full text, and click again to close it. The text is read from `spells_us.txt` and `dbstr_us.txt` in your EverQuest folder.

## The three tabs
- **FREE upgrades:** gear and augs you already own.
- **Upgrades to get:** sorted by gain.
- **Slot details:** stat changes, augs in the item, effects and focus gained or lost.

At the bottom of either list, **Copy your upgrade list** puts both lists on the clipboard so you can paste them anywhere. The **Compare to** choice is remembered.

## Trophies

House and guild hall trophies add stats, but the game saves no file that says which ones you have switched on. Press **Trophies...**, tick them on the **Personal** and **Guild** tabs and press **Save**. Use **Find** to search by name. Their stats are then counted in both modes and in the aug picker, saved for each character.

- You start with 4 house trophy slots and can earn up to 8 through achievements. The guild hall gives up to 4 more.
- A tradeskill trophy worn in the Ammo slot comes from your inventory file, so you don't tick it.
- If you typed your own "Now" numbers in Alycin mode, they stay as typed when you change trophies.

## Alycin mode
Turn on **Alycin mode** above the lists to work toward your own heroic stat numbers. Off, the app works as before.

- The left side shows one row per heroic stat: now, target, the total after swapping augs you own, the total after also getting newer augs, and what you are still short by.
- Type 4000 (or any number) in **Set all to** and press **Apply to all**. Then raise one or two stats in their own rows.
- Every stat is first filled to the number most targets share. A stat that has reached it is not dropped below it. Higher targets get what is left.
- "Now" is counted from your worn gear and augs. If the game's Stats window shows a different (yellow) number, type it in. **Use the app's count** undoes that.
- The right side lists each swap by slot, for type 5, 7 and 8 augs: what to take out, what to put in, and every stat that changes. HP, AC and others can go down to reach a target; losses are red. Taking an aug out safely uses a distiller.
- The app looks for a good set of swaps. It is not proven to be the best possible one.
- Targets are saved for each character.

## Aug picker
Press **Aug picker...** above the lists to open a copy of your gear in its own window and try augs on. Nothing there changes the game or the advice.

- Click a box beside a slot and type any part of an aug's name. Pick from the list with the mouse, or with the arrow keys and Enter. Augs that fit the slot are listed first; others are marked.
- **X** empties a slot. **Back to my gear** starts over.
- The right side shows heroic stats, HP, AC and more: now, with your picks, and the change. It also lists proc and focus effects gained or lost.
- Lore limits are only flagged for the augs the advice uses.
- Totals count worn gear and augs, not AAs, buffs or what a power source does to purity gear.
- The window copies your gear when you open it. Open it again after you change gear.

## Must-have augs
Melee classes want four Attacker augs, and Wizard, Magician, Enchanter and Necromancer want four Casting augs (two type 18, two type 19). Any you're missing are marked **MUST** at the top of the lists. Only finished augs count as owned, not the "Focus of" items they're made from. The app doesn't yet suggest upgrading one you already wear, and priests have no must-have set.

## Weapon augs and tips
If you dual wield, click your Secondary slot too. It shows a damage aug for that hand, and, for classes that use one, a healing aug you can pair with the damage aug in your main hand. Warriors also see the pairing for tanking. It never suggests two copies of one aug.

Click your Primary slot for the best DPS aug for your class. Where the app can't tell whether your weapon is one- or two-handed, it shows both. Two copies of the same proc both fire in full, and your main hand fires procs about twice as often as your off hand. Beastlords, rangers, monks, rogues, berserkers and bards get damage augs only. For other classes it also names the best healing aug, which players call a life tap: it heals whoever your target is attacking, so you when you tank. For Druids and Shamans the healing aug is listed first; both augs need a damaging spell to fire, so they do nothing while you only heal. Clerics are told that no weapon aug proc helps a cleric who only heals.

**TIP** entries at the top of Upgrades to get point out things like a shield on a caster or an empty slot. Click one to see why.

**CONVERT** entries under FREE upgrades are augs you already own that have a version better suited to your class. Where it says to check for a Convert button, that conversion isn't confirmed.

## How items are scored
Each upgrade shows about how much better you would be at your class's job: damage, healing or surviving. `+0.96%` is a little under one percent. These are rough numbers, good for putting upgrades in order. Very small gains are about the same and are not listed, except an aug for an empty slot. Green stats go up and red ones go down. Total HP is item HP plus about 16 for each point of Heroic Sta. Mana, endurance, Charisma and Clairvoyance are not shown.

| Classes | Counts most |
|---|---|
| Warrior, Paladin, Shadow Knight | Heroic Dex, Sta and Agi, AC, HP |
| Monk, Rogue, Berserker, Ranger, Beastlord, Bard | Heroic Dex, Attack, Luck |
| Cleric, Druid, Shaman | Heal Amount, Heroic Wis, Heroic Sta |
| Wizard, Magician, Enchanter, Necromancer | Spell Damage, damage focus, Luck |

- **Measured and estimated:** each class's damage or healing mix and crit rates come from real fights (all 16 classes). What one point of a stat is worth is still an estimate.
- **Focus:** where the app can put a number on a damage focus change, it counts it. Otherwise it flags the change for you to check in game.
- **Caps:** Attack from gear and augs counts for nothing at 850 or more. A heroic stat counts a quarter as much once your worn gear and augs give 4,000.
- **Stats with no score:** regen, haste, resists, the plain (not heroic) stats, Charisma, Clairvoyance, Purity and the small skill bonuses. Raid gear is past their caps, or they make too little difference or couldn't be confirmed.
- **Luck** varies from drop to drop, so the middle of the range is used.
- Point at a stat bar for what the stat does and any number worth aiming for.

## Evolving cloak
If you wear a Cloak of Fortune's Fool, "Upgrades to get" shows the next step, and clicking your Back slot shows how to get it, with a link to the full guide. The app can't see quest progress or item experience. Quest steps and cloak stats come from EQ Traders and are not checked in game.

## AAs
Click "AAs / MAX AA" at the top right. The game has no command that saves AAs to a file: ranks you buy while `/log on` is running are read from your log, and for older ones you open the Alternate Advancement window in game and type them in. Ranks found in your character's log are filled in and marked "from log"; type any that are missing, or leave a box empty if you don't know it. MAX AA sets every AA you can buy to its top rank. It does not set the Hero's ranks (achievements), account-age or item-click ranks. Flat AA amounts don't change which item is better, except through the Attack cap.

## Cloak achievements
Type `/outputfile achievements` in game. The app then shows which of the 7 expansion achievements you have and what the next cloak quest still needs. A hotbutton with `/outputfile inventory` on one line and `/outputfile achievements` on the next does both.

## What it can't do
- Some newer weapons have no damage on file, so they are not ranked for melee classes. Procs are shown but not scored.
- A weapon is only compared with its own kind: a two-hander is never weighed against two one-handers.
- Items with no stats on file aren't compared.
- The upgrade bars leave out augs.
- Check that a suggested aug fits before you move it.

## New versions

When the app starts it checks the download folder. If there is a newer version it asks **Download and install it now?** Say **Yes** and it downloads, checks that the download is signed by us, replaces the program and restarts. Say **No** and it asks again next time. Your settings are kept.

Keep the app in a folder you can write to, such as your Desktop or Documents. If it can't replace itself, it offers to open the download page.

## Checking for new items

The app does this by itself each time it starts, in the background. The button shows **Items updated** when something came in. Press it any time to check again and see the list.
Press **Check item updates** at the top to compare the app's item data with the current list at items.sodeq.org. It downloads about 8 MB and tells you which items and augs are new and which have changed stats.

- Changed stats are used in your advice right away and are remembered for next time.
- A new item counts once you wear it or own it. The list doesn't say where items drop, so new items are not suggested as upgrades to get.
- "New" means added to that list after this version's data was taken, at level 100 or higher.
- Proc, focus and effect notes written for existing items stay as they are.
- The check at startup stays quiet if there is no internet or nothing has changed.

## Safety and privacy
It reads your inventory exports, logs, item pictures and the spell text files (`spells_us.txt`, `dbstr_us.txt`), and checks whether `eqgame` is running. It does not read the game's memory, send keys or clicks, change game files. It connects to the internet in two cases: each time it starts, to ask the app's Google Drive folder whether there is a newer version and items.sodeq.org whether its item list has changed (downloading the list if it has), and when you press **Check item updates**. Nothing about you or your characters is sent. Daybreak has not approved it.

A dated copy of each inventory export is kept in the `history` folder there, made while the app is open. Delete it whenever you like.

Settings, portraits and deity picks are saved in `%APPDATA%\EQGearAdvisor`.

## Credits

- Trophy names and values: Fanra's EverQuest Wiki, with items.sodeq.org for Temple Torchery and Mortal's Ethereal Wonder.
Aug sets and suggestions: Zarax ([Type 18/19 aug sheet](https://docs.google.com/spreadsheets/d/1kwLn79RtRPGlUNssOPp8weE5RlQHXizX3c7Y1d9iuBw/), [Type 3 aug sheet](https://docs.google.com/spreadsheets/d/169FrG6VhhkDSNQJHNfCkdf-WIFBXkC7mZT898tkuol4/)). Crit formula: Galvanize ([crit chance sheet](https://docs.google.com/spreadsheets/d/1dyHpsXQl4AWqnPQJ7wOct5KD9RVGgoNWIOaPE8DN_w8/)). Favors of Fortune augs: Allakhazam wiki.
Item stats: items.sodeq.org, and EQ Resource via github.com/Neclub/Armor-Stats. Title lettering: Cinzel font (see the license file).
