using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using Elden_Ring_Debug_Tool_ViewModels.Commands;
using Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels;
using Erd_Tools;
using Erd_Tools.Models;
using Erd_Tools.Models.System.Dlc;
using PropertyHook;

namespace Elden_Ring_Debug_Tool_ViewModels.ViewModels
{
    /// <summary>
    /// The boss panel: every major boss of the game, with a button that travels to the last site of grace
    /// before it. The travel is the grace panel's: the game's own travel between graces. A boss whose arena has
    /// a Stake of Marika has a second button, which travels to that stake.
    /// </summary>
    [Description("Boss View")]
    public class BossViewViewModel : ViewModelBase
    {
        public ObservableCollection<BossViewModel> Bosses { get; } = new();
        public ICollectionView BossCollectionView { get; }
        public ICommand WarpToBossCommand { get; }
        public ICommand WarpToBossStakeCommand { get; }

        internal ErdHook Hook { get; set; }

        public BossViewViewModel()
        {
            WarpToBossCommand = new WarpToBossCommand(this);
            WarpToBossStakeCommand = new WarpToBossCommand(this, true);

            // One view over the list for as long as the tool runs. The list is filled again every time the
            // game is started, the grouping and the filter are set here once.
            BossCollectionView = CollectionViewSource.GetDefaultView(Bosses);
            BossCollectionView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(BossViewModel.Region)));
            BossCollectionView.Filter = FilterBoss;
        }

        public void InitViewModel(ErdHook hook)
        {
            Hook = hook;
            Hook.OnSetup += Hook_OnSetup;
        }

        private void Hook_OnSetup(object? sender, PHEventArgs e)
        {
            List<Boss> bosses;
            try
            {
                bosses = Hook.GetBosses();
            }
            catch (Exception ex)
            {
                // The rest of the tool does not depend on this list
                ErrorLog.Write(ex);
                bosses = new List<Boss>();
            }

            bool stakeTravelFound;
            try
            {
                stakeTravelFound = Hook.CanWarpToStake;
            }
            catch (Exception ex)
            {
                ErrorLog.Write(ex);
                stakeTravelFound = false;
            }

            // The list is bound to the view, so it is only touched on its thread
            System.Windows.Application.Current?.Dispatcher.Invoke(() =>
            {
                Bosses.Clear();
                foreach (Boss boss in bosses)
                {
                    Bosses.Add(new BossViewModel(boss) { StakeTravelFound = stakeTravelFound });
                }

                StakeTravelFound = stakeTravelFound;

                Status = "";
                _ticksToRead = 0;
                UpdateSummary();
                Setup = true;
                RefreshList();
            });
        }

        private bool _setup;

        public bool Setup
        {
            get => _setup;
            set
            {
                if (SetField(ref _setup, value))
                {
                    UpdateListHint();
                }
            }
        }

        /// <summary>
        /// Applies the search and the two "hide" choices to the list again.
        /// </summary>
        private void RefreshList()
        {
            BossCollectionView.Refresh();
            UpdateListHint();
        }

        private const string WaitingForGame = "The bosses are listed once the game is running.";

        private string _listHint = WaitingForGame;

        /// <summary>Says why the list is empty, when it is.</summary>
        public string ListHint
        {
            get => _listHint;
            private set => SetField(ref _listHint, value);
        }

        private void UpdateListHint()
        {
            if (!BossCollectionView.IsEmpty)
            {
                ListHint = "";
            }
            else if (Bosses.Count == 0)
            {
                ListHint = Setup ? "The game's sites of grace could not be read, so there is nowhere to travel to." : WaitingForGame;
            }
            else if (!string.IsNullOrWhiteSpace(BossFilter))
            {
                ListHint = "No boss matches the search.";
            }
            else
            {
                ListHint = HideDefeated ? "Every boss in the list is defeated." : "";
            }
        }

        private bool _loaded;

        public bool Loaded
        {
            get => _loaded;
            set
            {
                if (SetField(ref _loaded, value))
                {
                    UpdateSummary();
                }
            }
        }

        /// <summary>
        /// How many updates pass between two readings of the defeat flags. The update runs about sixty times
        /// a second, a defeated boss can wait half a second for its mark.
        /// </summary>
        private const int TicksBetweenReads = 30;

        private int _ticksToRead;

        public void UpdateViewModel()
        {
            if (!Setup)
            {
                return;
            }

            HideDlc = SettingsViewViewModel.Settings.HideDlc;
            Setup = Hook.Setup;
            Loaded = Hook.Loaded;

            if (!Setup || !Loaded || --_ticksToRead > 0)
            {
                return;
            }

            _ticksToRead = TicksBetweenReads;
            ReadDefeated();
        }

        /// <summary>
        /// Reads from the game which bosses the loaded character has defeated.
        /// </summary>
        private void ReadDefeated()
        {
            bool changed = false;
            foreach (BossViewModel boss in Bosses)
            {
                bool defeated = Hook.IsBossDefeated(boss.Boss);
                if (boss.Defeated != defeated)
                {
                    boss.Defeated = defeated;
                    changed = true;
                }
            }

            if (!changed)
            {
                return;
            }

            UpdateSummary();
            if (HideDefeated)
            {
                RefreshList();
            }
        }

        /// <summary>
        /// For when the character is unloaded or the game is closed: nothing is known about what is defeated.
        /// </summary>
        public void ResetViewModel()
        {
            Loaded = false;
            _ticksToRead = 0;
            Status = "";

            bool changed = false;
            foreach (BossViewModel boss in Bosses)
            {
                changed |= boss.Defeated;
                boss.Defeated = false;
            }

            UpdateSummary();
            if (changed && HideDefeated)
            {
                RefreshList();
            }
        }

        private string _summary = "";

        /// <summary>How many of the listed bosses are defeated, for the foot of the panel.</summary>
        public string Summary
        {
            get => _summary;
            private set => SetField(ref _summary, value);
        }

        private void UpdateSummary()
        {
            if (!Loaded || Bosses.Count == 0)
            {
                Summary = "";
                return;
            }

            int listed = 0;
            int defeated = 0;
            foreach (BossViewModel boss in Bosses)
            {
                if (HideDlc && boss.Dlc != DlcName.None)
                    continue;

                listed++;
                if (boss.Defeated) defeated++;
            }

            Summary = $"Defeated {defeated} of {listed}";
        }

        private string _status = "";

        /// <summary>What the last click on Travel did.</summary>
        public string Status
        {
            get => _status;
            private set => SetField(ref _status, value);
        }

        /// <summary>
        /// Says what a click did. toStake: it was the Stake button, the travel to the boss's Stake of Marika.
        /// </summary>
        internal void ShowTravel(BossViewModel boss, bool travelling, bool toStake)
        {
            if (toStake)
            {
                Status = travelling
                    ? $"Travelling to the Stake of Marika at {boss.Name}."
                    : $"Nothing done: the game could not be asked to travel to the Stake of Marika at {boss.Name}.";
                return;
            }

            Status = travelling
                ? $"Travelling to {boss.Place}, for {boss.Name}."
                : $"Nothing done: the game does not list the site of grace for {boss.Name}.";
        }

        private bool _stakeTravelFound = true;

        /// <summary>
        /// False once a game is running in which the tool did not find the routine the travel to a stake is made
        /// with. The Stake buttons are then off.
        /// </summary>
        public bool StakeTravelFound
        {
            get => _stakeTravelFound;
            private set => SetField(ref _stakeTravelFound, value);
        }

        private bool _hideDlc = true;

        public bool HideDlc
        {
            get => _hideDlc;
            set
            {
                if (!SetField(ref _hideDlc, value))
                {
                    return;
                }

                RefreshList();
                UpdateSummary();
            }
        }

        private bool _hideDefeated;

        public bool HideDefeated
        {
            get => _hideDefeated;
            set
            {
                if (SetField(ref _hideDefeated, value))
                {
                    RefreshList();
                }
            }
        }

        private string _bossFilter = string.Empty;

        public string BossFilter
        {
            get => _bossFilter;
            set
            {
                if (SetField(ref _bossFilter, value))
                {
                    RefreshList();
                }
            }
        }

        private bool FilterBoss(object obj)
        {
            if (obj is not BossViewModel boss)
            {
                return false;
            }

            if (HideDlc && boss.Dlc != DlcName.None)
            {
                return false;
            }

            if (HideDefeated && boss.Defeated)
            {
                return false;
            }

            return boss.Matches(BossFilter);
        }
    }
}
