using System.Windows;
using System.Windows.Input;
using Erd_Tools;
using mrousavy;

namespace Elden_Ring_Debug_Tool_ViewModels.Managers
{
    internal class WindowsRegisteredMultiHotKeyManager : IHotKeyManager
    {
        private ErdHook _hook { get; }

        private Dictionary<Key, List<ICommand>> _hotkeyDictionary { get; }
        private List<HotKey> _hotkeyList { get; }

        /// <summary>
        /// The keys are registered with Windows right now.
        /// </summary>
        private bool _registered;

        /// <summary>
        /// The bindings changed since the keys were registered.
        /// </summary>
        private bool _changed;

        public WindowsRegisteredMultiHotKeyManager(ErdHook hook)
        {
            _hook = hook;
            _hotkeyDictionary = new Dictionary<Key, List<ICommand>>();
            _hotkeyList = new List<HotKey>();
        }

        public void AddHotKey(Key key, ICommand command)
        {
            if (!_hotkeyDictionary.TryGetValue(key, out List<ICommand>? commands))
            {
                commands = new List<ICommand>();
                _hotkeyDictionary.Add(key, commands);
            }

            if (!commands.Contains(command)) commands.Add(command);
            _changed = true;
        }

        private void HotKeyPressed(HotKey obj)
        {
            // The key can have been unbound after it was registered
            if (!_hotkeyDictionary.TryGetValue(obj.Key, out List<ICommand>? commands)) return;

            foreach (ICommand command in commands.ToArray())
            {
                if (command.CanExecute(null))
                    command.Execute(null);
            }
        }

        public void RemoveHotKey(Key key, ICommand command)
        {
            if (!_hotkeyDictionary.TryGetValue(key, out List<ICommand>? commands)) return;

            commands.Remove(command);
            if (commands.Count == 0)
            {
                _hotkeyDictionary.Remove(key);
            }

            _changed = true;
        }

        private bool _enableHotKeys { get; set; }

        public void SetHotKeyEnable(bool enable)
        {
            _enableHotKeys = enable;
        }

        public void Update()
        {
            // A registered key is taken away from every other program, so the keys are only held while a character
            // is loaded and the game has the focus
            bool wanted = _enableHotKeys && _hotkeyDictionary.Count > 0 && _hook.Hooked && _hook.Loaded && _hook.Focused;

            if (_registered && (!wanted || _changed))
                UnregisterHotKeys();

            if (wanted && !_registered)
                RegisterHotKeys();
        }

        private void RegisterHotKeys()
        {
            Window? window = Application.Current?.MainWindow;
            if (window == null) return;

            foreach (Key key in _hotkeyDictionary.Keys)
            {
                try
                {
                    _hotkeyList.Add(new HotKey(ModifierKeys.None, key, window, HotKeyPressed));
                }
                catch (Exception)
                {
                    // Another program holds the key, or it is not a key Windows can register. The other keys still work.
                }
            }

            _registered = true;
            _changed = false;
        }

        private void UnregisterHotKeys()
        {
            foreach (HotKey hotKey in _hotkeyList)
            {
                try
                {
                    hotKey.Dispose();
                }
                catch (Exception)
                {
                    // Nothing to do about a key Windows will not give back
                }
            }

            _hotkeyList.Clear();
            _registered = false;
        }
    }
}
