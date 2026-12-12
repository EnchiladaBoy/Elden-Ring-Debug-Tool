using System.ComponentModel;
using Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels;
using Erd_Tools;

namespace Elden_Ring_Debug_Tool_ViewModels.Commands
{
    public enum RuneEditKind
    {
        /// <summary>Give the amount entered.</summary>
        Give,
        /// <summary>Take the amount entered.</summary>
        Take,
        /// <summary>Give or take until the amount entered is held.</summary>
        Set,
        /// <summary>Take back the last change.</summary>
        Undo,
    }

    /// <summary>
    /// Changes the runes of the player by the amount entered in the player view. The hook does the work and
    /// keeps to the limits of the game: see ErdHook.AddRunes.
    /// </summary>
    [Description("Edit Runes")]
    public class EditRunesCommand : CommandBase
    {
        private PlayerViewViewModel _playerViewViewModel { get; }
        private RuneEditKind _kind { get; }
        private ErdHook _hook => _playerViewViewModel.Hook;

        public EditRunesCommand(PlayerViewViewModel playerViewViewModel, RuneEditKind kind)
        {
            _playerViewViewModel = playerViewViewModel;
            _kind = kind;
            _playerViewViewModel.PropertyChanged += ViewModel_PropertyChanged;
        }

        public override bool CanExecute(object? parameter)
        {
            PlayerViewViewModel vm = _playerViewViewModel;
            if (!(_hook?.Setup ?? false) || !_hook.Loaded || !vm.CanEditRunes || !base.CanExecute(parameter))
                return false;

            int amount = vm.RuneAmount ?? 0;
            return _kind switch
            {
                RuneEditKind.Give => amount > 0 && vm.Runes < vm.MaxRunes,
                RuneEditKind.Take => amount > 0 && vm.Runes > 0,
                RuneEditKind.Set => vm.RuneAmount.HasValue && amount >= 0 && amount != vm.Runes,
                _ => vm.CanUndoRunes,
            };
        }

        public override void Execute(object? parameter)
        {
            PlayerViewViewModel vm = _playerViewViewModel;
            if (_hook == null)
                return;

            int amount = vm.RuneAmount ?? 0;
            ErdHook.RuneEdit edit;
            ErdHook.RuneEditResult result;
            switch (_kind)
            {
                case RuneEditKind.Give:
                    result = amount > 0 ? _hook.AddRunes(amount, out edit) : Invalid(out edit);
                    break;
                case RuneEditKind.Take:
                    result = amount > 0 ? _hook.AddRunes(-amount, out edit) : Invalid(out edit);
                    break;
                case RuneEditKind.Set:
                    result = vm.RuneAmount.HasValue ? _hook.SetRunes(amount, out edit) : Invalid(out edit);
                    break;
                default:
                    result = _hook.UndoRuneEdit(out edit);
                    break;
            }

            vm.ShowRuneEdit(_kind, amount, result, edit);
        }

        private static ErdHook.RuneEditResult Invalid(out ErdHook.RuneEdit edit)
        {
            edit = default;
            return ErdHook.RuneEditResult.InvalidAmount;
        }

        private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(PlayerViewViewModel.Runes)
                or nameof(PlayerViewViewModel.RuneAmount)
                or nameof(PlayerViewViewModel.CanEditRunes)
                or nameof(PlayerViewViewModel.CanUndoRunes))
            {
                OnCanExecuteChanged();
            }
        }
    }
}
