# Elden-Ring-Debug-Tool
A tool for testing and debugging mods in Elden Ring  

## About this fork
This is a fork of [Nordgaren's Elden Ring Debug Tool](https://github.com/Nordgaren/Elden-Ring-Debug-Tool). It adds, on top of the original:

* Support for game version 1.17.x (eldenring.exe 2.7.2.0, regulation 1.17.3), with Shadow of the Erdtree items in the normal item categories
* Deleting items and changing quantities in the Inventory panel, for carried items and the storage box
* A new dark and gold look for the whole tool
* A round of bug fixes, listed in the change log below

The fork is based on the original's `main` branch without its unfinished live-param and Face Data work, which did not build. The hook library, [Erd-Tools](https://github.com/Nordgaren/Erd-Tools), is part of this repository in `src/Erd-Tools` (merged with its history) instead of a submodule, because the fork changes it too. PropertyHook and SoulsFormats are still submodules, so clone with `--recursive`. Later Erd-Tools changes from the original can be merged with `git subtree pull --prefix=src/Erd-Tools https://github.com/Nordgaren/Erd-Tools.git main`.

Everything below this section is the original README, updated where the fork changed something.
 
# WARNING  
Backup your saves before using this tool, and restore the backups before going online. Using this tool to skip around the game (for example going to the madness grace before talking to melina or killing margit) will cause you to get banned!  

Disable EAC to use this tool. You will need to use something like [Luke Yui's Offline Launcher](https://www.nexusmods.com/eldenring/mods/98).

## Requirements 
* [.NET 6 Desktop Runtime x64](https://download.visualstudio.microsoft.com/download/pr/f13d7b5c-608f-432b-b7ec-8fe84f4030a1/5e06998f9ce23c620b9d6bac2dae6c1d/windowsdesktop-runtime-6.0.4-win-x64.exe)  
* [.Net Framework 4.6.1]( https://www.microsoft.com/en-us/download/details.aspx?id=48130)
* [Visual C++ Redistributable x64 Packages for Visual Studio 2013](https://www.microsoft.com/en-gb/download/details.aspx?id=40784)

## How To Use 
* Launch Elden Ring and get on one of your characters
* Launch Elden Ring Debug Tool.  
* Go to "Settings" and select "Spawn Untradeable"  
* Go to "Inventory" tab. You can select a category and search for the item that way, or you can check "All categories" by the search bar and search for the item that way.  
* Select an item in the listbox and hit create on the item you want to spawn. The "Ash" combobox will only be avaiable on weapons that can equip ashes.  
* If the tool doesn't connect, you may have to run it as administrator before it can see the Elden Ring process.  
* The right half of the "Inventory" tab lists what you carry. "Storage Box" switches the list to the chest at a site of grace. Select a row to change its quantity (goods and ammunition) or select one or more rows and press "Delete Selected". Deleting asks first and cannot be undone. Have your character loaded and no menu open.  
* In the "HotKey" tab, click a box in the Hotkey column and press a key to bind it; Escape removes it. Hotkeys are saved, and only taken from Windows while the game has the focus and a character is loaded.  
* **SEAMLESS COOP ITEM CATEGORY**: Inside the Elden Ring Debug Tool folder is a Resources folder. In `Resources/ItemCategories.txt` and remove the two slashes from start of `//0x40000000 false Items/Goods/SeamlessCoop.txt Seamless Coop` (line 10). This will load the Seamless Coop items the next time the debug tool is started.  
* After re-launching the program,iIn the "Inventory" tab, there will now be a category called "Seamless Coop". This will give you a selection of the four items added by the Seamless Coop mod. Click the item you wish to create and hit the "Create" button.

## Mod Resource Folders.
These are resource folders that expand the tool to work with overhauls, like Convergence.
* [Convergence](https://www.nexusmods.com/eldenring/mods/3521) expansion by [Oravex02](https://www.nexusmods.com/eldenring/users/140263078)

## Known Issues  
* The fork's changes were tested outside the game (see the change log). Back up your save before using the inventory buttons for the first time.  
* The tool looks for updates in this fork's releases. Until a release is published here, the status bar says "Could not check for updates".  
* `.github/workflows/build.yml` was moved to current GitHub runners and actions. GitHub Actions are off by default in a fork: turn them on in the Actions tab for it to build on every push.  

## Installing  
* Extract contents of zip archive to it's own folder. You may have to run as admin if Elden Ring Debug Tool crashes  

## Building
Clone with `git clone --recursive` (or run `git submodule update --init` after cloning). To publish final output, run this command in the `Elden-Ring-Debug-Tool\` directory
```
dotnet publish '.\src\Elden-Ring-Debug-Tool-WPF\Elden-Ring-Debug-Tool-WPF.csproj' -c Release /p:PublishProfile=FolderProfile
```

Building on Linux works with the .NET SDK and `-p:EnableWindowsTargeting=true`, except for the `net461` PropertyHook project, which needs the .NET Framework reference assemblies.

The assembly stubs in `src/Erd-Tools/src/Erd-Tools/Assembly` are assembled at run time. The assembler loses instructions when a listing has comments and Unix line endings, so the tool strips comments and normalises line endings before it assembles one (`ErdHook.PrepareAsm`). A checkout with either kind of line ending gives the same result.

## Advanced Usage
* For a param to load there has to be both a def in `Resources/Params/Defs` and a definition in on of the files in `Resources/Params/Pointers`  
* The format for pointer is `Offset:Name`. You can organize these files however you want. They will all be opened, read, split and added to the Param list, if there is a corresponding def. If the param has a shared def, you can optionally format like so `Offset:Name:ParamDefName` and the tool will look for the correct paramdef.  
* Can add names to a file with the same name as the param in `Resources/Params/Names` to add row names. Default name will just be the Row ID.  
* After saving params, you can decrypt your regulation.bin by dragging and dropping it over the debug tools exe. Rename the param to have the correct capitalization, unpack the regulation.bin with Yabber and replace the one with the saved param and then re-pack the regulation.bin with [Yabber](https://github.com/JKAnderson/Yabber/releases). You can re-encrypt the regulation file, as well, but it is unnecessary.  

## Libraries
[ErdTools](https://github.com/Nordgaren/Erd-Tools) by Me, which uses:  
 * [SoulsFormats](https://github.com/JKAnderson/SoulsFormats) by [TKGP](https://github.com/JKAnderson/)  
 * My fork of [Property Hook](https://github.com/Nordgaren/PropertyHook) by [TKGP](https://github.com/JKAnderson/)  

[Octokit](https://github.com/octokit/octokit.net) by [Octokit](https://github.com/octokit) team

[GlobalHotkeys](https://github.com/mrousavy/Hotkeys) by [Marc Rousavy](https://github.com/mrousavy)  

[SettingsProviders](https://github.com/Bluegrams/SettingsProviders) By [Bluegrams](https://github.com/Bluegrams/)

## Thank You  
**[TKGP](https://github.com/JKAnderson/)** Author of [DS Gadget](https://github.com/JKAnderson/DS-Gadget) [Property Hook](https://github.com/JKAnderson/PropertyHook) and [SoulsFormats](https://github.com/JKAnderson/SoulsFormats)  
**[vawser](https://github.com/vawser/)** Author of [Yapped Rune Bear](https://github.com/vawser/Yapped-Rune-Bear) and curator of knowledge.  
**Pav** Author of one of the CE Tables I used to find pointers and offsets, as well as provided the pointer list  
**[inuNorii](https://github.com/inunorii)** Creator of The Grand Archives table, which I also used for this, and one of the admins at TGA Discord.  
**[FrankvdStam](https://github.com/FrankvdStam)** Helped with the build action, MVVM stuff and general troubleshooting.  
**[King Borehaha](https://github.com/kingborehaha/DS-Gadget-Local-Loader)** Who's local loading system has worked really well for a lot of things, including this project  
**[jamesq7](https://github.com/kh0nsu)** For helping figure out the cheat for enabling the map during combat and his rewrite of Wulfs Target script
**[wulf2k](https://github.com/Wulf2k)** Original author of the target script and various other contributions  

# Change Log 
### Fork 0.8.6.6
* The update check looks at this fork's releases instead of the original's.  

* Erd-Tools is part of this repository instead of a submodule, so the fork builds from one clone.  

### Fork 0.8.6.5
New look:

* Dark panels with gold lines and serif type for every panel, the window frame, menus, dock tabs, tooltips and message windows. It is drawn in XAML with fonts that come with Windows; nothing is taken from the game's files.  

* Player and Target panels show HP, FP, stamina, status build-up and stance as bars, and are greyed out while there is no character or no target.  

* The panels in the "Panels" menu have their names, and every list has a search box that says what it searches.  

Inventory:

* Change the quantity of a stack, and delete items, for carried items and for the storage box. Both go through the game's own inventory functions. Unarmed and the empty armor pieces cannot be deleted.  

Fixes:

* Hotkeys are saved between sessions.  

* Hotkeys were kept from every other program for as long as the tool ran. They are now released when the game loses the focus, unloads the character or closes.  

* Binding Backspace, Delete or F10 to a hotkey crashed the tool or did nothing; unbinding a key and pressing it afterwards crashed it. Typing in a hotkey box no longer crashes. A hotkey is a single key: keys pressed with Alt, Ctrl, Shift or Windows are left to Windows (Alt+Tab, Alt+F4).  

* The "Gib Item" hotkey did nothing.  

* An error in one button or value no longer closes the tool. It is written to `log-<date>.txt` next to the exe and shown once. Errors in the update loop were silently swallowed and are logged now, and one panel failing no longer stops the others from updating.  

* If the tool attached to the game but could not read it (for example after a game patch), it closed without a word. It now says what went wrong.  

* Closing the game left the last character's values on screen with the locks still on, and locks carried over to the next character loaded. Player locks now stay through load screens and are cleared when the game closes or another character is loaded. Locking a value with no character loaded crashed; locks now refuse to turn on without a character or target.  

* If the game was closed while the tool was still reading it, the tool could act as if a game were running.  

* Starting the game a second time while the tool was open filled the grace list twice and could crash. An empty search in the grace lists crashed when a button was pressed.  

* "Warp to last grace" passed the wrong ID.  

* Param editor: bit fields in the second to fourth byte of a field changed the wrong bit, and changing any bit zeroed the byte after it in the tool's copy. Fields that are part of a 16 or 32 bit number showed and wrote wrong values. Wide strings were cut in half.  

* "Reset Param" wrote back the edited values instead of the original ones, so it did nothing.  

* Creating several items at once ignored the quantity. With "Restrict" off the quantity box allowed 2147483647.  

* Stamina of a target could not be set.  

* The load timeout setting was not used. Settings are saved when they change, and the settings file and log are kept next to the exe whatever folder the tool is started from. Logs older than a week are removed.  

* The update check compares versions correctly when a release has a three part number, and no longer shows a message box when GitHub cannot be reached.  

* Assembly stubs lost instructions in a build made from a checkout with Unix line endings (see Building).  

How this was tested: built on Linux and run under Wine. Every panel was opened; hotkey binding, saving and reloading were clicked through. The inventory buttons were run against a stand-in process laid out like the game's inventory, which checked that the right game function is called with the right arguments for carried and stored items (54 checks). None of it has been run in the game itself.  

### Fork 0.8.6.4
* Inventory tab: Set Quantity and Delete Selected.  

### Fork 0.8.6.3
* Updated AoBs, offsets, param definitions and row names for game version 1.17.x (regulation 1.17.3).  

* Shadow of the Erdtree items are in the normal item categories, and items missing from the lists were added.  

### Beta 0.8.6.2
* Added Gestures tab  

* Fixed support for Japanese users  

### Beta 0.8.6.1
* Re-added limgrave graces  

### Beta 0.8.6.0
* Updated to work with Elden Ring DLC.  

* Added DLC Items and Graces. Item event flags are not working yet for DLC items, sorry (this includes maps).  

* Fixed Debug Tool hooking the wrong program.  

* Added DLC Params as blank params. Needs updating.  

* Event flags and more bug fixes coming soon.  

### Beta 0.8.5.3
* Updated BuddyParam thanks to Philiquaz

### Beta 0.8.5.2
* Updated AoBs and Offsets for 1.08  

* Possible fix for GUI freeze when forcing weather.  

### Beta 0.8.5.1
* Added update for ERR items.  

* Fixed bug with strings not being pulled from resources if there is no string in memory for Param rows.  

### Beta 0.8.5
* Updated paramdefs for AtkParam, SpEffect, GameSystemCommonParam, and SwordArtsParam + added FinalDamageRateParam  

* Fixed bug with max value and spawning multiple items  

* Fixed PlayerIns not reloading correctly and added lock to Chr and Team type.    

### Beta 0.8.4.1
* Un-oofed the version number

* Un-oofed the ERR magic.txt file

### Beta 0.8.4  
* Updated to 1.07

* Added current animation to Player and Target tab.  

* Params read strings from memory, if they are available.  

* Reloading the game now refreshes the param view, so old params/values aren't still present in the list 

* Cleaned up program icon thanks to Rayan  

* Target tab should now no longer miss any enemies when targeting them  

* Changed enemy handle to a long integer, and display it as hex  

* Can now lock target before acquiring one, and it will lock on  

* Fixed a bug where the grace view would freeze when locking/unlocking all graces.  

* Added ERR items to Resources as optional. You can access them by uncommenting them in the `Resources/ItemCategories.txt` file  

### Beta 0.8.3

* un-oofed SiteOfGrace xml  

### Beta 0.8.2

* Added inventory counts to the Inventory page.  

* Spawn Untradeable is now enabled by default. Be careful spawning in cut content (hidden in ItemCategories.txt) and using it online in vanilla. Still useful to turn off for mass a item gibs.  

### Beta 0.8.1

* Player panel with some info (Mainly the same as target). A compelete redesign of target and Player panel is coming soon!  

* Misc tab where you can set and unset event flags by ID.   

* Grace management tab where you can manage the graces that are open, set your last grace and warp to any grace.  

* Multi Item Spawning enabled.  

* Support for computers who's language setup couldn't find the Elden Ring process.  

* Item Gib now responds correctly and only gives you a message box if you haven't gotten the item before.  

* Bug fixes who's patch notes got deleted by clumsyness.  

### Beta 0.8

* Continued re-coloring things.  

* Added each tab as it's own dockable pane that can be stacked like regular tabs, or put side by side. They can also be showns and hidden.  

* Fields now all have proper increment/decrement controls.  

* Fields that are multi-bit wide now work, for instance Bullet -> FollowType is now a 3 bit wide number, with a max of 7, instead of just a checkbox.  

* Fixed null values showing as 0  

* Fixed tooltips disappearing when user has scalled UI in Windows settings   (.Net 6 Update may be required)  

### Beta 0.7.2

* Fixed a glitch with the inventory not updating properly  

* Beautified the inventory datagrid  

### Beta 0.7.1

* Fixed missing tooltips  

* Added translated paramdefs

### Beta 0.7

* Fixed weather cheat and added some labels  

* Added some info to the enemy tab  

* Made the hotkeys easier to make and added a system to reference parameters in other tabs  

* Hotkeys don't save at the moment. Currently looking into the options with the new upcoing dock system  

* Everything should load up much faster and the window shouldn't freeze while loading  

* Can now lock target as well as lock some stats on the target    

* Can double click on any of the labels in the enemy panel to copy the label to your clipboard. 

### Beta 0.6.1

* Fixed a bug where some enemies didn't show up in target.  

* Fixed a bug where double clicking in the Inventory datagrid would cause the tool to crash.  

### Beta 0.6

* Added target debug tab. Work in progress, but gives some basic information. 

* Fixed item list. Should be no more duplicates and the categories should make sense.  

* Fixed ash of war selection not updating infusion.  

### Beta 0.5.3

* Fixed field search not working (whoops)

### Beta 0.5.2

* Added new events to items that are spawned, but don't give you the event attached to them (I.E. Maps)  

* Enable opening map in Combat in new Cheats tab.

* Updated for patch 1.04  

### Beta 0.5.1

* Fixed item Max Upgrade so it now looks at originEquipWep  

### Beta 0.5  

* Inventory tab has been added, major thanks to [inuNorii](https://github.com/inunorii)

* Can now give yourself any item in the game, and add items to the list via the Resources/Items files and the Rsources/ERItemCategories.txt file.      

* Items are BY DEFAULT limited to only items that can be shared in multiplayer. You can turn this off with the checkbox in the panel next to the Give panel.  

* Panel on the right shows items currently in player inventory.  

* Added settings to local folder and added settings tab.  

* Added hotkeys tab in new settings tab.  

* Added a warning when the app starts up.  

### Beta 0.4   

* Can now save params using the games built-in function thanks to Pav! Params save to `ELDEN RING/capture/param`.  

* Added drag and drop functionality to decrypt and re-encrypt regulation.bin to the exe.  

* Can reset params back to how they were when the tool loaded.  

### Beta 0.3.1  

* Fixed crash some users were experiencing and added global exception handler  

### Beta 0.3  

* Temporarily Reverted UI Changes  


### Beta 0.2  

* Reads ALL params, now.  

* Row Search  

* Field Search  

* UI Update  

* Optimized Field loading/saving fields of rows that are already loaded  

### Beta 0.1  

* Reads most params. Can edit them, too.  
