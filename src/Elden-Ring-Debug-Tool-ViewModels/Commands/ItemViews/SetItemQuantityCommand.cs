using System.ComponentModel;
using Elden_Ring_Debug_Tool_ViewModels.ViewModels;
using Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels;
using Erd_Tools;

namespace Elden_Ring_Debug_Tool_ViewModels.Commands
{
    /// <summary>
    /// Sets the quantity of the entry selected in the inventory view to the value entered next to it.
    /// </summary>
    [Description("Set Item Quantity")]
    public class SetItemQuantityCommand : CommandBase
    {
        private InventoryViewViewModel _inventoryViewViewModel { get; }
        private ErdHook _hook => _inventoryViewViewModel.Hook;

        public SetItemQuantityCommand(InventoryViewViewModel inventoryViewViewModel)
        {
            _inventoryViewViewModel = inventoryViewViewModel;
            _inventoryViewViewModel.PropertyChanged += ViewModel_PropertyChanged;
        }

        public override bool CanExecute(object? parameter)
        {
            return (_hook?.Setup ?? false)
                   && _hook.Loaded
                   && _inventoryViewViewModel.CanEditQuantity
                   && base.CanExecute(parameter);
        }

        public override void Execute(object? parameter)
        {
            InventoryViewViewModel vm = _inventoryViewViewModel;
            InventoryEntryViewModel? item = vm.SelectedEntry;

            if (item == null)
                return;

            string name = item.Name;
            int wanted = vm.NewQuantity;
            ErdHook.InventoryEditResult result = _hook.SetInventoryItemQuantity(item.Entry, wanted, out int quantity);

            switch (result)
            {
                case ErdHook.InventoryEditResult.Success:
                    vm.RefreshInventory();
                    vm.StatusMessage = quantity == wanted
                        ? $"{name}: quantity set to {quantity}."
                        : $"{name}: quantity is now {quantity}. The game does not allow {wanted} in the {vm.ListName}.";
                    break;
                case ErdHook.InventoryEditResult.EntryChanged:
                    vm.RefreshInventory();
                    vm.StatusMessage = $"{name}: the {vm.ListName} changed in the game. Select the item again.";
                    break;
                case ErdHook.InventoryEditResult.InvalidQuantity:
                    vm.StatusMessage = item.IsStackable
                        ? "The quantity must be 1 or more. Use Delete Selected to remove an item."
                        : $"{name} is not held as a stack, so it has no quantity to change.";
                    break;
                case ErdHook.InventoryEditResult.NotSupported:
                    vm.StatusMessage =
                        "Changing quantities is not available: the game function for it was not found in this version of the game.";
                    break;
                default:
                    vm.StatusMessage = "No character is loaded.";
                    break;
            }
        }

        private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(InventoryViewViewModel.SelectedEntry)
                or nameof(InventoryViewViewModel.CanEditQuantity)
                or nameof(InventoryViewViewModel.Loaded))
            {
                OnCanExecuteChanged();
            }
        }
    }
}
