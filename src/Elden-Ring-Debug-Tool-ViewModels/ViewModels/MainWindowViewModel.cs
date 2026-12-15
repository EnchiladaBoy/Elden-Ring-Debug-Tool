using Erd_Tools;
using System.Windows;
using System.Windows.Media;
using System.Timers;
using System.Diagnostics;
using System.Windows.Input;
using Elden_Ring_Debug_Tool_ViewModels.Commands;
using Octokit;
using System.Reflection;
using Bluegrams.Application;
using System.ComponentModel;
using System.Collections.ObjectModel;
using Elden_Ring_Debug_Tool_ViewModels.Properties;
using Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels;
using Erd_Tools.Models.System.Dlc;
using Application = System.Windows.Application;

namespace Elden_Ring_Debug_Tool_ViewModels.ViewModels
{
    [Description("Main Window")]
    public class MainWindowViewModel : ViewModelBase
    {
        public ErdHook Hook { get; }
        public bool Reading
        {
            get => ErdHook.Reading;
            set => ErdHook.Reading = value;
        }

        private System.Timers.Timer _updateTimer { get; } = new();

        // The repository the update check looks at for the latest release
        private const string UpdateRepoOwner = "EnchiladaBoy";
        private const string UpdateRepoName = "Elden-Ring-Debug-Tool";
        public ICommand OpenGitHubCommand { get; set; }

        public bool ShowWarning
        {
            get => SettingsViewViewModel.ShowWarning;
            set => SettingsViewViewModel.ShowWarning = value;
        }

        private ObservableCollection<ViewModelBase> _viewModels;
        public ObservableCollection<ViewModelBase> ViewModels
        {
            get => _viewModels;
            set => SetField(ref _viewModels, value);
        }

        public MainWindowViewModel()
        {
            // We need to check more than just the window title, since the Japanese version of the game has
            // a different window title. If the title is just "ELDEN RING", we also need to check the process
            // name. Hopefully this doesn't break if people rename their exe.  
            Hook = new ErdHook(5000, 1000, 
                p => p.MainWindowTitle is "ELDEN RING™" 
                     || (p.MainWindowTitle is "ELDEN RING" && p.ProcessName == "eldenring"));
                        Hook.OnSetup += Hook_OnSetup;
            Hook.OnUnhooked += Hook_OnUnhooked;
            Hook.OnSetupFailed += Hook_OnSetupFailed;
            OpenGitHubCommand = new OpenGitHubCommand(this);
            _uri = new Uri($"https://github.com/{UpdateRepoOwner}/{UpdateRepoName}");

            _settingsViewViewModel = new SettingsViewViewModel();
            Hook.LoadTimeout = SettingsViewViewModel.LoadTimeout;
            SettingsViewViewModel.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(SettingsViewViewModel.LoadTimeout))
                    Hook.LoadTimeout = SettingsViewViewModel.LoadTimeout;
            };
            _paramViewViewModel = new ParamViewViewModel();
            _playerViewViewModel = new PlayerViewViewModel();
            _itemGibViewViewModel = new ItemGibViewViewModel();
            _inventoryViewViewModel = new InventoryViewViewModel();
            _debugViewViewModel = new DebugViewViewModel();
            _graceViewViewModel = new GraceViewViewModel();
            _bossViewViewModel = new BossViewViewModel();
            _unlockViewViewModel = new UnlockViewViewModel();
            _hotKeyViewViewModel = new HotKeyViewViewModel();
            _targetViewViewModel = new TargetViewViewModel();
            _gestureViewViewModel = new GestureViewViewModel();
            _miscViewViewModel = new MiscViewViewModel();

            _viewModels = new ObservableCollection<ViewModelBase>();
            ViewModels.Add(this);
            ViewModels.Add(ParamViewViewModel);
            ViewModels.Add(PlayerViewViewModel);
            ViewModels.Add(ItemGibViewViewModel);
            ViewModels.Add(InventoryViewViewModel);
            ViewModels.Add(GraceViewViewModel);
            ViewModels.Add(BossViewViewModel);
            ViewModels.Add(UnlockViewViewModel);
            ViewModels.Add(DebugViewViewModel);
            ViewModels.Add(TargetViewViewModel);
            ViewModels.Add(HotKeyViewViewModel);
            ViewModels.Add(GestureViewViewModel);
            ViewModels.Add(MiscViewViewModel);

            InitAllViewModels();
            Hook.Start();
            Application.Current.MainWindow.Loaded += Load;
            Application.Current.Exit += Dispose;
        }

        public async void Load(object sender, RoutedEventArgs e)
        {
            // The assembly version, not the version of the file on disk: a single file build has no file to ask
            Version exeVersion = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0, 0);

            WindowTitle = $"Elden Ring Debug Tool {exeVersion}";
            EnableAllCtrls(false);

            // Start reading the game first: the update check below can take as long as the network likes
            _updateTimer.Interval = 16;
            _updateTimer.Elapsed += UpdateTimer_Elapsed;
            _updateTimer.Enabled = true;

            try
            {
                GitHubClient gitHubClient = new(new ProductHeaderValue("Elden-Ring-Debug-Tool"));
                Release release = await gitHubClient.Repository.Release.GetLatest(UpdateRepoOwner, UpdateRepoName);
                Version gitVersion = FourParts(Version.Parse(release.TagName.Trim().TrimStart('v', 'V')));
                exeVersion = FourParts(exeVersion);


                if (gitVersion > exeVersion) //Compare latest version to current version
                {
                    Uri = new Uri(release.HtmlUrl);
                    UpdateRequired = true;
                    UpdateInfo = "New version available!";
                }
                else if (gitVersion == exeVersion)
                {
                    UpdateInfo = "App up to date";
                }
                else
                {
                    UpdateInfo = $"Newer than the latest release ({gitVersion})";
                }
            }
            catch (Exception)
            {
                // No network, no release, a tag that is not a version: none of it is worth a message box
                UpdateInfo = "Could not check for updates";
            }
        }

        /// <summary>
        /// 0.8.6 and 0.8.6.0 are the same release, but do not compare as equal while one has three parts.
        /// </summary>
        private static Version FourParts(Version version)
        {
            return new Version(version.Major, version.Minor, Math.Max(version.Build, 0), Math.Max(version.Revision, 0));
        }

        private SettingsViewViewModel _settingsViewViewModel;
        public SettingsViewViewModel SettingsViewViewModel
        {
            get => _settingsViewViewModel;
            set => SetField(ref _settingsViewViewModel, value);
        }

        private ParamViewViewModel _paramViewViewModel;
        public ParamViewViewModel ParamViewViewModel
        {
            get => _paramViewViewModel;
            set => SetField(ref _paramViewViewModel, value);
        }

        private PlayerViewViewModel _playerViewViewModel;
        public PlayerViewViewModel PlayerViewViewModel
        {
            get => _playerViewViewModel;
            set => SetField(ref _playerViewViewModel, value);
        }

        private ItemGibViewViewModel _itemGibViewViewModel;
        public ItemGibViewViewModel ItemGibViewViewModel
        {
            get => _itemGibViewViewModel;
            set => SetField(ref _itemGibViewViewModel, value);
        }

        private InventoryViewViewModel _inventoryViewViewModel;
        public InventoryViewViewModel InventoryViewViewModel
        {
            get => _inventoryViewViewModel;
            set => SetField(ref _inventoryViewViewModel, value);
        }

        private HotKeyViewViewModel _hotKeyViewViewModel;
        public HotKeyViewViewModel HotKeyViewViewModel
        {
            get => _hotKeyViewViewModel;
            set => SetField(ref _hotKeyViewViewModel, value);
        }

        private DebugViewViewModel _debugViewViewModel;
        public DebugViewViewModel DebugViewViewModel
        {
            get => _debugViewViewModel;
            set => SetField(ref _debugViewViewModel, value);
        }

        private TargetViewViewModel _targetViewViewModel;
        public TargetViewViewModel TargetViewViewModel
        {
            get => _targetViewViewModel;
            set => SetField(ref _targetViewViewModel, value);
        }

        private GraceViewViewModel _graceViewViewModel;
        public GraceViewViewModel GraceViewViewModel
        {
            get => _graceViewViewModel;
            set => SetField(ref _graceViewViewModel, value);
        }
        
        private BossViewViewModel _bossViewViewModel;
        public BossViewViewModel BossViewViewModel
        {
            get => _bossViewViewModel;
            set => SetField(ref _bossViewViewModel, value);
        }

        private UnlockViewViewModel _unlockViewViewModel;
        public UnlockViewViewModel UnlockViewViewModel
        {
            get => _unlockViewViewModel;
            set => SetField(ref _unlockViewViewModel, value);
        }

        private GestureViewViewModel _gestureViewViewModel;
        public GestureViewViewModel GestureViewViewModel
        {
            get => _gestureViewViewModel;
            set => SetField(ref _gestureViewViewModel, value);
        }

        private MiscViewViewModel _miscViewViewModel;
        public MiscViewViewModel MiscViewViewModel
        {
            get => _miscViewViewModel;
            set => SetField(ref _miscViewViewModel, value);
        }

        private Uri _uri;
        public Uri Uri
        {
            get => _uri;
            set => SetField(ref _uri, value);
        }

        private string _updateInfo = string.Empty;
        public string UpdateInfo
        {
            get => _updateInfo;
            set => SetField(ref _updateInfo, value);
        }

        private bool _updateRequired = false;
        public bool UpdateRequired
        {
            get => _updateRequired;
            set => SetField(ref _updateRequired, value);
        }

        private string _windowTitle = "Elden Ring Debug Tool";
        public string WindowTitle
        {
            get => _windowTitle;
            set => SetField(ref _windowTitle, value);
        }
        private void Hook_OnSetup(object? sender, PropertyHook.PHEventArgs e)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                ID = Hook.ID;
            });

            if (SettingsViewViewModel.Init)
            {
                return;
            }

            SettingsViewViewModel.Init = true;
            SettingsViewViewModel.HideDlc = !Hook.CSDlc.DlcAvailable(DlcName.ShadowOfTheErdtree);
        }
        private void Hook_OnSetupFailed(object? sender, Exception e)
        {
            ErrorLog.Write(e);
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                MessageBox.Show(
                    $"The tool found the game but could not read it:\n\n{e.Message}\n\n" +
                    $"Nothing will be shown until the game is started again. Details were written to\n{ErrorLog.LogFile}",
                    "Elden Ring Debug Tool", MessageBoxButton.OK, MessageBoxImage.Warning);
            });
        }

        private void Hook_OnUnhooked(object? sender, PropertyHook.PHEventArgs e)
        {

        }
        private void Dispose(object sender, ExitEventArgs e)
        {
            _updateTimer.Stop();
            DebugViewViewModel.Dispose();
            SettingsViewViewModel.Dispose();
            SaveAllTabs();
        }
        private int _updating;

        private void UpdateTimer_Elapsed(object? sender, ElapsedEventArgs e)
        {
            // The timer fires every 16 ms on a pool thread whether or not the last update is done.
            // Skip a tick instead of queueing behind a slow one.
            if (Interlocked.Exchange(ref _updating, 1) == 1) return;

            try
            {
                Application.Current?.Dispatcher.Invoke(UpdateTick);
            }
            catch (Exception ex) when (ex is TaskCanceledException or InvalidOperationException)
            {
                // The app is closing
            }
            finally
            {
                Interlocked.Exchange(ref _updating, 0);
            }
        }

        private void UpdateTick()
        {
            UpdateMainProperties();

            // Before anything else: a hotkey must be given back to Windows when the game is gone, too
            Run(HotKeyViewViewModel.UpdateHotKeys);

            if (!Hook.Hooked)
            {
                // The game was closed: clear what was shown for it
                if (GameLoaded) UnloadGame();
                if (!_gameClosedHandled)
                {
                    // The player panel keeps its locks through load screens, but not past the game
                    Run(PlayerViewViewModel.ResetViewModel);
                    _gameClosedHandled = true;
                }
                return;
            }

            _gameClosedHandled = false;

            if (Hook.Loaded && Hook.Setup)
            {
                // While Reading is set the view models take values from the game and write nothing back,
                // so it must never be left set when an update fails part way
                Reading = true;
                try
                {
                    if (!GameLoaded)
                    {
                        Run(ReloadAllViewModels);
                        GameLoaded = true;
                        EnableAllCtrls(true);
                    }
                    else
                    {
                        UpdateProperties();
                        UpdateAllViewModels();
                    }
                }
                finally
                {
                    Reading = false;
                }
            }
            else if (GameLoaded)
            {
                UnloadGame();
            }
        }

        private bool _gameClosedHandled;

        private void UnloadGame()
        {
            Reading = true;
            try
            {
                UpdateProperties();
                ResetAllViewModels();
                EnableAllCtrls(false);
            }
            finally
            {
                GameLoaded = false;
                Reading = false;
            }
        }

        private void UpdateMainProperties()
        {
            ID = Hook.ID;
            //ViewModel.ParamViewerViewModel.UpdateView();
            //Hook.UpdateMainProperties();
            //ViewModel.UpdateMainProperties();
            //CheckFocused();
            //OnPropertyChanged(nameof(ContentOnline));
            //OnPropertyChanged(nameof(ForegroundOnline));
            //OnPropertyChanged(nameof(GameLoaded));
        }

        private void InitAllViewModels()
        {
            ParamViewViewModel.InitViewModel(Hook);
            PlayerViewViewModel.InitViewModel(Hook);
            ItemGibViewViewModel.InitViewModel(Hook, SettingsViewViewModel);
            InventoryViewViewModel.InitViewModel(Hook, SettingsViewViewModel);
            DebugViewViewModel.InitViewModel(this);
            TargetViewViewModel.InitViewModel(Hook);
            GraceViewViewModel.InitViewModel(Hook);
            BossViewViewModel.InitViewModel(Hook);
            UnlockViewViewModel.InitViewModel(Hook, SettingsViewViewModel);
            GestureViewViewModel.InitViewModel(Hook);
            HotKeyViewViewModel.InitViewModel(this);
            MiscViewViewModel.InitViewModel(Hook);
        }
        private void UpdateProperties()
        {

        }
        private void EnableAllCtrls(bool enable)
        {
        }
        private void ReloadAllViewModels()
        {
            Hook.CSFD4VirtualMemoryFlag.ClearCache();
            GraceViewViewModel.ReloadViewModel();
        }
        private void ResetAllViewModels()
        {
            Run(DebugViewViewModel.ResetViewModel);
            Run(HotKeyViewViewModel.ResetViewModel);
            Run(InventoryViewViewModel.ResetViewModel);
            Run(PlayerViewViewModel.UnloadCharacter);
            Run(BossViewViewModel.ResetViewModel);
            Run(UnlockViewViewModel.ResetViewModel);
            Run(TargetViewViewModel.ResetViewModel);
        }

        /// <summary>
        /// Runs the update of one view model. An error in one must not stop the ones after it, and must not
        /// go unnoticed: the timer this runs on swallows what its handler throws.
        /// </summary>
        private static void Run(Action update)
        {
            try
            {
                update();
            }
            catch (Exception ex)
            {
                ErrorLog.WriteOnce(ex);
            }
        }
        private void UpdateAllViewModels()
        {
            Run(InventoryViewViewModel.UpdateViewModel);
            Run(ItemGibViewViewModel.UpdateViewModel);
            Run(ParamViewViewModel.UpdateViewModel);
            Run(PlayerViewViewModel.UpdateViewModel);
            Run(DebugViewViewModel.UpdateViewModel);
            Run(GraceViewViewModel.UpdateViewModel);
            Run(BossViewViewModel.UpdateViewModel);
            Run(UnlockViewViewModel.UpdateViewModel);
            Run(HotKeyViewViewModel.UpdateViewModel);
            Run(TargetViewViewModel.UpdateViewModel);
            Run(GestureViewViewModel.UpdateViewModel);
            Run(MiscViewViewModel.UpdateViewModel);
        }
        private void SaveAllTabs()
        {
            //SaveHotKeys();
        }


        private void SpawnUndroppable_Checked(object sender, RoutedEventArgs e)
        {
            //DebugItems.UpdateCreateEnabled();
        }

        private string _id = "Not Hooked";
        public string ID
        {
            get => _id;
            set
            {
                if (SetField(ref _id, value))
                {
                    OnPropertyChanged(nameof(ForegroundId));
                    OnPropertyChanged(nameof(Hooked));
                }
            }
        }

        /// <summary>
        /// True while the tool is attached to the game.
        /// </summary>
        public bool Hooked => Hook.Hooked;
        public Brush ForegroundId
        {
            get
            {
                if (Hook.ID != "Not Hooked")
                    return Brushes.GreenYellow;
                return Brushes.IndianRed;
            }
        }
        private bool _loaded;
        public bool GameLoaded
        {
            get => _loaded;
            set
            {
                if (SetField(ref _loaded, value))
                {
                    OnPropertyChanged(nameof(ContentLoaded));
                    OnPropertyChanged(nameof(ForegroundLoaded));
                }
            }
        }
        public string ContentLoaded
        {
            get
            {
                if (GameLoaded)
                    return "Yes";
                return "No";
            }
        }
        public Brush ForegroundLoaded
        {
            get
            {
                if (GameLoaded)
                    return Brushes.GreenYellow;
                return Brushes.IndianRed;
            }
        }
    }
}
