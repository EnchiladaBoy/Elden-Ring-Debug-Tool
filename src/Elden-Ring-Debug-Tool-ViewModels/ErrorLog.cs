using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Elden_Ring_Debug_Tool_ViewModels
{
    /// <summary>
    /// Writes errors to a log file next to the exe: one file a day, removed after a week.
    /// </summary>
    public static class ErrorLog
    {
        private static readonly object _lock = new();
        private static readonly HashSet<string> _seen = new();
        private const long MaxLogSize = 5 * 1024 * 1024;

        /// <summary>
        /// The file errors of today are written to.
        /// </summary>
        public static string LogFile => Path.Combine(AppPaths.ExeDirectory, $"log-{DateTime.Now:yyyy-MM-dd}.txt");

        /// <summary>
        /// Writes the error to the log.
        /// </summary>
        public static void Write(Exception exception)
        {
            lock (_lock)
            {
                try
                {
                    DateTime time = DateTime.Now;
                    string logFile = LogFile;

                    foreach (string oldLog in Directory.GetFiles(AppPaths.ExeDirectory, "log-????-??-??.txt"))
                    {
                        if (File.GetLastWriteTime(oldLog) < time.AddDays(-7)) File.Delete(oldLog);
                    }

                    // An error that repeats many times a second must not fill the disk
                    if (File.Exists(logFile) && new FileInfo(logFile).Length > MaxLogSize) return;

                    StringBuilder sb = new();
                    sb.Append($"{time:ddd, dd MMM yyy HH':'mm':'ss}\n");
                    sb.Append($"{exception.GetType().FullName}: {exception.Message}\n\n");

                    int count = 1;
                    Exception? innerException = exception.InnerException;
                    while (innerException != null)
                    {
                        sb.Append($"Inner Exception {count}\n");
                        sb.Append($"{innerException.GetType().FullName}: {innerException.Message}\n\n");
                        innerException = innerException.InnerException;
                        count++;
                    }

                    sb.Append($"{exception.StackTrace}\n\n\n");
                    File.AppendAllText(logFile, sb.ToString());
                }
                catch (Exception)
                {
                    // Logging is the last resort: there is nowhere left to report a failure of it
                }
            }
        }

        /// <summary>
        /// Writes the error to the log the first time it is seen in this run. Returns true if it was written.
        /// For code that runs many times a second.
        /// </summary>
        public static bool WriteOnce(Exception exception)
        {
            string key = $"{exception.GetType().FullName}|{exception.Message}|{exception.TargetSite}";
            lock (_lock)
            {
                if (!_seen.Add(key)) return false;
            }

            Write(exception);
            return true;
        }
    }
}
