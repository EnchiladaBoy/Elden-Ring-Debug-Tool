using System.ComponentModel;
using Elden_Ring_Debug_Tool_ViewModels.ViewModels;
using Erd_Tools;
using Erd_Tools.Models.Unlock;
using Erd_Tools.Utils;

namespace Elden_Ring_Debug_Tool_ViewModels.Commands
{
    /// <summary>
    /// Runs the Unlock panel: backs the saves up, then sets the runes, unlocks the sites of grace and the gestures,
    /// and gives the items, in that order, so that a run stopped by a full inventory has done the rest.
    /// </summary>
    [Description("Unlock Everything")]
    public class UnlockCommand : AsyncCommandBase
    {
        private UnlockViewViewModel _vm { get; }
        private ErdHook _hook => _vm.Hook;

        public UnlockCommand(UnlockViewViewModel vm)
        {
            _vm = vm;
            _vm.PropertyChanged += Vm_PropertyChanged;
        }

        public override bool CanExecute(object? parameter)
        {
            return _hook is { Setup: true, Loaded: true } && !_vm.Running && base.CanExecute(parameter);
        }

        /// <summary>What one run is asked to do, read on the thread of the panel.</summary>
        private record Request(HashSet<UnlockGroup> Groups, bool Graces, bool Gestures, bool Runes, bool Backup, bool IncludeUntradeable);

        public override async Task ExecuteAsync(object? parameter)
        {
            if (!CanExecute(parameter))
                return;

            if (!_vm.AnythingSelected)
            {
                _vm.Status = "Nothing is ticked.";
                return;
            }

            Request request = new(_vm.SelectedGroups(), _vm.Graces, _vm.Gestures, _vm.Runes, _vm.BackupSaves,
                _vm.SettingsViewViewModel?.SpawnUntradeable ?? true);

            CancellationTokenSource cts = new();
            _vm.Cts = cts;
            _vm.Running = true;
            _vm.Status = "";
            _vm.Progress = 0;
            _vm.ProgressText = "Starting";
            _vm.ShowLeftOut(Array.Empty<LeftOutItem>());
            try
            {
                List<LeftOutItem> leftOut = new();
                string status = await Task.Run(() => Run(request, leftOut, cts.Token));
                _vm.ShowLeftOut(leftOut);
                _vm.Status = status;
            }
            catch (Exception ex)
            {
                ErrorLog.Write(ex);
                _vm.Status = $"Stopped by an error: {ex.Message}";
            }
            finally
            {
                _vm.Cts = null;
                cts.Dispose();
                _vm.ProgressText = "";
                _vm.Running = false;
            }
        }

        private void Report(double progress, string text)
        {
            System.Windows.Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                _vm.Progress = progress;
                _vm.ProgressText = text;
            });
        }

        private string Run(Request request, List<LeftOutItem> leftOut, CancellationToken token)
        {
            string? backupFolder = null;
            if (request.Backup)
            {
                Report(0, "Backing up the saves");
                try
                {
                    backupFolder = SaveBackup.Backup();
                }
                catch (Exception ex)
                {
                    return $"Nothing changed: the saves could not be backed up ({ex.Message}). " +
                           "Untick \"Back up my saves first\" to unlock without a backup.";
                }
            }

            bool dlc = _hook.HasShadowOfTheErdtree;
            List<string> done = new();
            List<string> problems = new();

            if (request.Runes && !token.IsCancellationRequested)
            {
                Report(0, "Runes");
                ErdHook.RuneEditResult result = _hook.SetRunes(ErdHook.MaxRunes, out _);
                if (result == ErdHook.RuneEditResult.Success)
                    done.Add($"runes set to {ErdHook.MaxRunes:N0}");
                else
                    problems.Add($"the runes were not changed ({result})");
            }

            if (request.Graces && !token.IsCancellationRequested)
            {
                Report(0, "Sites of grace");
                int graces = _hook.UnlockGraces(dlc, token);
                done.Add(graces == 1 ? "1 site of grace" : $"{graces:N0} sites of grace");
                leftOut.AddRange(_hook.GracesLeftOut());
            }

            if (request.Gestures && !token.IsCancellationRequested)
            {
                Report(0, "Gestures");
                int gestures = _hook.UnlockGestures(_hook.GestureGameData.GetGestures());
                done.Add(gestures == 1 ? "1 gesture" : $"{gestures:N0} gestures");
            }

            if (request.Groups.Count > 0 && !token.IsCancellationRequested)
            {
                Report(0, "Working out what to give");
                UnlockPlan plan = _hook.PlanUnlock(new UnlockOptions
                {
                    Groups = request.Groups,
                    HasDlc = dlc,
                    IncludeUntradeable = request.IncludeUntradeable,
                });
                leftOut.AddRange(plan.LeftOut);

                int total = plan.Items.Count;
                Report(0, total == 0 ? "" : $"Giving items: 0 of {total:N0}");
                ErdHook.UnlockGiveResult given = _hook.GiveUnlockItems(plan.Items, UnlockData.BuiltIn.ExtraFlags,
                    n => Report(100.0 * n / total, $"Giving items: {n:N0} of {total:N0}"), token);

                // Tutorial notes the character already had: mark them as given, as the game does when it gives one
                if (request.Groups.Contains(UnlockGroup.KeyItems))
                    _hook.MarkHeldNotes(UnlockData.BuiltIn.NoteFlags);

                // Skipped: the game gave them itself during the run
                int alreadyThere = plan.AlreadyHeld + given.Skipped;
                string held = alreadyThere == 0 ? "" : $" ({alreadyThere:N0} already there)";
                switch (given.Stop)
                {
                    case ErdHook.UnlockStop.Done:
                        done.Insert(0, (given.Given == 1 ? "1 item" : $"{given.Given:N0} items") + held);
                        break;
                    case ErdHook.UnlockStop.InventoryFull:
                        return Finish($"Stopped with the inventory nearly full: gave {given.Handled:N0} of {total:N0} items. " +
                                      "Move items to the storage box at a site of grace and press Unlock again for the rest.",
                            done, problems, backupFolder);
                    case ErdHook.UnlockStop.NotLoaded:
                        return Finish($"Stopped: the character was unloaded after {given.Handled:N0} of {total:N0} items.",
                            done, problems, backupFolder);
                    case ErdHook.UnlockStop.Cancelled:
                        return Finish($"Cancelled after {given.Handled:N0} of {total:N0} items.", done, problems, backupFolder);
                }
            }

            if (token.IsCancellationRequested)
                return Finish("Cancelled.", done, problems, backupFolder);

            Report(100, "");
            return Finish("Done.", done, problems, backupFolder);
        }

        private static string Finish(string headline, List<string> done, List<string> problems, string? backupFolder)
        {
            List<string> parts = new() { headline };
            if (done.Count > 0)
                parts.Add("Unlocked: " + string.Join(", ", done) + ".");
            if (problems.Count > 0)
                parts.Add("But " + string.Join(", and ", problems) + ".");
            if (backupFolder != null)
                parts.Add($"Saves backed up to \"{backupFolder}\".");
            parts.Add("The game keeps the changes at its next autosave.");
            return string.Join(" ", parts);
        }

        private void Vm_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(UnlockViewViewModel.Setup)
                or nameof(UnlockViewViewModel.Loaded)
                or nameof(UnlockViewViewModel.Running))
            {
                OnCanExecuteChanged();
            }
        }
    }

    /// <summary>
    /// Stops a running unlock between two calls of the game's routine.
    /// </summary>
    [Description("Cancel Unlock")]
    public class CancelUnlockCommand : CommandBase
    {
        private UnlockViewViewModel _vm { get; }

        public CancelUnlockCommand(UnlockViewViewModel vm)
        {
            _vm = vm;
            _vm.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(UnlockViewViewModel.Running))
                    OnCanExecuteChanged();
            };
        }

        public override bool CanExecute(object? parameter) => _vm.Running && base.CanExecute(parameter);

        public override void Execute(object? parameter)
        {
            try
            {
                _vm.Cts?.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // The run has just ended
            }
        }
    }
}
