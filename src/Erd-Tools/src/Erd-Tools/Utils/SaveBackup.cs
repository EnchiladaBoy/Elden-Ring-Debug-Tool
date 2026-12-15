using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Erd_Tools.Utils
{
    /// <summary>
    /// Copies the game's save files to a folder of their own, before the tool makes a large change.
    /// </summary>
    public static class SaveBackup
    {
        /// <summary>
        /// Where the game keeps its saves: one folder per Steam account in %APPDATA%\EldenRing.
        /// </summary>
        public static string DefaultSaveRoot =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EldenRing");

        /// <summary>
        /// The save files of the game and of Seamless Coop, and the copies the game keeps of them.
        /// </summary>
        public static bool IsSaveFile(string fileName)
        {
            string name = fileName.ToLowerInvariant();
            return name.EndsWith(".sl2") || name.EndsWith(".co2") || name.EndsWith(".bak");
        }

        /// <summary>
        /// Copies every save file of every account folder to a new folder named after the time, in the
        /// "Save backups" folder next to the tool. Returns the new folder. Throws if there is no save file, or if
        /// a file could not be copied; the copies made so far are left in place.
        /// </summary>
        public static string Backup(string? saveRoot = null, string? backupRoot = null, DateTime? now = null)
        {
            saveRoot ??= DefaultSaveRoot;
            backupRoot ??= Path.Combine(Util.ExeDir, "Save backups");

            List<(string Source, string Relative)> files = new();
            if (Directory.Exists(saveRoot))
            {
                foreach (string folder in Directory.GetDirectories(saveRoot))
                {
                    foreach (string file in Directory.GetFiles(folder))
                    {
                        if (IsSaveFile(Path.GetFileName(file)))
                            files.Add((file, Path.Combine(Path.GetFileName(folder), Path.GetFileName(file))));
                    }
                }
            }

            if (files.Count == 0)
                throw new FileNotFoundException($"No save files were found in {saveRoot}.");

            string stamp = (now ?? DateTime.Now).ToString("yyyy-MM-dd HHmmss", CultureInfo.InvariantCulture);
            string target = Path.Combine(backupRoot, stamp);
            for (int i = 2; Directory.Exists(target); i++)
                target = Path.Combine(backupRoot, $"{stamp} ({i})");

            foreach ((string source, string relative) in files)
            {
                string destination = Path.Combine(target, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);

                // The game can have the file open: read it the way that lets the game go on writing
                using FileStream input = new(source, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using FileStream output = new(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                input.CopyTo(output);
                output.Flush(true);

                if (output.Length != input.Length)
                    throw new IOException($"The copy of {source} is not complete.");
            }

            return target;
        }
    }
}
