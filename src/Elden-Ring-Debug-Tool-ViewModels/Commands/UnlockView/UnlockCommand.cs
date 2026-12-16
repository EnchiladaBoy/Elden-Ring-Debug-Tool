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
        private record Request(HashSet<UnlockGroup> Groups, bool Graces, bool Gestures, bool Runes, bool Backup, bool IncludeUntradeable,
            bool SendRestToStorage, bool Everything);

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
                _vm.SettingsViewViewModel?.SpawnUntradeable ?? true, _vm.SendRestToStorage, _vm.Everything);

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
                int graces = _hook.UnlockGraces(dlc, token, request.Everything);
                done.Add(graces == 1 ? "1 site of grace" : $"{graces:N0} sites of grace");
                leftOut.AddRange(_hook.GracesLeftOut(request.Everything));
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
                    Everything = request.Everything,
                });
                leftOut.AddRange(plan.LeftOut);

                int total = plan.Items.Count;
                Report(0, total == 0 ? "" : $"Giving items: 0 of {total:N0}");
                ErdHook.UnlockGiveResult given = _hook.GiveUnlockItems(plan.Items, UnlockData.BuiltIn.ExtraFlags,
                    n => Report(100.0 * n / total, $"Giving items: {n:N0} of {total:N0}"), token,
                    request.SendRestToStorage ? ErdHook.UnlockStorage.From(UnlockData.BuiltIn) : null);

                // Tutorial notes the character already had: mark them as given, as the game does when it gives one
                if (request.Groups.Contains(UnlockGroup.KeyItems))
                    _hook.MarkHeldNotes(UnlockData.BuiltIn.NoteFlags);

                // Skipped: the game gave them itself during the run
                int alreadyThere = plan.AlreadyHeld + given.Skipped;
                List<string> notes = new();
                if (alreadyThere > 0) notes.Add($"{alreadyThere:N0} already there");
                if (given.InStorage > 0) notes.Add($"{given.InStorage:N0} went to the storage box");
                string held = notes.Count == 0 ? "" : $" ({string.Join("; ", notes)})";
                string stillToGive = DescribeRemaining(plan, given.NotGiven);

                // When the rest went to the storage box, the inventory should have its free slots again
                if (given.FreeSlotsLeft is int free && free < ErdHook.UnlockFreeSlots)
                    problems.Add($"the inventory has {(free <= 0 ? "no free slot" : free == 1 ? "only 1 free slot" : $"only {free} free slots")} left: " +
                                 "move a few items to the storage box, so that the game has room for quest items such as letters");

                switch (given.Stop)
                {
                    case ErdHook.UnlockStop.Done when given.Waiting > 0:
                        done.Insert(0, (given.Given == 1 ? "1 item" : $"{given.Given:N0} items") + held);
                        return Finish($"Done, except for items that wait for room in the inventory, as the storage box does not take them: {stillToGive}. " +
                                      "Move items to the storage box at a site of grace and press Unlock again for them.",
                            done, problems, backupFolder);
                    case ErdHook.UnlockStop.Done:
                        done.Insert(0, (given.Given == 1 ? "1 item" : $"{given.Given:N0} items") + held);
                        break;
                    case ErdHook.UnlockStop.InventoryFull:
                        return Finish($"Stopped with the inventory nearly full: gave {given.Given:N0} of {total:N0} items{held}. " +
                                      $"Still to give: {stillToGive}. " +
                                      "Move items to the storage box at a site of grace and press Unlock again for the rest.",
                            done, problems, backupFolder);
                    case ErdHook.UnlockStop.StorageFull:
                        return Finish($"Stopped with the inventory full and the storage box nearly full: gave {given.Given:N0} of {total:N0} items{held}. " +
                                      $"Still to give: {stillToGive}. Make room and press Unlock again for the rest.",
                            done, problems, backupFolder);
                    case ErdHook.UnlockStop.StorageRefused:
                        return Finish($"Stopped with the inventory nearly full: gave {given.Given:N0} of {total:N0} items{held}. " +
                                      "The game did not put the rest in the storage box, so the panel took back what it had put in the last free slots. " +
                                      $"Still to give: {stillToGive}. " +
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

        /// <summary>What a run that stopped after <paramref name="handled"/> items has left to give, group by group.</summary>
        public static string DescribeRemaining(UnlockPlan plan, int handled) => Describe(plan.Remaining(handled));

        /// <summary>These items of a plan (positions in its list), group by group.</summary>
        public static string DescribeRemaining(UnlockPlan plan, IEnumerable<int> positions) => Describe(plan.Remaining(positions));

        private static string Describe(IEnumerable<(UnlockGroup Group, int Count)> groups) =>
            string.Join(", ", groups.Select(r => $"{r.Count:N0} {GroupNoun(r.Group, r.Count)}"));

        private static string GroupNoun(UnlockGroup group, int count) => group switch
        {
            UnlockGroup.Weapons => count == 1 ? "weapon or shield" : "weapons and shields",
            UnlockGroup.Armor => count == 1 ? "piece of armor" : "pieces of armor",
            UnlockGroup.Talismans => count == 1 ? "talisman" : "talismans",
            UnlockGroup.Magic => count == 1 ? "sorcery or incantation" : "sorceries and incantations",
            UnlockGroup.AshesOfWar => count == 1 ? "Ash of War" : "Ashes of War",
            UnlockGroup.SpiritAshes => count == 1 ? "spirit ash" : "spirit ashes",
            UnlockGroup.Consumables => count == 1 ? "consumable or material" : "consumables and materials",
            UnlockGroup.KeyItems => count == 1 ? "key item, cookbook or note" : "key items, cookbooks and notes",
            UnlockGroup.Map => count == 1 ? "map" : "maps",
            _ => "items",
        };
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
