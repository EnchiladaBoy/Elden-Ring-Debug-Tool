using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Input;

namespace Elden_Ring_Debug_Tool_WPF.Converters
{
    internal class KeyToStringConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value == null)
                return "Unbound";

            if (!(value is Key key))
                throw new ArgumentException($"{nameof(value)} is not a Key");

            return key.ToString();
        }

        public object? ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not string s)
                return Binding.DoNothing;

            if (s == "Unbound")
                return null;

            // Text that is not the name of a key changes nothing
            return Enum.TryParse(s, out Key key) && key != Key.None ? key : Binding.DoNothing;

        }
    }
}
