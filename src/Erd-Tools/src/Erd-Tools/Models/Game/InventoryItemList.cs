using PropertyHook;
using System;
using System.Collections.Generic;
using static Erd_Tools.Models.Item;

namespace Erd_Tools.Models.Game
{
    /// <summary>
    /// InventoryItemList class that handles the games inventory lists.
    /// </summary>
    public class InventoryItemList
    {
        private readonly int _offset;
        private readonly PHPointer _equipInventoryData;
        private PHPointer _list => _hook.CreateBasePointer(_equipInventoryData.Resolve() + _offset);

        private PHPointer _inventory =>
            _hook.CreateChildPointer(_list,(int)Offsets.InventoryItemList.Pointer);
        private readonly ErdHook _hook;

        /// <summary>
        /// The EquipInventoryData this list is part of.
        /// </summary>
        public EquipInventoryData Owner { get; }

        /// <summary>
        /// True for the key item list. Slot numbers of key items are their index, slot numbers of every other
        /// item start after the key item capacity.
        /// </summary>
        public bool IsKeyList { get; }

        public InventoryItemList(EquipInventoryData owner, int offset, bool isKeyList, ErdHook hook)
        {
            Owner = owner;
            _equipInventoryData = owner.GetPointer();
            _hook = hook;
            _offset = offset;
            IsKeyList = isKeyList;
        }
        public PHPointer? GetPointer()
        {
            return _equipInventoryData.Resolve() == IntPtr.Zero ? null : _list;
        }
        public IntPtr Resolve()
        {
            return _equipInventoryData.Resolve() == IntPtr.Zero ? IntPtr.Zero : _list.Resolve();
        }

        private bool Available => _equipInventoryData.Resolve() != IntPtr.Zero;

        public uint Cap => Available ? _list.ReadUInt32((int)Offsets.InventoryItemList.Cap) : 0;
        public uint Entries => Available ? _list.ReadUInt32((int)Offsets.InventoryItemList.Entries) : 0;

        /// <summary>
        /// More slots than the game ever allocates for one list. A capacity above this means the memory read is
        /// not an inventory (for example while the game is loading).
        /// </summary>
        private const uint MAX_SANE_CAP = 0x4000;

        /// <summary>
        /// Reads the entry at an index of this list, or null if there is no item at that index.
        /// </summary>
        public InventoryEntry? GetEntry(uint index)
        {
            if (!Available || index >= Cap) return null;

            PHPointer inventory = _inventory;
            IntPtr head = inventory.Resolve();
            if (head == IntPtr.Zero) return null;

            InventoryEntry entry = new(
                _hook.CreateBasePointer(head + (int)index * Offsets.InventoryEntrySize), index, this, _hook);
            return entry.IsEmpty ? null : entry;
        }

        /// <summary>
        /// Reads every slot of the list as it is in memory. Empty if there is no list to read.
        /// </summary>
        public byte[] ReadRaw()
        {
            if (!Available) return Array.Empty<byte>();

            uint cap = Cap;
            if (cap == 0 || cap > MAX_SANE_CAP) return Array.Empty<byte>();

            PHPointer list = _inventory;
            if (list.Resolve() == IntPtr.Zero) return Array.Empty<byte>();

            return list.ReadBytes(0x0, cap * Offsets.InventoryEntrySize);
        }

        public List<InventoryEntry> GetInventoryList()
        {
            List<InventoryEntry> inventory = new();
            if (!Available) return inventory;

            uint entries = Entries;
            byte[] bytes = ReadRaw();
            uint cap = (uint)(bytes.Length / Offsets.InventoryEntrySize);
            if (cap == 0 || entries > cap) return inventory;

            IntPtr head = _inventory.Resolve();
            if (head == IntPtr.Zero) return inventory;

            foreach (int i in UsedSlots(bytes, entries))
            {
                int offset = i * Offsets.InventoryEntrySize;
                byte[] entry = new byte[Offsets.InventoryEntrySize];
                Array.Copy(bytes, offset, entry, 0, entry.Length);

                inventory.Add(new InventoryEntry(_hook.CreateBasePointer(head + offset), (uint)i, entry, this, _hook));
            }

            return inventory;
        }

        /// <summary>
        /// The kind, number and quantity of every item in the list, from one read and without the names that
        /// <see cref="GetInventoryList"/> looks up: for checks that run often. Slots of an unknown kind are left out.
        /// </summary>
        public List<(Category Category, int ItemId, int Quantity)> GetItemIds()
        {
            List<(Category, int, int)> items = new();
            if (!Available) return items;

            uint entries = Entries;
            byte[] bytes = ReadRaw();
            if (bytes.Length == 0 || entries > bytes.Length / Offsets.InventoryEntrySize) return items;

            foreach (int i in UsedSlots(bytes, entries))
            {
                int offset = i * Offsets.InventoryEntrySize;
                uint raw = BitConverter.ToUInt32(bytes, offset + (int)Offsets.InventoryEntry.ItemID);
                Category category = (Category)(raw & 0xF0000000);
                if (!Enum.IsDefined(category)) continue;

                items.Add((category, (int)(raw & 0x0FFFFFFF), BitConverter.ToInt32(bytes, offset + (int)Offsets.InventoryEntry.Quantity)));
            }

            return items;
        }

        /// <summary>
        /// The slots of a list read with <see cref="ReadRaw"/> that hold an item, at most <paramref name="entries"/>.
        /// The list can have gaps, so the items are not always in the first "entries" slots.
        /// </summary>
        private static IEnumerable<int> UsedSlots(byte[] bytes, uint entries)
        {
            int cap = bytes.Length / Offsets.InventoryEntrySize, used = 0;
            for (int i = 0; i < cap && used < entries; i++)
            {
                int offset = i * Offsets.InventoryEntrySize;
                if (BitConverter.ToInt32(bytes, offset + (int)Offsets.InventoryEntry.ItemID) == -1) continue;
                if (BitConverter.ToInt32(bytes, offset + (int)Offsets.InventoryEntry.GaItemHandle) == 0) continue;

                used++;
                yield return i;
            }
        }
    }
}
