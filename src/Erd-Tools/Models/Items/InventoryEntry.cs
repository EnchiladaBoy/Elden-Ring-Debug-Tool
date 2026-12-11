using Erd_Tools.ErdToolsException;
using Erd_Tools.Models.Game;
using Erd_Tools.Models.Msg;
using Erd_Tools.Utils;
using System;
using PropertyHook;
using static Erd_Tools.Models.Item;

namespace Erd_Tools.Models
{
    public class InventoryEntry
    {
        private PHPointer Pointer { get; }
        /// <summary>
        /// Index of the entry in its list.
        /// </summary>
        public uint Index { get; }
        /// <summary>
        /// The list the entry was read from. Null for entries made without one.
        /// </summary>
        public InventoryItemList? List { get; }
        public byte[] Bytes { get; }
        public string Name { get; }
        public int GaItemHandle { get; }
        public uint RawItemId { get; }

        /// <summary>
        /// Item ID without the category. To change what is in the inventory use ErdHook.GetItem and
        /// ErdHook.RemoveInventoryItem: the game keeps its own index of item IDs next to the lists, and a
        /// changed ID in the list alone leaves that index and the item instance pointing at the old item.
        /// </summary>
        public int ItemID { get; }

        public Category Category { get; }

        /// <summary>
        /// Quantity when the entry was read. Use ErdHook.SetInventoryItemQuantity to change it.
        /// </summary>
        public int Quantity { get; }

        public int DisplayID { get; }
        
        public bool IsNew { get; }
        
        public PotType PotType { get; }

        /// <summary>
        /// True if there is no item in this slot.
        /// </summary>
        public bool IsEmpty => GaItemHandle == 0 || RawItemId == uint.MaxValue;

        /// <summary>
        /// True if the game keeps a count for this item instead of one entry per copy:
        /// goods, and arrows and bolts.
        /// </summary>
        public bool IsStackable =>
            Category == Category.Goods || (Category == Category.Weapons && ItemID is >= 50000000 and < 54000000);

        /// <summary>
        /// True for the entries the game puts in empty equipment slots: Unarmed and the four bare body parts.
        /// The game expects them to be in the inventory.
        /// </summary>
        public bool IsBuiltIn =>
            (Category == Category.Weapons && ItemID / 10000 == 11) ||
            (Category == Category.Protector && ItemID is 10000 or 10100 or 10200 or 10300);

        [Obsolete(
            "This property is deprecated and will be gone, soon. Use InventoryEntry(PHPointer pointer, uint index, ErdHook hook), instead.")]
        public InventoryEntry(PHPointer pointer, uint index, byte[] bytes, ErdHook hook) : this(pointer, index, hook)
        {
        }

        public InventoryEntry(PHPointer pointer, uint index, ErdHook hook)
            : this(pointer, index, (InventoryItemList?)null, hook)
        {
        }

        public InventoryEntry(PHPointer pointer, uint index, InventoryItemList? list, ErdHook hook)
            : this(pointer, index, pointer.ReadBytes(0, Offsets.InventoryEntrySize), list, hook)
        {
        }

        internal InventoryEntry(PHPointer pointer, uint index, byte[] bytes, InventoryItemList? list, ErdHook hook)
        {
            Pointer = pointer;
            Index = index;
            List = list;
            Bytes = bytes;

            Name = "Unknown";
            GaItemHandle = BitConverter.ToInt32(Bytes, (int)Offsets.InventoryEntry.GaItemHandle);

            RawItemId = BitConverter.ToUInt32(Bytes, (int)Offsets.InventoryEntry.ItemID);

            ItemID = (int)(RawItemId & 0x0FFFFFFF);
            Category = (Category)(RawItemId & 0xF0000000);

            Quantity = BitConverter.ToInt32(Bytes, (int)Offsets.InventoryEntry.Quantity);

            DisplayID = BitConverter.ToInt32(Bytes, (int)Offsets.InventoryEntry.DisplayID);
            
            IsNew = Bytes[(int)Offsets.InventoryEntry.IsNew] != 0;
            
            PotType = (PotType)BitConverter.ToInt32(Bytes, (int)Offsets.InventoryEntry.PotType);

            if (IsEmpty) return;

            switch (Category)
            {
                case Category.Weapons:
                    int id = Util.DeleteFromEnd(ItemID, 2) * 100;
                    int upgradeLevel = ItemID - id;
                    string? wep = GetName(hook, id, FmgId.WeaponName, FmgId.WeaponName_dlc01, FmgId.WeaponName_dlc02)
                                  ?? GetName(hook.EquipParamWeapon, id);

                    if (wep != null)
                    {
                        Name = upgradeLevel > 0 ? $"{wep} +{upgradeLevel}" : wep;
                    }
                    
                    break;
                case Category.Protector:
                    Name = GetName(hook, ItemID, FmgId.ProtectorName, FmgId.ProtectorName_dlc01,
                               FmgId.ProtectorName_dlc02)
                           ?? GetName(hook.EquipParamProtector, ItemID) ?? Name;
                    break;
                case Category.Accessory:
                    Name = GetName(hook, ItemID, FmgId.AccessoryName, FmgId.AccessoryName_dlc01,
                               FmgId.AccessoryName_dlc02)
                           ?? GetName(hook.EquipParamAccessory, ItemID) ?? Name;
                    break;
                case Category.Goods:
                    Name = GetName(hook, ItemID, FmgId.GoodsName, FmgId.GoodsName_dlc01, FmgId.GoodsName_dlc02)
                           ?? GetName(hook.EquipParamGoods, ItemID) ?? Name;
                    break;
                case Category.Gem:
                    Name = GetName(hook, ItemID, FmgId.GemName, FmgId.GemName_dlc01, FmgId.GemName_dlc02)
                           ?? GetName(hook.EquipParamGem, ItemID) ?? Name;
                    break;
                default:
                    throw new InvalidEntryException(
                        $"Inventory Entry {Convert.ToHexString(Bytes)} does not have a valid category");
            }
        }

        /// <summary>
        /// Name of the item in the language the game runs in, or null if the game has no text for it.
        /// </summary>
        private static string? GetName(ErdHook hook, int id, params FmgId[] fmgs)
        {
            foreach (FmgId fmg in fmgs)
            {
                string? name = hook.MsgRepository.GetEntry(fmg, id);
                if (!string.IsNullOrWhiteSpace(name)) return name;
            }

            return null;
        }

        /// <summary>
        /// Name of the row from the names shipped with the tool, or null.
        /// </summary>
        private static string? GetName(Param? param, int id)
        {
            if (param != null && param.NameDictionary.TryGetValue(id, out string? name) &&
                !string.IsNullOrWhiteSpace(name))
                return name;

            return null;
        }

        /// <summary>
        /// Reads the slot again and returns true if the same item is still in it.
        /// </summary>
        public bool IsCurrent()
        {
            if (Pointer.Resolve() == IntPtr.Zero) return false;

            return Pointer.ReadInt32((int)Offsets.InventoryEntry.GaItemHandle) == GaItemHandle &&
                   Pointer.ReadUInt32((int)Offsets.InventoryEntry.ItemID) == RawItemId;
        }

        /// <summary>
        /// Reads the quantity that is in the slot now.
        /// </summary>
        public int ReadQuantity() => Pointer.ReadInt32((int)Offsets.InventoryEntry.Quantity);

        /// <summary>
        /// Reads the raw item ID (ID and category) that is in the slot now. 0xFFFFFFFF is an empty slot.
        /// </summary>
        public uint ReadRawItemId() => Pointer.ReadUInt32((int)Offsets.InventoryEntry.ItemID);
    }
}
