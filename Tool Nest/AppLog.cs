using System;
using System.IO;

namespace Tool_Nest
{
    public static class AppLog
    {
        public static void Write(string where, Exception ex)
        {
            try
            {
                File.AppendAllText(
                    Path.Combine(AppPaths.DataFolder, "error.log"),
                    $"{DateTime.Now:u} [{where}] {ex}\n\n");
            }
            catch { }
        }
    }
}