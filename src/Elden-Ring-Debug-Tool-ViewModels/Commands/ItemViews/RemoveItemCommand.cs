using System.Collections;
using Elden_Ring_Debug_Tool_ViewModels.ViewModels;
using Erd_Tools;
using System.ComponentModel;
using System.Windows;
using Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels;

namespace Elden_Ring_Debug_Tool_ViewModels.Commands
{
    /// <summary>
    /// Deletes entries from the list shown in the inventory view. The command parameter is the list of selected
    /// InventoryEntryViewModels, or one of them.
    /// </summary>
    [Description("Remove Item")]
    public class RemoveItemCommand : CommandBase
    {
        private InventoryViewViewModel _inventoryViewViewViewModel { get; }
        private ErdHook _hook => _inventoryViewViewViewModel.Hook;

        public RemoveItemCommand(InventoryViewViewModel inventoryViewViewViewModel)
        {
            _inventoryViewViewViewModel = inventoryViewViewViewModel;
            _inventoryViewViewViewModel.PropertyChanged += ViewViewViewModelPropertyChanged;
        }

        public override bool CanExecute(object? parameter)
        {
            return (_hook?.Setup ?? false)
                && _hook.Loaded
                && _inventoryViewViewViewModel.SelectedEntry != null
                && base.CanExecute(parameter);
        }

        private const string BuiltInReason = "the game needs it for empty equipment slots";

        public override void Execute(object? parameter)
        {
            InventoryViewViewModel vm = _inventoryViewViewViewModel;

            List<InventoryEntryViewModel> items = parameter switch
            {
                InventoryEntryViewModel single => new List<InventoryEntryViewModel> { single },
                IList list => list.OfType<InventoryEntryViewModel>().ToList(),
                _ => new List<InventoryEntryViewModel>()
            };

            if (items.Count == 0 && vm.SelectedEntry != null)
                items.Add(vm.SelectedEntry);

            if (items.Count == 0)
                return;

            bool available = vm.ShowStorage ? _hook.CanRemoveStorageItems : _hook.CanRemoveInventoryItems;
            if (!available)
            {
                vm.StatusMessage =
                    "Deleting is not available: the game function for it was not found in this version of the game.";
                return;
            }

            // Unarmed and the bare body parts stay: the game puts them in empty equipment slots
            List<string> kept = items.Where(x => x.IsBuiltIn).Select(x => $"{x.Name} ({BuiltInReason})").ToList();
            items = items.Where(x => !x.IsBuiltIn).ToList();

            if (items.Count == 0)
            {
                vm.StatusMessage = "Nothing deleted: " + string.Join("; ", kept) + ".";
                return;
            }

            string what = items.Count == 1
                ? $"\"{items[0].Name}\"" + (items[0].Quantity > 1 ? $" (all {items[0].Quantity})" : "")
                : $"{items.Count} selected items";
            string note = vm.ShowStorage
                ? "This cannot be undone."
                : "This cannot be undone. Anything equipped is unequipped first.";

            MessageBoxResult answer = MessageBox.Show(
                $"Delete {what} from the {vm.ListName}?\n\n{note}",
                $"Delete from {vm.ListName}", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);

            if (answer != MessageBoxResult.Yes)
                return;

            int deleted = 0;

            foreach (InventoryEntryViewModel item in items)
            {
                switch (_hook.RemoveInventoryItem(item.Entry))
                {
                    case ErdHook.InventoryEditResult.Success:
                        deleted++;
                        break;
                    case ErdHook.InventoryEditResult.BuiltInItem:
                        kept.Add($"{item.Name} ({BuiltInReason})");
                        break;
                    case ErdHook.InventoryEditResult.EntryChanged:
                        kept.Add($"{item.Name} (the {vm.ListName} changed in the game, select it again)");
                        break;
                    case ErdHook.InventoryEditResult.NotLoaded:
                        kept.Add($"{item.Name} (no character is loaded)");
                        break;
                    case ErdHook.InventoryEditResult.NotSupported:
                        kept.Add($"{item.Name} (not available in this version of the game)");
                        break;
                    default:
                        kept.Add($"{item.Name} (the game did not remove it)");
                        break;
                }
            }

            vm.RefreshInventory();

            string status = deleted == 1 ? "Deleted 1 entry." : $"Deleted {deleted} entries.";
            if (kept.Count > 0)
                status += " Not deleted: " + string.Join("; ", kept) + ".";

            vm.StatusMessage = status;
        }
        

        private void ViewViewViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(InventoryViewViewModel.SelectedEntry)
                or nameof(InventoryViewViewModel.Loaded))
            {
                OnCanExecuteChanged();
            }
        }
    }
}
