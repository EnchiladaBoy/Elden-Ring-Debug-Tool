using Erd_Tools.Models.Items;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using static Erd_Tools.Models.Item;

namespace Erd_Tools.Models.Unlock
{
    /// <summary>The groups of the Unlock panel that give items.</summary>
    public enum UnlockGroup
    {
        Weapons,
        Armor,
        Talismans,
        Magic,
        AshesOfWar,
        SpiritAshes,
        Consumables,
        KeyItems,
        Map,
    }

    /// <summary>What to unlock.</summary>
    public class UnlockOptions
    {
        public HashSet<UnlockGroup> Groups { get; init; } = new(Enum.GetValues<UnlockGroup>());

        /// <summary>True if the loaded game has Shadow of the Erdtree.</summary>
        public bool HasDlc { get; init; }

        /// <summary>The tool's "Spawn untradeable items" setting.</summary>
        public bool IncludeUntradeable { get; init; } = true;

        /// <summary>
        /// The panel's "Everything": also what is normally left out. Quest items, cut content, second IDs,
        /// multiplayer-only items and untradeable items whatever the setting, the flasks, and the cut-content lists
        /// (<see cref="ItemCategory.Hidden"/>). Still out: what the loaded game does not have, the empty form of a
        /// flask, and the Seamless Coop mod's own items.
        /// </summary>
        public bool Everything { get; init; }
    }

    /// <summary>An item the character has, in the inventory or the storage box.</summary>
    public readonly record struct HeldItem(Category Category, int ItemId, int Quantity, bool InStorage);

    /// <summary>An item the plan leaves out, and why.</summary>
    public record LeftOutItem(string Name, string Reason);

    /// <summary>
    /// The items the Unlock panel gives, worked out from the tool's item lists, what the character already has and
    /// the options. Nothing in here touches the game.
    /// </summary>
    public class UnlockPlan
    {
        /// <summary>
        /// The order the groups are given in. When the inventory fills up the run stops, so the items a player wants
        /// most come first and the two biggest groups, weapons and armor, last: they are what is left to give when
        /// the inventory is full, and they go in the storage box.
        /// </summary>
        public static readonly IReadOnlyList<UnlockGroup> GiveOrder = new[]
        {
            UnlockGroup.KeyItems, UnlockGroup.Map, UnlockGroup.Magic, UnlockGroup.Talismans, UnlockGroup.SpiritAshes,
            UnlockGroup.AshesOfWar, UnlockGroup.Consumables, UnlockGroup.Weapons, UnlockGroup.Armor,
        };

        /// <summary>
        /// The items to give: first the goods with flags of their own (<see cref="UnlockData.ExtraFlags"/>), so that
        /// a tutorial note is in place before an item of the run can bring up its tutorial, then the rest group by
        /// group in <see cref="GiveOrder"/>.
        /// </summary>
        public List<ItemSpawnInfo> Items { get; } = new();

        /// <summary>The group each item of <see cref="Items"/> is in.</summary>
        public List<UnlockGroup> ItemGroups { get; } = new();

        /// <summary>Items left out, with the reason.</summary>
        public List<LeftOutItem> LeftOut { get; } = new();

        /// <summary>Items of the chosen groups the character already has (stacks: already full).</summary>
        public int AlreadyHeld { get; private set; }

        public const string ReasonNoDlc = "Shadow of the Erdtree is not installed";
        public const string ReasonUntradeable = "Untradeable: turn on \"Spawn untradeable items\" in Settings to include it";
        public const string ReasonNotInGame = "Not in the loaded game's data";
        public const string ReasonFlask = "Flask: upgrade the flasks at a site of grace with Golden Seeds and Sacred Tears";
        public const string ReasonFlaskEmpty = "Empty flask: the game turns a flask into it when the flask is used up, and back when it refills";
        public const string ReasonFlaskHeld = "Flask: the character has this flask, full or empty; a second form of it is not given";
        public const string ReasonSeamless = "An item of the Seamless Coop mod, not of the game";

        private static readonly Regex AshLevelRx = new(@"\s*\+\s*\d+$", RegexOptions.CultureInvariant);

        /// <summary>
        /// The group of a list of the tool (a line of ItemCategories.txt), by its name. Null for a list the panel
        /// does not use.
        /// </summary>
        public static UnlockGroup? GroupOf(ItemCategory category) => category.Name switch
        {
            "Melee Weapons" or "Ranged Weapons" or "Shields" or "Spell Tools" or "Ammo" => UnlockGroup.Weapons,
            "Armor" or "Cut Content Armor" => UnlockGroup.Armor,
            "Talismans" or "Cut Content Talismans" => UnlockGroup.Talismans,
            "Magic" => UnlockGroup.Magic,
            "Gems" => UnlockGroup.AshesOfWar,
            "Ashes" => UnlockGroup.SpiritAshes,
            "Consumables" or "Crafting Materials" or "Upgrade Materials" or "Tools" or "Crystal Tears" => UnlockGroup.Consumables,
            "Key Items" or "Cookbooks" or "Notes and Paintings" or "Merchant Items" => UnlockGroup.KeyItems,
            _ => null,
        };

        /// <summary>The maps of the world: they have a group of their own.</summary>
        public static bool IsMap(Item item) =>
            item.ItemCategory == Category.Goods && item.ID is >= 8600 and < 8650 or >= 2008600 and < 2008650;

        /// <summary>Arrows and bolts: weapons that stack.</summary>
        public static bool IsAmmo(Item item) => item.ItemCategory == Category.Weapons && IsAmmoId(item.ID);

        private static bool IsAmmoId(int id) => id is >= 50000000 and < 54000000;

        /// <summary>The number of a weapon without its upgrade level and affinity.</summary>
        public static int WeaponBase(int id) => id / 10000 * 10000;

        /// <summary>
        /// What an item is held as: weapons by their base number, at any upgrade or affinity; anything else by its
        /// number.
        /// </summary>
        public static (Category, int) HeldKey(Category category, int id) =>
            (category, category == Category.Weapons ? WeaponBase(id) : id);

        /// <summary>True if the item is given as a stack topped up to the limit, not as a single item.</summary>
        public static bool Stacks(ItemSpawnInfo item) =>
            item.Category == Category.Goods ? item.MaxQuantity > 1 : item.Category == Category.Weapons && IsAmmoId(item.ID);

        /// <summary>
        /// Works out the plan.
        /// </summary>
        /// <param name="categories">The tool's item lists (ItemCategory.All), with the game's data read into them.</param>
        /// <param name="held">What the character has, in the inventory and the storage box.</param>
        /// <param name="exists">True if the loaded game has the item.</param>
        public static UnlockPlan Build(IEnumerable<ItemCategory> categories, IEnumerable<HeldItem> held, UnlockOptions options,
            UnlockData data, Func<Item, bool> exists)
        {
            UnlockPlan plan = new();

            // What is held: weapons by their base number, any upgrade or affinity; everything else by its number.
            // Stacks count only what is carried, the storage box holds the rest of a stack.
            HashSet<(Category, int)> owned = new();
            Dictionary<(Category, int), int> carried = new();
            foreach (HeldItem h in held)
            {
                owned.Add(HeldKey(h.Category, h.ItemId));
                if (h.InStorage) continue;

                carried.TryGetValue((h.Category, h.ItemId), out int quantity);
                carried[(h.Category, h.ItemId)] = quantity + h.Quantity;
            }

            HashSet<(Category, int)> seen = new();
            foreach (ItemCategory category in categories)
            {
                UnlockGroup? listGroup = GroupOf(category);
                if (category.Name == "Flasks")
                {
                    if (!options.Groups.Contains(UnlockGroup.Consumables)) continue;
                    if (options.Everything) plan.AddFlasks(category, owned, options, data, exists, seen);
                    else foreach (Item item in category.Items) plan.LeftOut.Add(new LeftOutItem(item.Name, ReasonFlask));
                    continue;
                }

                if (category.Name == "Seamless Coop")
                {
                    if (options.Everything && options.Groups.Contains(UnlockGroup.KeyItems))
                        foreach (Item item in category.Items) plan.LeftOut.Add(new LeftOutItem(item.Name, ReasonSeamless));
                    continue;
                }

                // Gestures are unlocked as gestures; any other list (cut content, Seamless Coop) is not used
                if (listGroup == null) continue;

                if (listGroup == UnlockGroup.SpiritAshes)
                {
                    if (options.Groups.Contains(UnlockGroup.SpiritAshes))
                        plan.AddSpiritAshes(category, owned, options, data, exists, seen);
                    continue;
                }

                foreach (Item item in category.Items)
                {
                    if (item.ID < 0 || !seen.Add((item.ItemCategory, item.ID))) continue;

                    UnlockGroup group = IsMap(item) ? UnlockGroup.Map : listGroup.Value;
                    if (!options.Groups.Contains(group)) continue;

                    string? reason = plan.LeaveOutReason(item, options, data, exists);
                    if (reason != null)
                    {
                        plan.LeftOut.Add(new LeftOutItem(item.Name, reason));
                        continue;
                    }

                    plan.AddItem(item, group, owned, carried);
                }
            }

            plan.PutInGiveOrder(data);
            return plan;
        }

        /// <summary>
        /// How many items of each group are left to give once the first <paramref name="handled"/> items are dealt
        /// with, in the order they come.
        /// </summary>
        public List<(UnlockGroup Group, int Count)> Remaining(int handled) =>
            Remaining(Enumerable.Range(handled, Math.Max(Items.Count - handled, 0)));

        /// <summary>How many of these items (positions in <see cref="Items"/>) each group has, in give order.</summary>
        public List<(UnlockGroup Group, int Count)> Remaining(IEnumerable<int> positions) =>
            positions.Select(i => ItemGroups[i]).GroupBy(g => g).OrderBy(g => Array.IndexOf((UnlockGroup[])GiveOrder, g.Key))
                .Select(g => (g.Key, g.Count())).ToList();

        /// <summary>
        /// Moves the goods with flags of their own to the front, then sorts the rest by <see cref="GiveOrder"/>,
        /// keeping the order of the lists within a group.
        /// </summary>
        private void PutInGiveOrder(UnlockData data)
        {
            List<(ItemSpawnInfo Item, UnlockGroup Group)> all = Items.Zip(ItemGroups).ToList();
            List<(ItemSpawnInfo Item, UnlockGroup Group)> ordered = all
                .OrderBy(x => x.Item.Category == Category.Goods && data.ExtraFlags.ContainsKey(x.Item.ID) ? 0 : 1)
                .ThenBy(x => Array.IndexOf((UnlockGroup[])GiveOrder, x.Group))
                .ToList();

            Items.Clear();
            ItemGroups.Clear();
            foreach ((ItemSpawnInfo item, UnlockGroup group) in ordered)
                Add(item, group);
        }

        private string? LeaveOutReason(Item item, UnlockOptions options, UnlockData data, Func<Item, bool> exists)
        {
            if (!options.Everything && data.ExcludedItems.TryGetValue((item.ItemCategory, item.ID), out UnlockData.Exclusion? exclusion))
                return exclusion.Reason;

            if (!options.HasDlc && data.DlcItems.Contains((item.ItemCategory, item.ID)))
                return ReasonNoDlc;

            if (!exists(item))
                return ReasonNotInGame;

            if (!options.Everything && !options.IncludeUntradeable && !item.CanAquireFromOtherPlayers)
                return ReasonUntradeable;

            return null;
        }

        private void AddItem(Item item, UnlockGroup group, HashSet<(Category, int)> owned, Dictionary<(Category, int), int> carried)
        {
            int max = Math.Max(1, (int)item.MaxQuantity);
            bool stacks = item.ItemCategory == Category.Goods ? max > 1 : IsAmmo(item);

            if (!stacks)
            {
                if (owned.Contains(HeldKey(item.ItemCategory, item.ID)))
                {
                    AlreadyHeld++;
                    return;
                }

                int upgrade = item is Weapon weapon && !IsAmmo(item) ? weapon.MaxUpgrade : 0;
                Add(new ItemSpawnInfo(item.ID, item.ItemCategory, 1, max, 0, upgrade, -1, item.EventID), group);
                return;
            }

            carried.TryGetValue((item.ItemCategory, item.ID), out int quantity);
            if (quantity >= max)
            {
                AlreadyHeld++;
                return;
            }

            // A pickup flag is only for the first one
            int eventId = owned.Contains((item.ItemCategory, item.ID)) ? -1 : item.EventID;
            Add(new ItemSpawnInfo(item.ID, item.ItemCategory, max - quantity, max, 0, 0, -1, eventId), group);
        }

        /// <summary>
        /// "Everything": each flask at each level, full, as many as the game lets one hold. The empty forms are
        /// left out, and so is a flask the character has in either form: the game swaps a flask between its two
        /// forms itself, so the character never holds both.
        /// </summary>
        private void AddFlasks(ItemCategory category, HashSet<(Category, int)> owned, UnlockOptions options, UnlockData data,
            Func<Item, bool> exists, HashSet<(Category, int)> seen)
        {
            foreach (IGrouping<string, Item> flask in category.Items.Where(i => i.ID >= 0 && seen.Add((i.ItemCategory, i.ID)))
                         .GroupBy(i => i.Name.Replace(" (Empty)", "")))
            {
                List<Item> forms = flask.ToList();
                bool held = forms.Any(i => owned.Contains((i.ItemCategory, i.ID)));
                foreach (Item item in forms)
                {
                    bool empty = item.Name.EndsWith("(Empty)");
                    if (held && owned.Contains((item.ItemCategory, item.ID))) { AlreadyHeld++; continue; }

                    string? reason = held ? ReasonFlaskHeld : empty ? ReasonFlaskEmpty : LeaveOutReason(item, options, data, exists);
                    if (reason != null)
                    {
                        LeftOut.Add(new LeftOutItem(item.Name, reason));
                        continue;
                    }

                    int max = Math.Max(1, (int)item.MaxQuantity);
                    Add(new ItemSpawnInfo(item.ID, item.ItemCategory, max, max, 0, 0, -1, item.EventID), UnlockGroup.Consumables);
                }
            }
        }

        /// <summary>
        /// One of each spirit ash, at the highest level the list has. Any level of an ash counts as having it.
        /// </summary>
        private void AddSpiritAshes(ItemCategory category, HashSet<(Category, int)> owned, UnlockOptions options, UnlockData data,
            Func<Item, bool> exists, HashSet<(Category, int)> seen)
        {
            foreach (IGrouping<string, Item> ash in category.Items.GroupBy(i => AshLevelRx.Replace(i.Name, "")))
            {
                List<Item> levels = ash.Where(i => i.ID >= 0 && seen.Add((i.ItemCategory, i.ID))).ToList();
                if (levels.Count == 0) continue;

                if (levels.Any(i => owned.Contains((i.ItemCategory, i.ID))))
                {
                    AlreadyHeld++;
                    continue;
                }

                // The highest level the loaded game has
                Item? best = levels.Where(exists).OrderByDescending(i => i.ID).FirstOrDefault();
                string? reason = best == null ? ReasonNotInGame : LeaveOutReason(best, options, data, exists);
                if (reason != null || best == null)
                {
                    LeftOut.Add(new LeftOutItem(ash.Key, reason));
                    continue;
                }

                Add(new ItemSpawnInfo(best.ID, best.ItemCategory, 1, Math.Max(1, (int)best.MaxQuantity), 0, 0, -1, best.EventID),
                    UnlockGroup.SpiritAshes);
            }
        }

        private void Add(ItemSpawnInfo item, UnlockGroup group)
        {
            Items.Add(item);
            ItemGroups.Add(group);
        }
    }
}
