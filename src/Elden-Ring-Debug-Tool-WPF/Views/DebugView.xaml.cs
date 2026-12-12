using Elden_Ring_Debug_Tool_ViewModels.Attributes;
using Elden_Ring_Debug_Tool_ViewModels.Commands;
using Elden_Ring_Debug_Tool_ViewModels.ViewModels;
using Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Xceed.Wpf.Toolkit;
using static Elden_Ring_Debug_Tool_ViewModels.Attributes.HotKeyParameterAttribute;

namespace Elden_Ring_Debug_Tool_WPF.Views
{
    /// <summary>
    /// Interaction logic for Cheats.xaml
    /// </summary>
    public partial class DebugView : UserControl
    {
        public DebugView()
        {
            InitializeComponent();
        }

        private DebugViewViewModel _debugViewViewModel;

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (DataContext is DebugViewViewModel vm)
            {
                _debugViewViewModel = vm;
            }
        }

        private void TextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is not HotKeyViewModel hotKey)
                return;

            // Alt and F10 arrive as "system" keys, with the real key next to it
            Key key = e.Key switch
            {
                Key.System => e.SystemKey,
                Key.ImeProcessed => e.ImeProcessedKey,
                Key.DeadCharProcessed => e.DeadCharProcessedKey,
                _ => e.Key
            };

            // A hotkey is one key without Alt, Ctrl, Shift or Windows. Keys pressed with one of those belong to
            // Windows or to the window (Alt+Tab, Alt+F4, Shift+Tab), and Tab keeps moving through the window.
            if (Keyboard.Modifiers != ModifierKeys.None
                || key is Key.Tab or Key.None
                    or Key.LeftAlt or Key.RightAlt or Key.LeftCtrl or Key.RightCtrl
                    or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
                return;

            hotKey.Key = key == Key.Escape ? null : key;
            e.Handled = true;
            DG.Focus();
        }

        private void TextBox_MouseEnter(object sender, MouseEventArgs e)
        {
            TextBox textBox = sender as TextBox;

            if (textBox == null)
                return;

            textBox.Background = (Brush)FindResource("RaisedHighBrush");

        }

        private void TextBox_MouseLeave(object sender, MouseEventArgs e)
        {
            TextBox textBox = sender as TextBox;

            if (textBox == null)
                return;

            textBox.ClearValue(BackgroundProperty);

        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is DebugViewViewModel debugViewViewModel)
            {
                var lol = debugViewViewModel.SelectedWeather;

            }
        }

        private void DG_LoadingRowDetails(object sender, DataGridRowDetailsEventArgs e)
        {
            e.Row.DetailsVisibility = Visibility.Hidden;

            HotKeyViewModel hvm = e.Row.DataContext as HotKeyViewModel;
            if (hvm == null)
                return;

            if (!hvm.HasDependencies)
                return;

            StackPanel p = e.DetailsElement as StackPanel;
            if (p == null)
                return;

            foreach ((PropertyInfo Prop, HotKeyParameterAttribute Parameter) dependancy in hvm.HotKeyParameterAttribute)
            {

                DescriptionAttribute? attr = dependancy.Prop.GetCustomAttribute<DescriptionAttribute>();

                if (attr == null)
                    throw new NullReferenceException(nameof(attr));

                e.Row.DetailsVisibility = Visibility.Visible;
                hvm.HasDependencies = true;

                StackPanel p2 = new StackPanel()
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                };

                Label lab = new Label()
                {
                    Content = attr.Description,
                    Margin = new Thickness(0, 0, 10, 0),
                };
                p2.Children.Add(lab);

                Binding bItem = new Binding()
                {
                    Source = hvm.ParentViewModel,
                    Path = new PropertyPath(dependancy.Prop.Name)
                };

                switch (dependancy.Parameter.Type)
                {
                    case ResourceType.ComboBox:
                        ComboBox comboBox = new ComboBox()
                        {
                            DataContext = hvm.ParentViewModel
                        };
                        Binding bSelectedItem = new Binding()
                        {
                            Source = hvm.ParentViewModel,
                            Path = new PropertyPath(dependancy.Parameter.SelectedItemPropertyName)
                        };
                        BindingOperations.SetBinding(comboBox, ComboBox.SelectedValueProperty, bSelectedItem);
                        BindingOperations.SetBinding(comboBox, ComboBox.ItemsSourceProperty, bItem);
                        p2.Children.Add(comboBox);
                        break;
                    case ResourceType.NumericUpDown:
                        IntegerUpDown nud = new IntegerUpDown()
                        {
                            DataContext = hvm.ParentViewModel
                        };
                        BindingOperations.SetBinding(nud, IntegerUpDown.ValueProperty, bItem);
                        p2.Children.Add(nud);
                        break;
                    case ResourceType.DecimalUpDown:
                        DecimalUpDown dud = new DecimalUpDown()
                        {
                            DataContext = hvm.ParentViewModel
                        };
                        BindingOperations.SetBinding(dud, DecimalUpDown.ValueProperty, bItem);
                        p2.Children.Add(dud);
                        break;
                    case ResourceType.TextBox:
                        TextBox textBox = new TextBox()
                        {
                            DataContext = hvm.ParentViewModel
                        };
                        BindingOperations.SetBinding(textBox, TextBox.TextProperty, bItem);
                        p2.Children.Add(textBox);
                        break;
                    default:
                        break;
                }

                p.Children.Add(p2);
            }

        }
    }
}
