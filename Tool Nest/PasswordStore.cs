using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Windows.Storage;

namespace Tool_Nest
{
    public static class PasswordStore
    {
        private static string FilePath =>
            Path.Combine(AppPaths.DataFolder, "passwords.json");

        private static string BackupPath => FilePath + ".bak";

        public static List<PasswordEntry> Load()
        {
            bool ok = TryRead(FilePath, out var entries);
            AppLog.Write("PasswordStore.Load",
                new Exception($"path={FilePath} exists={File.Exists(FilePath)} readOk={ok} count={entries.Count}"));
            if (ok) return entries;

            // Main file exists but is unreadable: keep a copy so it's never lost
            if (File.Exists(FilePath))
            {
                File.Copy(FilePath, FilePath + $".corrupt-{DateTime.Now:yyyyMMdd-HHmmss}", true);
            }

            // Fall back to the last good backup
            if (TryRead(BackupPath, out entries)) return entries;

            return new List<PasswordEntry>();
        }

        public static void Save(IEnumerable<PasswordEntry> entries)
        {
            string json = JsonSerializer.Serialize(entries, new JsonSerializerOptions { WriteIndented = true });
            string temp = FilePath + ".tmp";

            // Write to a temp file first, then swap it in. A crash mid-write
            // can no longer damage the real file.
            File.WriteAllText(temp, json);

            if (File.Exists(FilePath))
                File.Replace(temp, FilePath, BackupPath); // old version becomes passwords.json.bak
            else
                File.Move(temp, FilePath);
        }

        private static bool TryRead(string path, out List<PasswordEntry> entries)
        {
            entries = new List<PasswordEntry>();
            try
            {
                if (!File.Exists(path)) return false;
                var result = JsonSerializer.Deserialize<List<PasswordEntry>>(File.ReadAllText(path));
                if (result == null) return false;
                entries = result;
                return true;
            }
            catch (Exception ex)
            {
                AppLog.Write("PasswordStore.TryRead", ex);
                return false;
            }
        }
    }
}