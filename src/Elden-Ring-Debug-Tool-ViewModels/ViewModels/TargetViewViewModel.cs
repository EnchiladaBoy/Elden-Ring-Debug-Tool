using Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels;
using Erd_Tools;
using Erd_Tools.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Elden_Ring_Debug_Tool_ViewModels.ViewModels
{
    [Description("Target View")]
    public class TargetViewViewModel : ViewModelBase
    {
        internal ErdHook Hook { get; private set; }

        public TargetViewViewModel()
        {
        }

        public void InitViewModel(ErdHook hook)
        {
            Hook = hook;
        }

        public void UpdateViewModel()
        {
            if (TargetEnemy?.Hp == 0 || (Hook.CurrentTargetHandle == -1 && !LockTarget))
            {
                ResetViewModel();
            }

            if (Hook.CurrentTargetHandle != -1 && Hook.CurrentTargetHandle != TargetEnemy?.Handle && !(LockTarget && TargetEnemy != null))
            {
                Enemy? enemy = Hook.GetTarget();
                if (enemy != null)
                    TargetEnemy = new EnemyViewModel(enemy);
            }

            if (TargetEnemy == null) return;

            TargetEnemy.UpdateEnemy();

            if (LockHp) TargetEnemy.Hp = _lockHpValue;
            if (LockFp) TargetEnemy.Fp = _lockFpValue;
            if (LockStam) TargetEnemy.Stamina = _lockStamValue;
        }

        /// <summary>
        /// Forgets the enemy and its locks. Also called when the character is unloaded or the game closes: the
        /// enemy is an address in the game, and nothing may be written to it once the game has let go of it.
        /// </summary>
        public void ResetViewModel()
        {
            LockHp = false;
            LockFp = false;
            LockStam = false;
            LockTarget = false;
            TargetEnemy = null;
        }

        private bool _lockTarget;
        public bool LockTarget
        {
            get => _lockTarget;
            set => SetField(ref _lockTarget, value);
        }

        private EnemyViewModel? _targetEnemy;
        public EnemyViewModel? TargetEnemy
        {
            get => _targetEnemy;
            set => SetField(ref _targetEnemy, value);
        }

        private int _lockHpValue { get; set; }
        private bool _lockHp;
        public bool LockHp
        {
            get => _lockHp;
            set
            {
                // Nothing to lock without an enemy: locking would pin the value to 0 when one is loaded
                if (value && TargetEnemy == null)
                {
                    OnPropertyChanged();
                    return;
                }

                if (SetField(ref _lockHp, value) && value)
                    _lockHpValue = TargetEnemy!.Hp;
            }
        }

        private int _lockFpValue { get; set; }
        private bool _lockFp;
        public bool LockFp
        {
            get => _lockFp;
            set
            {
                // Nothing to lock without an enemy: locking would pin the value to 0 when one is loaded
                if (value && TargetEnemy == null)
                {
                    OnPropertyChanged();
                    return;
                }

                if (SetField(ref _lockFp, value) && value)
                    _lockFpValue = TargetEnemy!.Fp;
            }
        }

        private int _lockStamValue { get; set; }
        private bool _lockStam;
        public bool LockStam
        {
            get => _lockStam;
            set
            {
                // Nothing to lock without an enemy: locking would pin the value to 0 when one is loaded
                if (value && TargetEnemy == null)
                {
                    OnPropertyChanged();
                    return;
                }

                if (SetField(ref _lockStam, value) && value)
                    _lockStamValue = TargetEnemy!.Stamina;
            }
        }
    }
}
