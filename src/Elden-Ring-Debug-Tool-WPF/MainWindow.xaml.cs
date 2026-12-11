using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Elden_Ring_Debug_Tool_WPF.Windows;

namespace Elden_Ring_Debug_Tool_WPF
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            SourceInitialized += (_, _) =>
                (PresentationSource.FromVisual(this) as HwndSource)?.AddHook(WindowProc);
            StateChanged += (_, _) => UpdateFrame();

            if (!MainWindowViewModel.ShowWarning)
                return;

            DebugWarning warning = new(MainWindowViewModel)
            {
                Title = "Online Warning",
                Width = 380,
                Height = 290
            };
            warning.ShowDialog();
        }

        /// <summary>
        /// A maximized window fills its part of the screen, so it has no frame of its own.
        /// </summary>
        private void UpdateFrame()
        {
            BorderThickness = new Thickness(WindowState == WindowState.Maximized ? 0 : 1);
        }

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MainWindowClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Maximize_Click(object? sender, RoutedEventArgs? e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        private void UIElement_OnMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed) return;

            if (WindowState == WindowState.Maximized)
            {
                // Dragging the title bar of a maximized window restores it under the cursor
                double percentHorizontal = e.GetPosition(this).X / ActualWidth;
                double targetHorizontal = RestoreBounds.Width * percentHorizontal;
                double percentVertical = e.GetPosition(this).Y / ActualHeight;
                double targetVertical = RestoreBounds.Height * percentVertical;

                // The cursor position is in pixels, Left and Top are in WPF units
                Point cursor = PointToScreen(e.GetPosition(this));
                PresentationSource? source = PresentationSource.FromVisual(this);
                if (source?.CompositionTarget != null)
                    cursor = source.CompositionTarget.TransformFromDevice.Transform(cursor);

                WindowState = WindowState.Normal;
                Left = cursor.X - targetHorizontal;
                Top = cursor.Y - targetVertical;
            }

            try
            {
                DragMove();
            }
            catch (InvalidOperationException)
            {
                // The button was released between the check above and the call
            }
        }

        private void UIElement_OnMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left && e.ClickCount == 2)
                Maximize_Click(null, null);
        }

        #region Maximized size

        // A window without the standard frame is maximized over the whole screen, taskbar included. Windows asks
        // how large the maximized window may be; the answer given here is the work area of the screen the
        // window is on.

        private const int WM_GETMINMAXINFO = 0x0024;
        private const uint MONITOR_DEFAULTTONEAREST = 2;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MINMAXINFO
        {
            public POINT Reserved;
            public POINT MaxSize;
            public POINT MaxPosition;
            public POINT MinTrackSize;
            public POINT MaxTrackSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MONITORINFO
        {
            public int Size;
            public RECT Monitor;
            public RECT Work;
            public uint Flags;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);

        private static IntPtr WindowProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg != WM_GETMINMAXINFO) return IntPtr.Zero;

            IntPtr monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
            MONITORINFO info = new() { Size = Marshal.SizeOf<MONITORINFO>() };
            if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info)) return IntPtr.Zero;

            MINMAXINFO minMax = Marshal.PtrToStructure<MINMAXINFO>(lParam);
            minMax.MaxPosition.X = info.Work.Left - info.Monitor.Left;
            minMax.MaxPosition.Y = info.Work.Top - info.Monitor.Top;
            minMax.MaxSize.X = info.Work.Right - info.Work.Left;
            minMax.MaxSize.Y = info.Work.Bottom - info.Work.Top;
            Marshal.StructureToPtr(minMax, lParam, false);

            // Not marked as handled: WPF still fills in the smallest size from MinWidth and MinHeight
            return IntPtr.Zero;
        }

        #endregion
    }
}
