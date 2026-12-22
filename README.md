<p align="center">
  <img src="docs/images/banner.svg" alt="Elden Ring Debug Tool Revamped" width="100%">
</p>

<p align="center">
  <img alt="Game version 1.17.x" src="https://img.shields.io/badge/game-1.17.x-C9A961?style=flat-square&labelColor=14120E">
  <img alt="Shadow of the Erdtree supported" src="https://img.shields.io/badge/Shadow_of_the_Erdtree-supported-C9A961?style=flat-square&labelColor=14120E">
  <img alt="Windows x64" src="https://img.shields.io/badge/platform-Windows_x64-C9A961?style=flat-square&labelColor=14120E">
  <a href="LICENSE"><img alt="License: GPL-3.0" src="https://img.shields.io/badge/license-GPL--3.0-C9A961?style=flat-square&labelColor=14120E"></a>
</p>

<p align="center">
  A reworked fork of <a href="https://github.com/Nordgaren/Elden-Ring-Debug-Tool">Nordgaren's Elden Ring Debug Tool</a>, the tool for testing and debugging mods.<br>
  Brought up to date for game version 1.17 and Shadow of the Erdtree, with a new look, inventory editing and a long list of fixes.
</p>

<p align="center">
  <img src="docs/images/inventory.png" alt="The Inventory panel: creating items on the left, the carried items and the storage box on the right" width="820">
</p>

> [!WARNING]
> **Offline use only.** Back up your saves before using the tool, and restore the backups before going online. Skipping ahead in the game (for example warping to a grace before you could have reached it) can get you banned. Easy Anti-Cheat has to be off, for example with [Luke Yui's Offline Launcher](https://www.nexusmods.com/eldenring/mods/98).

<p align="center"><img src="docs/images/divider.svg" alt="" width="420"></p>

## What's new in Revamped

| | |
|---|---|
| **A new look** | Dark panels, gold lines and serif type in every panel, menu, tooltip and dialog. Vitals, status build-up and stance are shown as bars. Drawn entirely in XAML with fonts that come with Windows. |
| **Game 1.17 and the DLC** | Offsets and param definitions updated for game version 1.17.x (regulation 1.17.3). Shadow of the Erdtree items sit in the normal item categories, and missing items and tens of thousands of param row names were added. |
| **Inventory editing** | Change the quantity of a stack or delete items, for carried items and the storage box, through the game's own inventory functions. |
| **Rune editor** | Give, take or set runes from the Player panel by the game's own rules: its limits, its count of all runes gained, and an undo. It checks the game's rune routine first and stays off if an update has changed it. |
| **Travel to bosses** | A Bosses panel lists the 71 bosses the game itself ranks as a great enemy, a legend, a demigod or a god, in the order of progress through the game, and travels to the last site of grace before each one, or, with a button of its own, to the Stake of Marika at the boss for the 19 bosses that have one. It shows where you land, how far that is from the boss, and which bosses the character has defeated. |
| **Unlock everything** | One press gives the character one of every item a player can get, fully upgraded, unlocks the sites of grace, the map and the gestures, and sets max runes. Quest items and story graces are left out unless you tick **Everything**, the saves are backed up first, and pressing again only gives what is missing. |
| **Hotkeys that stay** | Bindings are saved between sessions, and keys are only taken from Windows while the game has the focus. |
| **Sturdier** | An error no longer closes the tool: it is shown once and logged next to the exe. Plus fixes for the param editor, grace lists, locks, item creation, settings and more. |

The full list is in the [change log](CHANGELOG.md).

> [!NOTE]
> So far Revamped has been tested outside the game: the interface under Wine, the inventory functions against a stand-in process laid out like the game's inventory, the rune editor against the game's own rune routine running in that stand-in, the boss travel against the game's own list of graces there, the travel to a Stake of Marika against the game's own warp routine in an emulator, and the Unlock panel against a stand-in item routine with the game's own item tables. Reports from real play are welcome.

## Panels

| Panel | What it does |
|---|---|
| **Params** | Browse and edit every param the game has loaded, row by row. Save a param to the game's `capture/param` folder, or reset it to how it was when the tool read it. |
| **Player** | Name, HP, FP and stamina with locks, character and team type, status build-up, stance and the current animation. Runes held, with Give, Take, Set and Undo. |
| **Inventory** | Create any item, with infusion, Ash of War, upgrade level and quantity, one at a time or many at once. List what you carry or what is in the storage box, change quantities and delete items. |
| **Target** | The same information for the enemy you are locked on to, with locks. |
| **Grace** | Warp to any site of grace, set your last grace, and unlock or lock graces one by one, per area or all at once. |
| **Bosses** | Travel to the last site of grace before any of the game's 71 major bosses, listed in the order of progress through the game. Shows the grace, the distance from it to the boss, what to do where the way is more than a walk, and which bosses are defeated. A boss that has a Stake of Marika has a Stake button as well, which travels to the stake. |
| **Unlock** | Give one of every item, fully upgraded, and unlock the sites of grace, the map and the gestures, with max runes. Each part can be ticked off. Backs the saves up first and lists what it leaves out and why. |
| **Gestures** | Unlock or lock gestures. |
| **HotKey** | Bind a single key to a command: save or reset a param, open the param capture folder, create the selected item, warp to your last grace, and the debug toggles. |
| **Debug** | Open the map during combat, force the weather. |
| **Settings** | Startup warning, spawning items that cannot be traded, editing inventory counts, hiding Shadow of the Erdtree graces, load timeout. |
| **Misc** | Set, clear or check any event flag by its ID. |

Panels can be docked side by side, stacked as tabs, or hidden and shown again from the **Panels** menu.

<table>
  <tr>
    <td width="50%"><img src="docs/images/player.png" alt="The Player panel with vitals, locks, status build-up, stance and the rune editor"></td>
    <td width="50%"><img src="docs/images/hotkeys.png" alt="The HotKey panel with commands grouped by panel and their keys"></td>
  </tr>
  <tr>
    <td align="center"><sub>Player: vitals with locks, status build-up, stance and runes</sub></td>
    <td align="center"><sub>HotKey: one key per command, saved between sessions</sub></td>
  </tr>
</table>

<sub>The screenshots were taken with no game running, so the values are empty.</sub>

<p align="center">
  <img src="docs/images/bosses.png" alt="The Bosses panel: bosses in the order of progress, grouped by area, each with the site of grace it lands at, its rank and a Travel button" width="820">
</p>
<p align="center"><sub>Bosses: one Travel button per boss. Taken with a stand-in for the game that has four bosses marked as defeated.</sub></p>

<p align="center">
  <img src="docs/images/unlock.png" alt="The Unlock panel: tick boxes for the item groups and for graces, map, gestures and runes, the Unlock button, and the result of a run" width="820">
</p>
<p align="center"><sub>Unlock: after a run against the stand-in, with the game's own item lists.</sub></p>

<p align="center"><img src="docs/images/divider.svg" alt="" width="420"></p>

## Getting started

1. Download the latest build from **[Releases](../../releases)** and extract it into a folder of its own. Keep the `Resources` folder next to the exe.
2. Start Elden Ring with Easy Anti-Cheat off, and load a character.
3. Start `Elden Ring Debug Tool.exe`. The status bar shows when it has found the game and the character. If it does not find the game, run it as administrator.
4. To create items, open **Inventory**, pick a category (or tick **All categories**), search, select an item and press **Create**.

**Requirements:** Windows x64 and the Visual C++ 2013 x64 redistributable ([Microsoft's download page](https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist)), which the built-in assembler needs. The .NET runtime is included in the exe.

**Deleting items** asks first and cannot be undone. Unarmed and the empty armor pieces cannot be deleted, because the game needs them. Have your character loaded and no menu open, and back up your save before the first use.

**Editing runes** keeps to what the game does itself. Runes stay between 0 and 999,999,999. Runes you give are added to the character's count of all runes ever gained, as runes gained in play are; runes you take are not, as with runes spent. **Undo** takes back the last change until the next loading screen. Before it writes anything, the editor compares the game's rune routine byte for byte with the one it was written for; after a game update that changes it, the buttons stay off. As a precaution, change runes before you open the level up screen or a shop, not while it is open.

**Travelling to a boss** uses the game's own travel between sites of grace, as the Grace panel does. You land at the last grace before the boss, not in the boss room, and the line under the boss's name says which grace that is and how far it is from the boss. 19 of the bosses have a Stake of Marika at their arena. Those have a second button, **Stake**, which takes you to the stake instead, to the spot where the game puts you when you revive there, and a second line with the stake's distance from the boss. That travel is the warp the game's own event scripts use, without the travel animation, and it leaves the last grace before the boss as your last grace. The stakes of the two Ancestor Spirits and of Astel stand past the remains or the coffin that lead to the boss, so landing there skips them. The list holds every boss whose defeat the game marks with "Great Enemy Felled", "Legend Felled", "Demigod Felled" or "God Slain". The bosses are listed in the order of progress through the game, by the scaling the game itself gives the enemies of each place: the base game first, then Shadow of the Erdtree, each ending where its story ends. Travel takes you to places your character may not have reached yet, which skips parts of the game and can break questlines, so do not use it during a boss fight or on a character you mean to take online.

**Unlocking everything** changes the save for good once the game autosaves, so use it on a character you will not take online. The panel first copies the saves in `%APPDATA%\EldenRing` to a dated folder in `Save backups` next to the exe; to undo a run, quit the game and copy those files back. Weapons and shields come at +25 (somber weapons +10) with their standard affinity, spirit ashes at +10, and consumables and materials up to the most you can carry. Levelling up is left to the game: the panel sets 999,999,999 runes and gives the Golden Seeds, Sacred Tears and Scadutree Fragments, which you spend at a site of grace. It leaves out items that move an NPC's quest along, cut content, unused second IDs of items it gives, and the Ashen Capital and Fractured Marika graces; the **Not given** list under the result names each one and why. A full run with Shadow of the Erdtree gives about 2,600 different items. Key items, maps and spells come first and armor last. If the inventory fills up, the game puts the rest in the storage box ("When the inventory is full, put the rest in the storage box", ticked by default), and the inventory keeps about ten free slots for quest items. Items the storage box does not take, such as notes and crystal tears, wait for room; the result names them. With the box unticked, the run stops, says what is still to give, and gives the rest after you move items to the storage box and press **Unlock** again.

**Everything**, off by default, also gives what the panel normally leaves out: quest items, cut content (with the tool's hidden cut-content lists), unused second IDs, multiplayer-only items, the Unpowered Great Runes, untradeable items whatever the setting, and every flask at every level, full. It also unlocks the Ashen Capital and Fractured Marika graces. A warning shows while it is ticked: quest items can move NPC quests on or break them, travelling to a story grace early can break the Royal Capital, and online, holding items no player can get can get the account flagged. Two kinds of item stay out. The empty form of a flask is left out because the game swaps a flask between its full and empty forms itself. A flask the character already has is not given a second time, in either form. Seamless Coop's own items stay out too: they are the mod's, not the game's. With Shadow of the Erdtree, Everything gives about 160 more items.

**Seamless Co-op items:** in `Resources/ItemCategories.txt`, remove the `//` in front of the Seamless Coop line and restart the tool. An **Inventory** category named "Seamless Coop" then lists the mod's items.

**Overhaul mods:** resource folders that extend the tool for overhauls, such as the [Convergence](https://www.nexusmods.com/eldenring/mods/3521) expansion by [Oravex02](https://www.nexusmods.com/eldenring/users/140263078).

## Building

```
git clone --recursive https://github.com/EnchiladaBoy/Elden-Ring-Debug-Tool.git
cd Elden-Ring-Debug-Tool
dotnet publish src/Elden-Ring-Debug-Tool-WPF/Elden-Ring-Debug-Tool-WPF.csproj -c Release /p:PublishProfile=FolderProfile
```

The output is a single self-contained exe in `src/Elden-Ring-Debug-Tool-WPF/bin/Publish/win-x64`. GitHub Actions builds the same thing on every push once Actions are turned on for the repository ([`build.yml`](.github/workflows/build.yml)).

<details>
<summary>Notes for contributors</summary>

* Erd-Tools, the hook library, lives in `src/Erd-Tools` as part of this repository, because Revamped changes it too. PropertyHook and SoulsFormats are submodules. Later changes to the original Erd-Tools can be merged with `git subtree pull --prefix=src/Erd-Tools https://github.com/Nordgaren/Erd-Tools.git main`.
* The PropertyHook submodule targets .NET Framework 4.6.1, whose targeting pack current Visual Studio and GitHub's Windows runners no longer install. `src/Erd-Tools/src/Directory.Build.props` takes its reference assemblies from NuGet instead, without changing the submodule.
* Building on Linux works with the .NET SDK and `-p:EnableWindowsTargeting=true`.
* The assembly stubs in `src/Erd-Tools/src/Erd-Tools/Assembly` are assembled at run time. The assembler drops instructions from a listing that has comments and Unix line endings, so the tool strips comments and normalises line endings first (`ErdHook.PrepareAsm`). A checkout with either kind of line ending works.
* The update check reads this repository's releases. Tag releases with the version number, for example `0.8.6.6`.

</details>

## Advanced usage
* For a param to load there has to be both a def in `Resources/Params/Defs` and a definition in on of the files in `Resources/Params/Pointers`  
* The format for pointer is `Offset:Name`. You can organize these files however you want. They will all be opened, read, split and added to the Param list, if there is a corresponding def. If the param has a shared def, you can optionally format like so `Offset:Name:ParamDefName` and the tool will look for the correct paramdef.  
* Can add names to a file with the same name as the param in `Resources/Params/Names` to add row names. Default name will just be the Row ID.  
* After saving params, you can decrypt your regulation.bin by dragging and dropping it over the debug tools exe. Rename the param to have the correct capitalization, unpack the regulation.bin with Yabber and replace the one with the saved param and then re-pack the regulation.bin with [Yabber](https://github.com/JKAnderson/Yabber/releases). You can re-encrypt the regulation file, as well, but it is unnecessary.

## Credits

**[Nordgaren](https://github.com/Nordgaren)** wrote the Elden Ring Debug Tool and Erd-Tools. Revamped builds on that work, and every feature not listed under "What's new" is theirs.

### Libraries
[ErdTools](https://github.com/Nordgaren/Erd-Tools) by Me, which uses:  
 * [SoulsFormats](https://github.com/JKAnderson/SoulsFormats) by [TKGP](https://github.com/JKAnderson/)  
 * My fork of [Property Hook](https://github.com/Nordgaren/PropertyHook) by [TKGP](https://github.com/JKAnderson/)  

[Octokit](https://github.com/octokit/octokit.net) by [Octokit](https://github.com/octokit) team

[GlobalHotkeys](https://github.com/mrousavy/Hotkeys) by [Marc Rousavy](https://github.com/mrousavy)  

[SettingsProviders](https://github.com/Bluegrams/SettingsProviders) By [Bluegrams](https://github.com/Bluegrams/)

### Thank you (from the original README)  
**[TKGP](https://github.com/JKAnderson/)** Author of [DS Gadget](https://github.com/JKAnderson/DS-Gadget) [Property Hook](https://github.com/JKAnderson/PropertyHook) and [SoulsFormats](https://github.com/JKAnderson/SoulsFormats)  
**[vawser](https://github.com/vawser/)** Author of [Yapped Rune Bear](https://github.com/vawser/Yapped-Rune-Bear) and curator of knowledge.  
**Pav** Author of one of the CE Tables I used to find pointers and offsets, as well as provided the pointer list  
**[inuNorii](https://github.com/inunorii)** Creator of The Grand Archives table, which I also used for this, and one of the admins at TGA Discord.  
**[FrankvdStam](https://github.com/FrankvdStam)** Helped with the build action, MVVM stuff and general troubleshooting.  
**[King Borehaha](https://github.com/kingborehaha/DS-Gadget-Local-Loader)** Who's local loading system has worked really well for a lot of things, including this project  
**[jamesq7](https://github.com/kh0nsu)** For helping figure out the cheat for enabling the map during combat and his rewrite of Wulfs Target script
**[wulf2k](https://github.com/Wulf2k)** Original author of the target script and various other contributions

## License

[GPL-3.0](LICENSE), like the original.

<sub>Elden Ring is a trademark of Bandai Namco Entertainment and FromSoftware. This fan-made tool is not affiliated with or endorsed by them.</sub>
