using Elden_Ring_Debug_Tool_ViewModels.Commands;
using Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels;
using Erd_Tools;
using Erd_Tools.Models;
using Erd_Tools.Models.Game;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Input;

namespace Elden_Ring_Debug_Tool_ViewModels.ViewModels
{
    [Description("Inventory View")]
    public class InventoryViewViewModel : ViewModelBase
    {
        internal ErdHook Hook { get; set; }

        /// <summary>
        /// The entries of the list that is shown: what the player carries, or the storage box.
        /// </summary>
        public ObservableCollection<InventoryEntryViewModel> Entries { get; } = new();

        public ICollectionView InventoryCollectionView { get; }

        private string _inventoryFilter = string.Empty;
        public string InventoryFilter
        {
            get => _inventoryFilter;
            set
            {
                if (SetField(ref _inventoryFilter, value))
                {
                    InventoryCollectionView.Refresh();
                }
            }
        }

        private bool FilterInventory(object obj)
        {
            if (obj is InventoryEntryViewModel item)
            {
                return item.Name.Contains(InventoryFilter, StringComparison.InvariantCultureIgnoreCase) 
                    || item.Quantity.ToString().Contains(InventoryFilter, StringComparison.InvariantCultureIgnoreCase)
                    || item.ItemID.ToString().Contains(InventoryFilter, StringComparison.InvariantCultureIgnoreCase)
                    || item.Category.Contains(InventoryFilter, StringComparison.InvariantCultureIgnoreCase);
            }

            return false;
        }

        public ICommand RemoveItemCommand { get; init; }
        public ICommand SetQuantityCommand { get; init; }

        public SettingsViewViewModel SettingsViewViewModel { get; set; }

        public InventoryViewViewModel()
        {
            InventoryCollectionView = CollectionViewSource.GetDefaultView(Entries);
            InventoryCollectionView.Filter = FilterInventory;
            RemoveItemCommand = new RemoveItemCommand(this);
            SetQuantityCommand = new SetItemQuantityCommand(this);
        }

        public void InitViewModel(ErdHook hook, SettingsViewViewModel settingsViewViewModel)
        {
            Hook = hook;
            SettingsViewViewModel = settingsViewViewModel;
            //SettingsViewViewModel.PropertyChanged += SettingsViewViewModel_PropertyChanged;
        }

        private bool _showStorage;

        public bool ShowStorage
        {
            get => _showStorage;
            set
            {
                if (SetField(ref _showStorage, value))
                {
                    OnPropertyChanged(nameof(ListName));
                    StatusMessage = string.Empty;
                    if (Loaded)
                    {
                        Reading = true;
                        UpdateCounts();
                        Reading = false;
                        RefreshInventory();
                    }
                }
            }
        }

        /// <summary>
        /// What the shown list is called in messages.
        /// </summary>
        public string ListName => ShowStorage ? "storage box" : "inventory";

        private EquipInventoryData ShownData =>
            ShowStorage ? Hook.PlayerGameData.Storage : Hook.PlayerGameData.Inventory;

        private bool _loaded;

        /// <summary>
        /// True while a character is loaded.
        /// </summary>
        public bool Loaded
        {
            get => _loaded;
            private set => SetField(ref _loaded, value);
        }

        /// <summary>
        /// The list is compared with the game every this many updates. An update comes every 16 ms.
        /// </summary>
        private const int CompareInterval = 30;
        private int _updatesSinceCompare = CompareInterval;
        private byte[]? _lastRaw;

        public void UpdateViewModel()
        {
            Loaded = true;
            Reading = true;
            UpdateCounts();
            Reading = false;

            if (++_updatesSinceCompare < CompareInterval) return;

            _updatesSinceCompare = 0;
            byte[] raw = ShownData.NormalItems.ReadRaw();
            if (_lastRaw == null || !raw.AsSpan().SequenceEqual(_lastRaw))
                RefreshInventory();
        }

        /// <summary>
        /// Called when the character is unloaded or the game is closed.
        /// </summary>
        public void ResetViewModel()
        {
            Loaded = false;
            _lastRaw = null;
            _updatesSinceCompare = CompareInterval;
            SelectedEntry = null;
            Entries.Clear();
            StatusMessage = string.Empty;
        }

        private void UpdateCounts()
        {
            EquipInventoryData data = ShownData;
            InventoryCount = (int)data.NormalInventoryEntries;
            TotalInventoryEntries = data.NormalInventoryEntries + data.KeyInventoryEntries;
            MaxNormalItems = (int)data.NormalInventoryCap;
            HeldSpecialItems = (int)data.KeyInventoryEntries;
            MaxSpecialItems = (int)data.KeyInventoryCap;
        }

        public bool Reading { get; set; } = false;

        /// <summary>
        /// Reads the shown list again. Rows that still hold the same item are updated in place, so the
        /// selection and the scroll position stay.
        /// </summary>
        public void RefreshInventory()
        {
            InventoryItemList list = ShownData.NormalItems;
            _lastRaw = list.ReadRaw();
            _updatesSinceCompare = 0;
            List<InventoryEntry> entries = list.GetInventoryList();

            bool sameRows = entries.Count == Entries.Count;
            for (int i = 0; sameRows && i < entries.Count; i++)
            {
                sameRows = entries[i].Index == Entries[i].Index && entries[i].RawItemId == Entries[i].RawItemId;
            }

            if (sameRows)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    if (!entries[i].Bytes.AsSpan().SequenceEqual(Entries[i].Entry.Bytes))
                        Entries[i].Update(entries[i]);
                }
            }
            else
            {
                InventoryEntryViewModel? selected = SelectedEntry;
                Entries.Clear();
                foreach (InventoryEntry entry in entries)
                {
                    Entries.Add(new InventoryEntryViewModel(entry));
                }

                SelectedEntry = selected == null
                    ? null
                    : Entries.FirstOrDefault(x => x.Index == selected.Index && x.RawItemId == selected.RawItemId);
            }

            // The quantity of the selected row may have changed
            OnPropertyChanged(nameof(CanEditQuantity));
        }

        private int _inventoryCount;
        public int InventoryCount
        {
            get => _inventoryCount;
            set => SetField(ref _inventoryCount, value);
        }

        public int InventoryMax => MaxNormalItems + MaxSpecialItems;


        private uint _totalInventoryEntries;

        public uint TotalInventoryEntries
        {
            get => _totalInventoryEntries;
            set => SetField(ref _totalInventoryEntries, value);
        }

        private int _maxNormalItems;

        public int MaxNormalItems
        {
            get => _maxNormalItems;
            set
            {
                if (SetField(ref _maxNormalItems, value))
                {
                    OnPropertyChanged(nameof(InventoryMax));
                }
            }
        }

        private int _maxSpecialItems;

        public int MaxSpecialItems
        {
            get => _maxSpecialItems;
            set
            {
                if (SetField(ref _maxSpecialItems, value))
                {
                    OnPropertyChanged(nameof(InventoryMax));
                }
            }
        }

        private int _heldSpecialItems;

        public int HeldSpecialItems
        {
            get => _heldSpecialItems;
            set
            {
                if (SetField(ref _heldSpecialItems, value) && !Reading && !ShowStorage)
                {
                    Hook.PlayerGameData.HeldSpecialItems = HeldSpecialItems;
                }
            }
        }

        private InventoryEntryViewModel? _selectedEntry;

        /// <summary>
        /// The row that has the focus in the list. With several rows selected it is one of them.
        /// </summary>
        public InventoryEntryViewModel? SelectedEntry
        {
            get => _selectedEntry;
            set
            {
                if (SetField(ref _selectedEntry, value))
                {
                    if (value != null) NewQuantity = Math.Max(1, value.Quantity);
                    OnPropertyChanged(nameof(CanEditQuantity));
                }
            }
        }

        /// <summary>
        /// True if the selected row is a stack, so it has a quantity that can be set.
        /// </summary>
        public bool CanEditQuantity => Loaded && (SelectedEntry?.IsStackable ?? false);

        private int _newQuantity = 1;

        /// <summary>
        /// The quantity Set Quantity gives the selected row.
        /// </summary>
        public int NewQuantity
        {
            get => _newQuantity;
            set => SetField(ref _newQuantity, value);
        }

        private string _statusMessage = string.Empty;

        /// <summary>
        /// What the last change to the list did.
        /// </summary>
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetField(ref _statusMessage, value);
        }
    }
}
