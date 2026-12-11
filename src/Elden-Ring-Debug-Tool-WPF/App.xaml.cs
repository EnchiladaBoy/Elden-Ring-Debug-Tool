using Bluegrams.Application;
using SoulsFormats;
using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using Erd_Tools;
using Elden_Ring_Debug_Tool_ViewModels;
using System.Collections;

namespace Elden_Ring_Debug_Tool_WPF
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public App()
        {
            string[] args = Environment.GetCommandLineArgs();
#if DEBUG
            //args = new[] { "", @"path\to\debug\file" };
#endif
            if (args.Length > 1)
                ProcessRegulationAndExit(args);

            //Global
            AppDomain.CurrentDomain.UnhandledException += GlobalExceptionHandler;

            //WPF specific - setting this event as handled can prevent crashes
            Dispatcher.UnhandledException += WpfExceptionHandler;
        }

        private void ProcessRegulationAndExit(string[] args)
        {
            byte[] buffer = new byte[4];
            using (FileStream fs = File.OpenRead(args[1]))
            {
                fs.Read(buffer, 0, buffer.Length);
            }

            if (CheckIfPossiblyEncrypted(buffer))
            {
                BND4 decryptedReg = SFUtil.DecryptERRegulation(args[1]);
                decryptedReg.Write($"{args[1]}.decrypted");
                MessageBox.Show("Regulation file decrypted", "BND Decrypted", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else if (BND4.IsRead(args[1], out BND4 bnd))
            {
                string regulationName = $"{Path.GetDirectoryName(args[1])}\\regulation.bin";
                if (!File.Exists($"{regulationName}.PreEncrypt.bak"))
                    File.Copy(args[1], $"{regulationName}.PreEncrypt.bak");

                SFUtil.EncryptERRegulation(regulationName, bnd);
                MessageBox.Show("Regulation file encrypted", "BND Encrypted", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("Drag a regulation bin onto this exe to encrypt or decrypt it.", "Elden Ring Debug Tool Command Line Help", MessageBoxButton.OK, MessageBoxImage.Information);
            }

            Environment.Exit(0);
        }

        private bool CheckIfPossiblyEncrypted(byte[] buffer)
        {
            string magic = Encoding.ASCII.GetString(buffer);
            return magic != "BND4" && magic != "DCX\0";
        }

        void GlobalExceptionHandler(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception exception)
                ErrorLog.Write(exception);
        }

        private void WpfExceptionHandler(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            bool firstTime = ErrorLog.WriteOnce(e.Exception);

            // Without a window there is nothing to keep running
            if (MainWindow == null || !MainWindow.IsLoaded)
                return;

            // An error in one button or one value should not take the whole tool, and what it was doing in the
            // game, down with it
            e.Handled = true;

            // Say it once, not for every repeat of the same error
            if (firstTime)
            {
                MessageBox.Show(
                    $"Something went wrong:\n\n{e.Exception.Message}\n\nThe tool keeps running. Details were written to\n{ErrorLog.LogFile}",
                    "Elden Ring Debug Tool", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
