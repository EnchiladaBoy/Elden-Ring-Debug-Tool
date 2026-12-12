using Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels;
using Erd_Tools;
using Erd_Tools.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels
{
    [Description("Player View")]
    public class PlayerViewViewModel : ViewModelBase
    {
        internal ErdHook Hook { get; private set; }

        public PlayerViewViewModel() { }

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

            _reading = true;
            Name = string.Empty;
            _reading = false;
        }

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
