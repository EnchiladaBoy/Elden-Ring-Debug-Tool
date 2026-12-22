# Change log

## Elden Ring Debug Tool Revamped

Changes made in this fork, newest first.

### 0.8.8.6
* Bosses panel: the travel to a Stake of Marika is a button of its own. Each of the 19 bosses that have a stake has a **Stake** button next to Travel, and a line under the grace's that gives the stake's distance from the boss, with the stake's note where it has one. Travel goes to the grace for every boss, as before 0.8.8.5.  

* The "Land at the Stake of Marika" tick box of 0.8.8.5 and its setting are gone, and with them the "No Stake of Marika" lines: a boss without a stake has no Stake button. A boss's own note, about the way from the grace, is always shown.  

* The wait after a travel holds for both buttons. If the tool does not find the game's warp routine in the running game, the Stake buttons are off and their tooltip says why.  

How this was tested: as 0.8.8.5, outside the game. Nothing changed in what the tool asks of the game. The panel was drawn off screen again, and the checks of the list, of the stub and of the game's warp routine in the emulator were run again.  

### 0.8.8.5
* Bosses panel: **Land at the Stake of Marika**, off by default and kept in the settings. With it ticked, Travel takes you to the Stake of Marika of the boss's arena instead of the last site of grace before the boss: to the spot where the game puts a player who revives at that stake.  

* 19 of the 71 bosses have a stake: Flying Dragon Agheel, Dragonkin Soldier of Nokstella, Royal Knight Loretta, Ancestor Spirit, the Dragonkin Soldiers of Siofra River and the Lake of Rot, Starscourge Radahn, Regal Ancestor Spirit, Valiant Gargoyles, Elemer of the Briar, Godefroy the Grafted, the Magma Wyrm of Mt. Gelmir, Godfrey's golden shade, Astel, Mohg, Lord of Blood, Sir Gideon Ofnir, Metyr, Jori and Ancient Dragon Senessax. For the others the line under the boss says "No Stake of Marika" and Travel goes to the grace as before. Typing "stake" in the search box lists the bosses that have one.  

* The line under a boss gives the distance from where the stake puts you to the boss, and a stake has its own note where there is something to know. Three stakes stand inside the boss's own map, past what normally leads there: the remains for the two Ancestor Spirits and the coffin for Astel. Landing at them skips that.  

* Which stake belongs to a boss is read from the game's maps (`Models/Boss/Bosses.txt`, the lines that start with `+ stake`). A boss has a stake if it stands within the stake's distance or inside its area, which is the game's own test for offering a stake after a death. Jori's is the one exception, picked by hand: the stake stands 74 m from the boss, but the maps give it neither a distance nor an area, so the game may not offer it after a death.  

* The travel is not the one between graces. The tool calls the routine the game's own event scripts warp the player with, with the stake's map and the point the game keeps for that stake. There is no travel animation. Afterwards the tool sets the character's last grace to the last one before the boss, as the travel to the grace leaves it.  

* If the tool does not find that routine in the running game, the checkbox is greyed out and Travel goes to the graces.  

How this was tested: not in the game. The stakes, their areas and the points the game keeps for them were read from the map files of the installed game (exe 2.7.2.0), and the tool's list was compared with them: 19 stakes, each with its point in the map its ID names, and no other arrival point of that ID in any map. The tool's reading of an entity ID as a map was compared with the game's own routine for 470 IDs. The new stub was assembled by the tool's assembler and run in an emulator, together with the game's warp routine from the exe, against a made-up GameMan: the routine stored the stake's map, the point to arrive at and the request to warp, and returned. How the game finds that point once the map is loaded was read from its code, not run. The panel was drawn off screen with both settings.  

### 0.8.8.4
* Unlock panel: **Everything**, off by default, with a warning that shows while it is ticked. It also gives what the panel normally leaves out: quest items, cut content (and the tool's hidden cut-content lists, `Items/CutContent`), unused second IDs, multiplayer-only items, the Unpowered Great Runes, and untradeable items whatever the "Spawn untradeable items" setting. It also gives every flask at every level, full, and unlocks the story sites of grace (Ashen Capital, Fractured Marika).  

* Flasks: the empty forms are left out, as the game swaps a flask between its full and empty forms itself, and so is a flask the character already has, in either form; the character's own flask is not touched. Seamless Coop's own items stay out, listed as the mod's. With Shadow of the Erdtree, Everything gives about 160 more items than a normal run.  

* The warning names the risks: quest items can move NPC quests on or break them; how the game deals with several flasks of a kind is untested; online, holding items no player can get can get the account flagged; travelling to a story grace early can break the Royal Capital. It adds a line when "Back up my saves first" is off.  

* `Models/Unlock/Placement.txt` now covers the flasks (the storage box does not take them).  

### 0.8.8.3
* Unlock panel: "When the inventory is full, put the rest in the storage box", ticked by default. When the inventory reaches its limit, the panel fills the last free slots with weapons and armor and gives the rest, which the game puts in the storage box. At the end it gives those weapons and armor a second time, to the box, and removes their copies from the inventory, so the inventory keeps its free slots: the game needs them for quest items the box does not take, such as the Volcano Manor letters and the Cross Map.  

* The first batch meant for the storage box is checked. If nothing arrived there, the panel takes back what it put in the last free slots and stops, saying so.  

* Items the storage box does not take (notes, cookbooks, crystal tears, pots and the like) wait for room in the inventory; the result names them. Goods kept in the key-item list are given while that list has room. The run stops before the storage box is full. The result says how many items went to the box. `Models/Unlock/Placement.txt`, made from the game's params, lists the goods kept in the key-item list and the items the box does not take.  

### 0.8.8.2
* Fixed in the Unlock panel: spells were missing after a run. The spells were the last group given, so when the inventory filled up the run stopped before them; in a test where about 400 inventory slots were taken by things the panel does not give (other affinities, second copies), the run ran out with 144 items to go, all of them spells. The panel now gives key items, maps, spells, talismans, spirit ashes, Ashes of War, consumables and materials, weapons, and armor last, so what waits for room is armor, the largest group and one that goes in the storage box. All 213 spells the game gives are in the list.  

* When a run stops with the inventory nearly full, the result now says what is still to give, such as "Still to give: 144 pieces of armor".  

* Fixed in the Unlock panel: the "Not given" list put 57 items under "cut content", and many of them are obtainable.
  * The Sword Lance, which Enia trades for the Remembrance of the Wild Boar Rider, and the Lands Between Rune, a starting keepsake, were left out. The list of item sources did not read shop entries that sell a weapon with a set Ash of War (the remembrance trade) or the keepsakes. Both are given now; no other item lacked a source.  
  * 22 entries are a second ID that carries the name of an item the panel gives: the shops sell Note: Hidden Cave as 8700 and only show the name of 8750, and four cookbooks have an unused copy. They are now listed as "Second ID of an item that is given".  
  * The rest have a reason that says what is known: the game's own text marks the name [ERROR] (19, such as the Brave's set and Deathsbane Jerky), only NPCs wear it (the Ragged set), multiplayer only (the Phantom fingers and Phantom Great Rune), or nothing in the game gives it (Keep Wall Key, Erdtree Prayerbook, Erdtree Codex).  

### 0.8.8.1
* Fixed in the Unlock panel: during a run the game could say "Unable to acquire About Sorceries and Incantations. This would exceed the maximum able to be held in inventory and storage". The game's own event scripts give each tutorial note ("About ...") when its tutorial first comes up, and the items of a run bring tutorials up (a staff or seal brings up the one on sorceries), so the note came twice and the game refused the second.  

* The panel now sets the flag with which those scripts mark a note as given just before it gives the note, and gives the notes before every other item, so the scripts do not give them again. It also sets that flag for notes the character already has, which repairs characters unlocked with 0.8.8.0. The flags of the 47 notes are read from the game's event scripts (`Models/Unlock/NoteFlags.txt`).  

* Before each call of the game's item routine the panel reads the inventory and the storage box again and leaves out a single item the character has by then, in case the game gave it during the run. Such items count as "already there".  

* Eleven tutorial notes were wrongly left out as cut content, among them About Materials, About Pouches and About Roundtable Hold. The game gives them through event scripts that take the item as a parameter, which the list of item sources did not read. They are given now.  

* Reading what the character holds no longer looks up the item names, which keeps the extra check quick.  

### 0.8.8.0
Unlock everything:

* A new Unlock panel gives the loaded character one of everything a player can get and unlocks the world, in one press. Each part has its own tick box: weapons and shields, armor, talismans, sorceries and incantations, Ashes of War, spirit ashes, consumables and materials, key items with cookbooks and notes, sites of grace, the map, gestures and max runes.  

* Weapons and shields come fully upgraded (+25, or +10 for somber weapons) with their standard affinity, and spirit ashes at +10. Consumables, materials and ammunition are topped up to the most a character can carry, which includes the Golden Seeds, Sacred Tears, Scadutree Fragments and Revered Spirit Ash to level the flasks and blessings at a site of grace. Stats are not changed: runes are set to 999,999,999 by the rune editor's rules, for levelling up in the game.  

* Only what is missing is given. An item counts as held if it is carried or in the storage box, at any upgrade or affinity, so pressing Unlock again gives nothing twice.  

* Giving a map fragment, cookbook, whetblade or similar item also sets the game flag that the item sets when it is picked up, so the map shows, recipes appear and affinities unlock. A Memory Stone or Talisman Pouch sets the flags of every copy in the world.  

* Left out, each with its reason in a "Not given" list: items that move an NPC's quest along, unpowered Great Runes, items no drop, shop or event of this game version gives (cut content), the flasks (upgraded at a site of grace), the Ashen Capital and Fractured Marika sites of grace, which only story progress should unlock, Shadow of the Erdtree items, graces and gestures when the game does not have the DLC, and items other players cannot give you when "Spawn untradeable items" is off.  

* Before anything changes, the panel copies the saves in `%APPDATA%\EldenRing` to a dated folder in `Save backups` next to the exe. If the copy fails, nothing is changed.  

* Items are given ten at a time, with a progress bar and Cancel. The run stops cleanly when the inventory is nearly full, says how many items are left, and gives the rest after items have been moved to the storage box.  

* `GoodsEvents.txt`: the pickup flags of Shadow of the Erdtree's map fragments, its 45 cookbooks, the Spectral Steed Regalia and the Recusant Finger were added, and the flags of Perfumer's Cookbook [1] and [2] and of Fevor's Cookbook [2] and [3] were corrected. Creating these items in the Inventory panel sets the right flags as well.  

* Creating many items at once in the Inventory panel goes through the same routine as the Unlock panel, ten items per call of the game's item routine as before.  

### 0.8.7.0
* Magma Wyrm (Gael Tunnel) lands at the Gael Tunnel grace at the front entrance. The rear entrance's grace is closer, but its door only opens once the tunnel has been cleared from the front, so the boss could not be reached from there.  

* The boss list's builder reads the real position of entrance graces from the map files, which the check of the other dungeon bosses' graces now uses too.  

* The GitHub Actions build works again. It had failed since the move to `windows-latest`, whose image has no .NET Framework 4.6.1 targeting pack for the PropertyHook submodule; the reference assemblies now come from NuGet.  

### 0.8.6.9
* The Bosses panel lists the bosses in the order of progress through the game instead of by region: the base game first, ending with the Elden Beast, then Shadow of the Erdtree, ending with Promised Consort Radahn.  

* The order is the game's own measure: the scaling it gives the enemies of each place. Areas are sorted by the average scaling of their bosses, and the bosses of an area from the lowest scaling up, equal scaling by the runes they give. The Ashen Capital and Enir-Ilim, where each story ends, close their part.  

* Areas that the game scales apart are listed apart: Moonlight Altar, Dragonbarrow, Mt. Gelmir, Nokron, Mohgwyn Palace, Lake of Rot, the Consecrated Snowfield, and in the DLC the Cerulean Coast, Jagged Peak, the Abyssal Woods, the Ancient Ruins of Rauh and Enir-Ilim.  

### 0.8.6.8
Travel to bosses:

* A new Bosses panel lists the 71 bosses the game ranks highest: every boss whose defeat shows "Great Enemy Felled", "Legend Felled", "Demigod Felled" or "God Slain". 51 are in the base game and 20 in Shadow of the Erdtree.  

* Travel goes to the last site of grace before the boss, with the game's own travel between graces. It does not land at a grace that stands in a boss room, except where the list says so.  

* Each boss shows the grace it lands at and the straight-line distance from there to the boss, with a note where the way is more than a walk: a waygate, a coffin, a questline.  

* Bosses the loaded character has defeated are marked and can be hidden. The search box takes a boss, a region, a rank, a site of grace or an area.  

* The list is built from the game's own files: the banner each boss shows, its defeat flag and where it stands. The bosses of Shadow of the Erdtree are listed only when the game lists the DLC's graces.  

### 0.8.6.7
Rune editor:

* The Player panel shows the runes held and all runes ever gained, and has Give, Take and Set for the runes held.  

* It follows the game's own rune routine. Runes stay between 0 and 999,999,999. Runes given are added to the count of all runes ever gained, as runes gained in play are. Runes taken are not, as with runes spent.  

* Undo takes back the last change, the count of all runes ever gained included. It is there until the next loading screen, and only while it can be exact: runes that were given must still be there.  

* The editor compares the game's rune routine byte for byte with the one it was written for before it writes anything. If a game update changes the routine, the editor stays off and says so.  

* It refuses to write when the game holds a rune count the game could not have produced, and when the runes change while it is reading them.  

### 0.8.6.6
* The update check looks at this fork's releases instead of the original's.  

* Erd-Tools is part of this repository instead of a submodule, so the fork builds from one clone.  

### 0.8.6.5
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

* Assembly stubs lost instructions in a build made from a checkout with Unix line endings (see the notes for contributors in the README).  

How this was tested: built on Linux and run under Wine. Every panel was opened; hotkey binding, saving and reloading were clicked through. The inventory buttons were run against a stand-in process laid out like the game's inventory, which checked that the right game function is called with the right arguments for carried and stored items (54 checks). None of it has been run in the game itself.  

### 0.8.6.4
* Inventory tab: Set Quantity and Delete Selected.  

### 0.8.6.3
* Updated AoBs, offsets, param definitions and row names for game version 1.17.x (regulation 1.17.3).  

* Shadow of the Erdtree items are in the normal item categories, and items missing from the lists were added.

## Original releases

Releases of the original tool by [Nordgaren](https://github.com/Nordgaren/Elden-Ring-Debug-Tool), as listed in its README.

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
