using System;
using System.IO;

namespace Elden_Ring_Debug_Tool_ViewModels
{
    /// <summary>
    /// Folders the tool keeps its own files in.
    /// </summary>
    public static class AppPaths
    {
        /// <summary>
        /// The folder the exe is in. Settings and logs go here, whatever folder the tool was started from.
        /// </summary>
        public static string ExeDirectory { get; } = FindExeDirectory();

        private static string FindExeDirectory()
        {
            // A single file build unpacks itself to a temp folder, so the base directory is not the exe folder then.
            // When run as "dotnet tool.dll" the process is dotnet itself, so the base directory is the right one.
            string? processPath = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(processPath)
                && !Path.GetFileNameWithoutExtension(processPath).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            {
                string? directory = Path.GetDirectoryName(processPath);
                if (!string.IsNullOrEmpty(directory)) return directory;
            }

            return AppContext.BaseDirectory;
        }
    }
}
