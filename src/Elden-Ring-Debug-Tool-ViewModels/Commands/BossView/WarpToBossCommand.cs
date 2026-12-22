using System.ComponentModel;
using Elden_Ring_Debug_Tool_ViewModels.ViewModels;
using Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels;

namespace Elden_Ring_Debug_Tool_ViewModels.Commands
{
    /// <summary>
    /// Travels to the last site of grace before a boss, or, as the command of the Stake button, to the Stake of
    /// Marika of the boss's arena. The boss comes as the command's parameter.
    /// </summary>
    [Description("Travel to Boss")]
    public class WarpToBossCommand : CommandBase
    {
        private BossViewViewModel _bossViewViewModel { get; }

        /// <summary>Whether this is the command of the Stake button.</summary>
        private bool _toStake { get; }

        /// <summary>
        /// How long after a travel the button does nothing, in milliseconds. The game needs a moment before
        /// its loading screen is up; a second click in that time would ask it to travel again while it is
        /// already leaving.
        /// </summary>
        private const long WaitAfterTravel = 3000;

        /// <summary>
        /// When the game was last asked to travel, by either button: the wait holds for both.
        /// </summary>
        private static long _lastTravel = -WaitAfterTravel;

        public WarpToBossCommand(BossViewViewModel bossViewViewModel, bool toStake = false)
        {
            _bossViewViewModel = bossViewViewModel;
            _toStake = toStake;
            _bossViewViewModel.PropertyChanged += _bossViewViewModel_PropertyChanged;
        }

        public override bool CanExecute(object? parameter)
        {
            return _bossViewViewModel.Hook is { Setup: true, Loaded: true }
                   && (!_toStake || _bossViewViewModel.StakeTravelFound)
                   && base.CanExecute(parameter);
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

            bool travelling = _toStake
                ? _bossViewViewModel.Hook.WarpToBossStake(boss.Boss)
                : _bossViewViewModel.Hook.WarpToBoss(boss.Boss);
            if (travelling)
            {
                _lastTravel = Environment.TickCount64;
            }

            _bossViewViewModel.ShowTravel(boss, travelling, _toStake);
        }

        private void _bossViewViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(BossViewViewModel.Setup)
                or nameof(BossViewViewModel.Loaded)
                or nameof(BossViewViewModel.StakeTravelFound))
            {
                OnCanExecuteChanged();
            }
        }
    }
}
