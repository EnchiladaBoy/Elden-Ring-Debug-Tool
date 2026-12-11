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

            if (LockHp) PlayerIns.Hp = _lockHpValue;
            if (LockFp) PlayerIns.Fp = _lockFpValue;
            if (LockStam) PlayerIns.Stamina = _lockStamValue;
            if (LockTeam) PlayerIns.TeamType = _lockTeamValue;
            if (LockChr) PlayerIns.ChrType = _lockChrValue;
        }

        /// <summary>
        /// Called when the character is unloaded or the game closes. Locks must not carry over to the next
        /// character that is loaded.
        /// </summary>
        public void ResetViewModel()
        {
            LockHp = false;
            LockFp = false;
            LockStam = false;
            LockTeam = false;
            LockChr = false;
            PlayerIns = null;

            _reading = true;
            Name = string.Empty;
            _reading = false;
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
                    _lockHpValue = PlayerIns!.Hp;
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
                    _lockFpValue = PlayerIns!.Fp;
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
                    _lockStamValue = PlayerIns!.Stamina;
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
                    _lockTeamValue = PlayerIns!.TeamType;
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
                    _lockChrValue = PlayerIns!.ChrType;
            }
        }
    }
}
