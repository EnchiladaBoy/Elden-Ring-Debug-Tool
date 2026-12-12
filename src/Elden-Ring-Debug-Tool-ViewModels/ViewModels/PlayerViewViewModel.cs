using Elden_Ring_Debug_Tool_ViewModels.Commands;
using Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels;
using Erd_Tools;
using Erd_Tools.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;


namespace Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels
{
    [Description("Player View")]
    public class PlayerViewViewModel : ViewModelBase
    {
        internal ErdHook Hook { get; private set; }

        public PlayerViewViewModel()
        {
            GiveRunesCommand = new EditRunesCommand(this, RuneEditKind.Give);
            TakeRunesCommand = new EditRunesCommand(this, RuneEditKind.Take);
            SetRunesCommand = new EditRunesCommand(this, RuneEditKind.Set);
            UndoRunesCommand = new EditRunesCommand(this, RuneEditKind.Undo);
        }


        public void InitViewModel(ErdHook hook)
        {
            Hook = hook;
        }

        private bool _reading = false;

        public void UpdateViewModel()
        {
            _reading = true;
            try
            {
                if (PlayerIns == null && Hook.PlayerIns.Resolve() != IntPtr.Zero)
                    PlayerIns = new EnemyViewModel(new Enemy(Hook.PlayerIns, Hook));

                if (PlayerIns == null) return;

                Name = Hook.Name;
                PlayerIns.UpdateEnemy();
                UpdateRunes();
            }
            finally
            {
                _reading = false;
            }

            // Locks belong to the character they were set on: they stay through a load screen, and go when
            // another character is loaded
            if (AnyLock && !string.IsNullOrEmpty(Name) && Name != _lockedName)
                ClearLocks();

            if (LockHp) PlayerIns.Hp = _lockHpValue;
            if (LockFp) PlayerIns.Fp = _lockFpValue;
            if (LockStam) PlayerIns.Stamina = _lockStamValue;
            if (LockTeam) PlayerIns.TeamType = _lockTeamValue;
            if (LockChr) PlayerIns.ChrType = _lockChrValue;
        }

        /// <summary>
        /// Called when the game closes.
        /// </summary>
        public void ResetViewModel()
        {
            ClearLocks();
            PlayerIns = null;
            UnloadCharacter();
            Runes = null;
            TotalRunes = null;
            RuneStatus = string.Empty;


            _reading = true;
            Name = string.Empty;
            _reading = false;
        }

        #region Runes

        private const string RunesNotSupported =
            "Off: this version of the game handles runes differently from what the tool knows.";

        public ICommand GiveRunesCommand { get; }
        public ICommand TakeRunesCommand { get; }
        public ICommand SetRunesCommand { get; }
        public ICommand UndoRunesCommand { get; }

        /// <summary>
        /// The most runes the game lets a character hold.
        /// </summary>
        public int MaxRunes => ErdHook.MaxRunes;

        private int? _runes;

        /// <summary>
        /// Runes held, as last read from the game. Empty while that is not known.
        /// </summary>
        public int? Runes
        {
            get => _runes;
            private set => SetField(ref _runes, value);
        }

        private uint? _totalRunes;

        /// <summary>
        /// Every rune the character ever gained, as last read from the game. Empty while that is not known.
        /// </summary>
        public uint? TotalRunes
        {
            get => _totalRunes;
            private set => SetField(ref _totalRunes, value);
        }

        private bool _canEditRunes;

        /// <summary>
        /// True while a character is loaded and the game's rune routine is the one the tool knows.
        /// </summary>
        public bool CanEditRunes
        {
            get => _canEditRunes;
            private set => SetField(ref _canEditRunes, value);
        }

        private bool _canUndoRunes;

        /// <summary>
        /// True while the last change to the runes can be taken back.
        /// </summary>
        public bool CanUndoRunes
        {
            get => _canUndoRunes;
            private set => SetField(ref _canUndoRunes, value);
        }

        private int? _runeAmount = 0;

        /// <summary>
        /// The number Give, Take and Set work with. Empty while the box is.
        /// </summary>
        public int? RuneAmount
        {
            get => _runeAmount;
            set => SetField(ref _runeAmount, value);
        }

        private string _runeStatus = string.Empty;

        /// <summary>
        /// What the last change to the runes did, or why it did nothing.
        /// </summary>
        public string RuneStatus
        {
            get => _runeStatus;
            set => SetField(ref _runeStatus, value);
        }

        private void UpdateRunes()
        {
            bool known = Hook.CanEditRunes;
            if (known)
            {
                Runes = Hook.PlayerGameData.Runes;
                TotalRunes = Hook.PlayerGameData.TotalRunes;
                if (RuneStatus == RunesNotSupported) RuneStatus = string.Empty;
            }
            else
            {
                // Where the runes are is only known through the routine: show nothing instead of a guess
                Runes = null;
                TotalRunes = null;
                RuneStatus = RunesNotSupported;
            }

            CanUndoRunes = known && Hook.CanUndoRuneEdit;
            CanEditRunes = known;
        }

        /// <summary>
        /// Called when the character is unloaded: at a loading screen, the main menu, or when the game closes.
        /// A change is not taken back past that point, so that it can never be taken back from another character.
        /// </summary>
        public void UnloadCharacter()
        {
            Hook?.ForgetRuneEdit();
            CanUndoRunes = false;
            CanEditRunes = false;
        }

        /// <summary>
        /// Called by the rune commands with what the hook answered.
        /// </summary>
        internal void ShowRuneEdit(RuneEditKind kind, int amount, ErdHook.RuneEditResult result, ErdHook.RuneEdit edit)
        {
            if (result == ErdHook.RuneEditResult.Success)
            {
                Runes = edit.Runes;
                TotalRunes = edit.Total;
            }

            CanUndoRunes = Hook.CanUndoRuneEdit;
            RuneStatus = DescribeRuneEdit(kind, amount, result, edit);
        }

        private static string Count(long runes) => runes == 1 ? "1 rune" : $"{runes:N0} runes";

        private static string DescribeRuneEdit(RuneEditKind kind, int amount, ErdHook.RuneEditResult result,
            ErdHook.RuneEdit edit)
        {
            switch (result)
            {
                case ErdHook.RuneEditResult.Success:
                    break;
                case ErdHook.RuneEditResult.NotLoaded:
                    return "No character is loaded.";
                case ErdHook.RuneEditResult.NotSupported:
                    return RunesNotSupported;
                case ErdHook.RuneEditResult.InvalidAmount:
                    return $"The amount must be between 0 and {ErdHook.MaxRunes:N0}.";
                case ErdHook.RuneEditResult.UnexpectedValue:
                    return "Nothing changed: the game holds a rune count the tool does not expect.";
                case ErdHook.RuneEditResult.Busy:
                    return "Nothing changed: the game was changing the runes at the same moment. Try again.";
                case ErdHook.RuneEditResult.NothingToUndo:
                    return "There is no change to take back.";
                case ErdHook.RuneEditResult.CannotUndo:
                    return "Nothing changed: the last change can no longer be taken back exactly.";
                default:
                    return "Nothing changed: the runes could not be written.";
            }

            string held = $"Now held: {edit.Runes:N0}.";
            int change = edit.Change;
            switch (kind)
            {
                case RuneEditKind.Give:
                    if (change == amount) return $"Gave {Count(change)}. {held}";
                    return change == 0
                        ? $"Nothing given: {ErdHook.MaxRunes:N0} is the most the game holds."
                        : $"Gave {Count(change)}, not {amount:N0}: {ErdHook.MaxRunes:N0} is the most the game holds.";
                case RuneEditKind.Take:
                    if (-change == amount) return $"Took {Count(-change)}. {held}";
                    return change == 0
                        ? "Nothing taken: there are no runes."
                        : $"Took {Count(-change)}, all there were.";
                case RuneEditKind.Set:
                    if (change == 0) return $"Already at {edit.Runes:N0}.";
                    return change > 0
                        ? $"Set to {edit.Runes:N0} by giving {Count(change)}."
                        : $"Set to {edit.Runes:N0} by taking {Count(-change)}.";
                default:
                    return $"Took back the last change. {held}";
            }
        }

        #endregion

        private bool AnyLock => LockHp || LockFp || LockStam || LockTeam || LockChr;


        /// <summary>
        /// Name of the character the locks were set on.
        /// </summary>
        private string _lockedName = string.Empty;

        private void ClearLocks()
        {
            LockHp = false;
            LockFp = false;
            LockStam = false;
            LockTeam = false;
            LockChr = false;
        }

        private EnemyViewModel? _playerIns;
        public EnemyViewModel? PlayerIns { get => _playerIns; set => SetField(ref _playerIns, value); }

        private string _name = string.Empty;
        public string Name
        {
            get => _name;
            set
            {
                if (SetField(ref _name, value))
                {
                    if (_reading || PlayerIns == null)
                        return;
                    Hook.Name = Name;
                }
            }
        }

        private int _lockHpValue { get; set; }
        private bool _lockHp;
        public bool LockHp
        {
            get => _lockHp;
            set
            {
                // Nothing to lock without a character: locking would pin the value to 0 when one is loaded
                if (value && PlayerIns == null)
                {
                    OnPropertyChanged();
                    return;
                }

                if (SetField(ref _lockHp, value) && value)
                {
                    _lockHpValue = PlayerIns!.Hp;
                    _lockedName = Name;
                }
            }
        }

        private int _lockFpValue { get; set; }
        private bool _lockFp;
        public bool LockFp
        {
            get => _lockFp;
            set
            {
                // Nothing to lock without a character: locking would pin the value to 0 when one is loaded
                if (value && PlayerIns == null)
                {
                    OnPropertyChanged();
                    return;
                }

                if (SetField(ref _lockFp, value) && value)
                {
                    _lockFpValue = PlayerIns!.Fp;
                    _lockedName = Name;
                }
            }
        }

        private int _lockStamValue { get; set; }
        private bool _lockStam;
        public bool LockStam
        {
            get => _lockStam;
            set
            {
                // Nothing to lock without a character: locking would pin the value to 0 when one is loaded
                if (value && PlayerIns == null)
                {
                    OnPropertyChanged();
                    return;
                }

                if (SetField(ref _lockStam, value) && value)
                {
                    _lockStamValue = PlayerIns!.Stamina;
                    _lockedName = Name;
                }
            }
        }

        private byte _lockTeamValue { get; set; }
        private bool _lockTeamBool;
        public bool LockTeam
        {
            get => _lockTeamBool;
            set
            {
                // Nothing to lock without a character: locking would pin the value to 0 when one is loaded
                if (value && PlayerIns == null)
                {
                    OnPropertyChanged();
                    return;
                }

                if (SetField(ref _lockTeamBool, value) && value)
                {
                    _lockTeamValue = PlayerIns!.TeamType;
                    _lockedName = Name;
                }
            }
        }

        private int _lockChrValue { get; set; }
        private bool _lockChrBool;
        public bool LockChr
        {
            get => _lockChrBool;
            set
            {
                // Nothing to lock without a character: locking would pin the value to 0 when one is loaded
                if (value && PlayerIns == null)
                {
                    OnPropertyChanged();
                    return;
                }

                if (SetField(ref _lockChrBool, value) && value)
                {
                    _lockChrValue = PlayerIns!.ChrType;
                    _lockedName = Name;
                }
            }
        }
    }
}
