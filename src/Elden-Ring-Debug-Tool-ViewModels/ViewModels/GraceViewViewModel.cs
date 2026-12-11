using Elden_Ring_Debug_Tool_ViewModels.Attributes;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Input;
using Elden_Ring_Debug_Tool_ViewModels.Commands;
using Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels;
using Erd_Tools;
using Erd_Tools.Models;
using Erd_Tools.Models.System.Dlc;
using PropertyHook;
using Grace = Erd_Tools.Models.Grace;
using GraceViewModel = Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels.GraceViewModel;
using static Elden_Ring_Debug_Tool_ViewModels.Attributes.HotKeyParameterAttribute;

namespace Elden_Ring_Debug_Tool_ViewModels.ViewModels
{
    [Description("Grace View")]
    public class GraceViewViewModel : ViewModelBase
    {
        public ICollectionView GraceCollectionView { get; set; }
        public ICollectionView HubCollectionView { get; set; }

        public ICommand WarpCommand { get; }
        public ICommand WarpLastCommand { get; }
        public ICommand SetGraceCommand { get; }
        public ICommand ManageAllGraceCommand { get; }
        public ICommand ManageAllHubsCommand { get; }

        // private ObservableCollection<HotKeyViewModel> _graceCommands;
        // public ObservableCollection<HotKeyViewModel> GraceCommands
        // {
        //     get => _graceCommands;
        //     set
        //     {
        //         if (SetField(ref _graceCommands, value))
        //         {
        //             GraceCollectionView.Filter += FilterCommands;
        //             OnPropertyChanged(nameof(GraceCollectionView));
        //         }
        //     }
        // }
        //
        // private MainWindowViewModel _mainWindowViewModel { get; set; }

        internal ErdHook Hook { get; set; }

        public GraceViewViewModel()
        {
            WarpCommand = new WarpCommand(this);
            WarpLastCommand = new WarpLastCommand(this);
            Commands.Add(WarpLastCommand);
            SetGraceCommand = new SetGraceCommand(this);
            ManageAllGraceCommand = new ManageAllGraceCommand(this);
            ManageAllHubsCommand = new ManageAllHubsCommand(this);

            // One view over each list for as long as the tool runs. The lists are filled again every time
            // the game is started, the grouping and the filter are set here once.
            GraceCollectionView = CollectionViewSource.GetDefaultView(GraceViewModel.All);
            GraceCollectionView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(GraceViewModel.Continent)));
            GraceCollectionView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(GraceViewModel.Hub)));
            GraceCollectionView.Filter = FilerGrace;

            HubCollectionView = CollectionViewSource.GetDefaultView(HubViewModel.All);
            HubCollectionView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(HubViewModel.Continent)));
            HubCollectionView.Filter = FilerHub;
        }

        public bool MassChange { get; set; }

        public void UpdateViewModel()
        {
            if (!Setup)
            {
                return;
            }

            // No area is selected while the area search matches nothing
            if (!MassChange && SelectedHubViewModel != null)
            {
                foreach (GraceViewModel grace in SelectedHubViewModel.Graces)
                {
                    grace.Update(Hook.CSFD4VirtualMemoryFlag.IsEventFlagFast(grace.EventFlagID));
                }
            }

            HideDlc = SettingsViewViewModel.Settings.HideDlc;

            LastGraceID = Hook.LastGrace;

            Setup = Hook.Setup;
            Loaded = Hook.Loaded;
        }


        public void ReloadViewModel()
        {
            if (!string.IsNullOrWhiteSpace(GraceFilter))
            {
                return;
            }

            GraceViewModel? graceViewModel =
                GraceViewModel.All.FirstOrDefault(g => g.EntityID + 1000 == Hook.LastGrace);

            if (graceViewModel == null)
            {
                return;
            }

            SelectWithoutSetting(graceViewModel);
        }

        private bool _setup;

        public bool Setup
        {
            get => _setup;
            set => SetField(ref _setup, value);
        }

        private bool _loaded;

        public bool Loaded
        {
            get => _loaded;
            set => SetField(ref _loaded, value);
        }

        public void InitViewModel(ErdHook hook)
        {
            Hook = hook;
            Hook.OnSetup += Hook_OnSetup;
        }

        private void Hook_OnSetup(object? sender, PHEventArgs e)
        {
            List<Continent> continents = Hook.GetContinents();

            // The lists are bound to the view, so they are only touched on its thread. They are static and this
            // runs every time the game is started, so what the last run left in them goes first.
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                SelectWithoutSetting(null);
                SelectedHubViewModel = null;
                LastGraceViewModel = null;
                _lastGraceID = 0;

                GraceViewModel.All.Clear();
                HubViewModel.All.Clear();
                ContinentViewModel.All.Clear();

                foreach (Continent continent in continents)
                {
                    new ContinentViewModel(continent, Hook);
                }

                GraceCollectionView.Refresh();
                GraceCollectionView.MoveCurrentToFirst();
                SelectWithoutSetting(GraceCollectionView.CurrentItem as GraceViewModel);

                HubCollectionView.Refresh();
                HubCollectionView.MoveCurrentToFirst();
                SelectedHubViewModel = HubCollectionView.CurrentItem as HubViewModel;

                Setup = true;
            });
        }

        /// <summary>
        /// Selects a grace in the list without making it the last grace rested at, whatever the quick select
        /// option says. For selections the tool makes itself.
        /// </summary>
        private void SelectWithoutSetting(GraceViewModel? grace)
        {
            _selecting = true;
            try
            {
                SelectedGraceViewModel = grace;
            }
            finally
            {
                _selecting = false;
            }
        }

        private bool _selecting;

        private bool _quickSelectBonfire;

        public bool QuickSelectBonfire
        {
            get => _quickSelectBonfire;
            set => SetField(ref _quickSelectBonfire, value);
        }

        private int _lastGraceID;

        public int LastGraceID
        {
            get => _lastGraceID;
            set
            {
                if (!SetField(ref _lastGraceID, value))
                {
                    return;
                }

                int lastGraceID = LastGraceID - 1000;
                if (lastGraceID == LastGraceViewModel?.EntityID)
                {
                    return;
                }

                GraceViewModel? graceViewModel =
                    GraceViewModel.All.FirstOrDefault(g => g.EntityID == lastGraceID);
                if (graceViewModel != null)
                {
                    LastGraceViewModel = graceViewModel;
                }
            }
        }

        private GraceViewModel? _lastGraceViewModel;

        public GraceViewModel? LastGraceViewModel
        {
            get => _lastGraceViewModel;
            set => SetField(ref _lastGraceViewModel, value);
        }


        private GraceViewModel? _selectedGraceViewModel;

        public GraceViewModel? SelectedGraceViewModel
        {
            get => _selectedGraceViewModel;
            set
            {
                if (!SetField(ref _selectedGraceViewModel, value) || !QuickSelectBonfire)
                {
                    return;
                }

                // Nothing is selected while the search matches nothing, and nothing is written to a game
                // that has no character loaded
                if (value == null || _selecting || !Hook.Setup || !Hook.Loaded)
                {
                    return;
                }

                Hook.LastGrace = value.EntityID + 1000;
                //LastGraceViewModel = SelectedGraceViewModel;
            }
        }

        private HubViewModel? _selectedHubViewModel;

        public HubViewModel? SelectedHubViewModel
        {
            get => _selectedHubViewModel;
            set => SetField(ref _selectedHubViewModel, value);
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

                GraceCollectionView.Refresh();
                HubCollectionView.Refresh();

                // What was selected can be hidden now
                if (SelectedGraceViewModel == null && !GraceCollectionView.IsEmpty)
                {
                    GraceCollectionView.MoveCurrentToFirst();
                    SelectWithoutSetting(GraceCollectionView.CurrentItem as GraceViewModel);
                }

                if (SelectedHubViewModel == null && !HubCollectionView.IsEmpty)
                {
                    HubCollectionView.MoveCurrentToFirst();
                    SelectedHubViewModel = HubCollectionView.CurrentItem as HubViewModel;
                }
            }
        }

        #region Search

        private string _graceFilter = string.Empty;

        public string GraceFilter
        {
            get => _graceFilter;
            set
            {
                if (!SetField(ref _graceFilter, value))
                {
                    return;
                }

                GraceCollectionView.Refresh();

                if (GraceCollectionView.IsEmpty)
                {
                    return;
                }

                GraceCollectionView.MoveCurrentToFirst();
                SelectedGraceViewModel = GraceCollectionView.CurrentItem as GraceViewModel;
            }
        }

        private bool FilerGrace(object obj)
        {
            if (obj is not GraceViewModel grace)
            {
                return false;
            }

            if (HideDlc && grace.Dlc != DlcName.None)
            {
                return false;
            }

            return grace.Name.Contains(GraceFilter, StringComparison.InvariantCultureIgnoreCase);

        }

        private string _hubFilter = string.Empty;

        public string HubFilter
        {
            get => _hubFilter;
            set
            {
                if (!SetField(ref _hubFilter, value))
                {
                    return;
                }

                HubCollectionView.Refresh();
                if (HubCollectionView.IsEmpty)
                {
                    return;
                }

                HubCollectionView.MoveCurrentToFirst();
                SelectedHubViewModel = HubCollectionView.CurrentItem as HubViewModel;
                return;
            }
        }

        private bool FilerHub(object obj)
        {
            if (obj is not HubViewModel hub)
            {
                return false;
            }

            if (HideDlc && hub.Dlc != DlcName.None)
            {
                return false;
            }

            return hub.Name.Contains(HubFilter, StringComparison.InvariantCultureIgnoreCase);

        }

        #endregion
    }
}