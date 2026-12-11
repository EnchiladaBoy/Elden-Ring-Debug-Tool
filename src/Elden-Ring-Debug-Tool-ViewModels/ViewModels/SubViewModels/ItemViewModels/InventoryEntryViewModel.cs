using Erd_Tools.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels
{
    public class InventoryEntryViewModel : INotifyPropertyChanged
    {
        private InventoryEntry _inventoryEntry;

        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// The entry as it was read from the game.
        /// </summary>
        public InventoryEntry Entry => _inventoryEntry;
        public string Name => _inventoryEntry.Name;
        public string GaItemHandle => $"0x{_inventoryEntry.GaItemHandle:X2}";
        public int ItemID => _inventoryEntry.ItemID;
        public uint RawItemId => _inventoryEntry.RawItemId;
        public string Category => _inventoryEntry.Category.ToString();
        public int Quantity => _inventoryEntry.Quantity;
        public int DisplayID => _inventoryEntry.DisplayID;
        public uint Index => _inventoryEntry.Index;
        public bool IsStackable => _inventoryEntry.IsStackable;
        public bool IsBuiltIn => _inventoryEntry.IsBuiltIn;
        public bool IsNew => _inventoryEntry.IsNew;
        public string PotType => _inventoryEntry.PotType.ToString();

        public InventoryEntryViewModel(InventoryEntry inventoryEntry)
        {
            _inventoryEntry = inventoryEntry;
        }

        /// <summary>
        /// Takes over a newer read of the same slot, so the row stays selected and in place.
        /// </summary>
        public void Update(InventoryEntry inventoryEntry)
        {
            _inventoryEntry = inventoryEntry;
            // An empty name means every property
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
        }
    }
}
