using PropertyHook;
using System;
using System.Collections;
using System.Collections.Generic;

namespace Erd_Tools.Models.Game
{
    /// <summary>
    /// EquipInventoryData class for handling the normal and key item inventories, and related functions. 
    /// </summary>
    public class EquipInventoryData
    {
        private ErdHook _hook;
        private PHPointer _equipInventoryData;

        public EquipInventoryData(PHPointer equipInventoryData, ErdHook hook, bool isStorage = false)
        {
            _equipInventoryData = equipInventoryData;
            _hook = hook;
            IsStorage = isStorage;
            NormalItems =
                new InventoryItemList(this, (int)Offsets.EquipInventoryData.NormalInventory, false, _hook);
            KeyItems = new InventoryItemList(this, (int)Offsets.EquipInventoryData.KeyInventory, true, _hook);
            MultiplayKeyItems = new InventoryItemList(this,
                (int)Offsets.EquipInventoryData.MultiplayKeyInventory, true, _hook);
        }

        public IntPtr Resolve() => _equipInventoryData.Resolve();
        public PHPointer GetPointer() => _equipInventoryData;

        /// <summary>
        /// True if this is the storage box rather than what the player carries.
        /// </summary>
        public bool IsStorage { get; }

        public InventoryItemList NormalItems;
        public InventoryItemList KeyItems;
        /// The copies of key items the game uses while in multiplayer.
        internal InventoryItemList MultiplayKeyItems;

        public uint TotalInventoryCap =>
            _equipInventoryData.ReadUInt32((int)Offsets.EquipInventoryData.TotalInventoryCap);

        public uint NormalInventoryEntries => NormalItems.Entries;
        public uint NormalInventoryCap => NormalItems.Cap;
        public uint KeyInventoryEntries => KeyItems.Entries;
        public uint KeyInventoryCap => KeyItems.Cap;

        public List<InventoryEntry> GetNormalInventory()
        {
            return NormalItems.GetInventoryList();
        }

        public List<InventoryEntry> GetKeyInventory()
        {
            return KeyItems.GetInventoryList();
        }
    }
}
