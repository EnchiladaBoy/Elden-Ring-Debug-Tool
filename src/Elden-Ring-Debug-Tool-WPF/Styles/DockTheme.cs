using System;
using AvalonDock.Themes;

namespace Elden_Ring_Debug_Tool_WPF.Styles
{
    /// <summary>
    /// The docking panels in the colours of the tool. The colours are in DockTheme.xaml.
    /// </summary>
    public class DockTheme : Theme
    {
        public override Uri GetResourceUri()
        {
            return new Uri("/Elden-Ring-Debug-Tool-WPF;component/Styles/DockTheme.xaml", UriKind.Relative);
        }
    }
}
