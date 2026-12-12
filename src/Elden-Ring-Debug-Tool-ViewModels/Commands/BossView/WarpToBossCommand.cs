using System.ComponentModel;
using Elden_Ring_Debug_Tool_ViewModels.ViewModels;
using Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels;

namespace Elden_Ring_Debug_Tool_ViewModels.Commands
{
    /// <summary>
    /// Travels to the last site of grace before a boss. The boss comes as the command's parameter.
    /// </summary>
    [Description("Travel to Boss")]
    public class WarpToBossCommand : CommandBase
    {
        private BossViewViewModel _bossViewViewModel { get; }

        /// <summary>
        /// How long after a travel the button does nothing, in milliseconds. The game needs a moment before
        /// its loading screen is up; a second click in that time would ask it to travel again while it is
        /// already leaving.
        /// </summary>
        private const long WaitAfterTravel = 3000;

        private long _lastTravel = -WaitAfterTravel;

        public WarpToBossCommand(BossViewViewModel bossViewViewModel)
        {
            _bossViewViewModel = bossViewViewModel;
            _bossViewViewModel.PropertyChanged += _bossViewViewModel_PropertyChanged;
        }

        public override bool CanExecute(object? parameter)
        {
            return _bossViewViewModel.Hook is { Setup: true, Loaded: true } && base.CanExecute(parameter);
        }

        public override void Execute(object? parameter)
        {
            if (parameter is not BossViewModel boss)
                return;

            // A click can still be on its way when the character is unloaded
            if (!CanExecute(parameter))
                return;

            if (Environment.TickCount64 - _lastTravel < WaitAfterTravel)
                return;

            bool travelling = _bossViewViewModel.Hook.WarpToBoss(boss.Boss);
            if (travelling)
            {
                _lastTravel = Environment.TickCount64;
            }

            _bossViewViewModel.ShowTravel(boss, travelling);
        }

        private void _bossViewViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(BossViewViewModel.Setup)
                or nameof(BossViewViewModel.Loaded))
            {
                OnCanExecuteChanged();
            }
        }
    }
}
