using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using Elden_Ring_Debug_Tool_ViewModels.Commands;
using Erd_Tools;
using Erd_Tools.Models.Unlock;

namespace Elden_Ring_Debug_Tool_ViewModels.ViewModels
{
    /// <summary>
    /// The Unlock panel: gives the loaded character one of everything the game lets a player get, unlocks the
    /// sites of grace, the map and the gestures, and sets the runes held to the most there can be.
    /// </summary>
    [Description("Unlock View")]
    public class UnlockViewViewModel : ViewModelBase
    {
        internal ErdHook Hook { get; set; }
        internal SettingsViewViewModel SettingsViewViewModel { get; set; }

        public ICommand UnlockCommand { get; }
        public ICommand CancelUnlockCommand { get; }

        internal CancellationTokenSource? Cts { get; set; }

        /// <summary>The reasons items are left out, each with the items, for the "Not given" list.</summary>
        public ObservableCollection<LeftOutGroup> LeftOut { get; } = new();

        public UnlockViewViewModel()
        {
            UnlockCommand = new UnlockCommand(this);
            CancelUnlockCommand = new CancelUnlockCommand(this);
        }

        public void InitViewModel(ErdHook hook, SettingsViewViewModel settingsViewViewModel)
        {
            Hook = hook;
            SettingsViewViewModel = settingsViewViewModel;
            SettingsViewViewModel.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(SettingsViewViewModel.SpawnUntradeable))
                    OnPropertyChanged(nameof(UntradeableNote));
            };
        }

        public void UpdateViewModel()
        {
            Setup = Hook.Setup;
            Loaded = Setup && Hook.Loaded;
        }

        public void ResetViewModel()
        {
            Loaded = false;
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
            set
            {
                if (SetField(ref _loaded, value))
                    OnPropertyChanged(nameof(Hint));
            }
        }

        private bool _running;
        /// <summary>True while an unlock runs.</summary>
        public bool Running
        {
            get => _running;
            set
            {
                if (SetField(ref _running, value))
                {
                    OnPropertyChanged(nameof(NotRunning));
                    OnPropertyChanged(nameof(Hint));
                }
            }
        }

        public bool NotRunning => !Running;

        /// <summary>The line under the button when nothing has run yet.</summary>
        public string Hint => Running ? "" : Loaded ? "" : "Load a character to unlock.";

        public string UntradeableNote => Everything
            ? "Items other players can't give you are included: \"Everything\" is ticked."
            : SettingsViewViewModel?.SpawnUntradeable ?? true
            ? "Items other players can't give you are included (\"Spawn untradeable items\" is on in Settings)."
            : "Items other players can't give you are left out: \"Spawn untradeable items\" is off in Settings.";

        // ------------------------------------------------------------------ what to unlock

        private bool _weapons = true;
        public bool Weapons { get => _weapons; set => SetField(ref _weapons, value); }

        private bool _armor = true;
        public bool Armor { get => _armor; set => SetField(ref _armor, value); }

        private bool _talismans = true;
        public bool Talismans { get => _talismans; set => SetField(ref _talismans, value); }

        private bool _magic = true;
        public bool Magic { get => _magic; set => SetField(ref _magic, value); }

        private bool _ashesOfWar = true;
        public bool AshesOfWar { get => _ashesOfWar; set => SetField(ref _ashesOfWar, value); }

        private bool _spiritAshes = true;
        public bool SpiritAshes { get => _spiritAshes; set => SetField(ref _spiritAshes, value); }

        private bool _consumables = true;
        public bool Consumables { get => _consumables; set => SetField(ref _consumables, value); }

        private bool _keyItems = true;
        public bool KeyItems { get => _keyItems; set => SetField(ref _keyItems, value); }

        private bool _map = true;
        public bool Map { get => _map; set => SetField(ref _map, value); }

        private bool _graces = true;
        public bool Graces { get => _graces; set => SetField(ref _graces, value); }

        private bool _gestures = true;
        public bool Gestures { get => _gestures; set => SetField(ref _gestures, value); }

        private bool _runes = true;
        public bool Runes { get => _runes; set => SetField(ref _runes, value); }

        private bool _backupSaves = true;
        public bool BackupSaves
        {
            get => _backupSaves;
            set { if (SetField(ref _backupSaves, value)) OnPropertyChanged(nameof(EverythingWithoutBackup)); }
        }

        private bool _everything;
        /// <summary>
        /// Also what the panel normally leaves out: quest items, flasks, cut content, multiplayer-only items, the story
        /// sites of grace. Off by default; the panel shows a warning while it is ticked.
        /// </summary>
        public bool Everything
        {
            get => _everything;
            set
            {
                if (!SetField(ref _everything, value)) return;
                OnPropertyChanged(nameof(UntradeableNote));
                OnPropertyChanged(nameof(EverythingWithoutBackup));
            }
        }

        /// <summary>True while "Everything" is ticked and the backup is not: the warning says so.</summary>
        public bool EverythingWithoutBackup => Everything && !BackupSaves;

        private bool _sendRestToStorage = true;
        /// <summary>When the inventory is full, have the game put the rest in the storage box.</summary>
        public bool SendRestToStorage { get => _sendRestToStorage; set => SetField(ref _sendRestToStorage, value); }

        internal HashSet<UnlockGroup> SelectedGroups()
        {
            HashSet<UnlockGroup> groups = new();
            if (Weapons) groups.Add(UnlockGroup.Weapons);
            if (Armor) groups.Add(UnlockGroup.Armor);
            if (Talismans) groups.Add(UnlockGroup.Talismans);
            if (Magic) groups.Add(UnlockGroup.Magic);
            if (AshesOfWar) groups.Add(UnlockGroup.AshesOfWar);
            if (SpiritAshes) groups.Add(UnlockGroup.SpiritAshes);
            if (Consumables) groups.Add(UnlockGroup.Consumables);
            if (KeyItems) groups.Add(UnlockGroup.KeyItems);
            if (Map) groups.Add(UnlockGroup.Map);
            return groups;
        }

        internal bool AnythingSelected => SelectedGroups().Count > 0 || Graces || Gestures || Runes;

        // ------------------------------------------------------------------ progress and result

        private double _progress;
        /// <summary>0 to 100.</summary>
        public double Progress
        {
            get => _progress;
            set => SetField(ref _progress, value);
        }

        private string _progressText = "";
        public string ProgressText
        {
            get => _progressText;
            set => SetField(ref _progressText, value);
        }

        private string _status = "";
        /// <summary>What the last unlock did.</summary>
        public string Status
        {
            get => _status;
            set
            {
                if (SetField(ref _status, value))
                    OnPropertyChanged(nameof(HasStatus));
            }
        }

        public bool HasStatus => !string.IsNullOrEmpty(Status);

        private string _leftOutSummary = "";
        /// <summary>The header of the "Not given" list.</summary>
        public string LeftOutSummary
        {
            get => _leftOutSummary;
            set
            {
                if (SetField(ref _leftOutSummary, value))
                    OnPropertyChanged(nameof(HasLeftOut));
            }
        }

        public bool HasLeftOut => !string.IsNullOrEmpty(LeftOutSummary);

        internal void ShowLeftOut(IEnumerable<LeftOutItem> items)
        {
            LeftOut.Clear();
            int count = 0;
            foreach (IGrouping<string, LeftOutItem> group in items.GroupBy(i => i.Reason).OrderByDescending(g => g.Count()))
            {
                List<string> names = group.Select(i => i.Name).Distinct().ToList();
                count += names.Count;
                LeftOut.Add(new LeftOutGroup(group.Key, names.Count, string.Join(", ", names)));
            }

            LeftOutSummary = count == 0 ? "" : $"Not given ({count:N0})";
        }
    }

    /// <summary>A reason items are left out, and the items.</summary>
    public record LeftOutGroup(string Reason, int Count, string Names)
    {
        public string Header => $"{Reason} ({Count:N0})";
    }
}
