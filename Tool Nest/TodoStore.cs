using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Windows.Storage;

namespace Tool_Nest
{
    public static class TodoStore
    {
        private static string FilePath =>
            Path.Combine(AppPaths.DataFolder, "todos.json");

        private static string BackupPath => FilePath + ".bak";

        public static List<TodoItem> Load()
        {
            if (TryRead(FilePath, out var items)) return items;

            if (File.Exists(FilePath))
                File.Copy(FilePath, FilePath + $".corrupt-{DateTime.Now:yyyyMMdd-HHmmss}", true);

            if (TryRead(BackupPath, out items)) return items;

            return new List<TodoItem>();
        }

        public static void Save(IEnumerable<TodoItem> items)
        {
            string json = JsonSerializer.Serialize(items, new JsonSerializerOptions { WriteIndented = true });
            string temp = FilePath + ".tmp";

            File.WriteAllText(temp, json);

            if (File.Exists(FilePath))
                File.Replace(temp, FilePath, BackupPath);
            else
                File.Move(temp, FilePath);
        }

        private static bool TryRead(string path, out List<TodoItem> items)
        {
            items = new List<TodoItem>();
            try
            {
                if (!File.Exists(path)) return false;
                var result = JsonSerializer.Deserialize<List<TodoItem>>(File.ReadAllText(path));
                if (result == null) return false;
                items = result;
                return true;
            }
            catch (Exception ex)
            {
                AppLog.Write("TodoStore.TryRead", ex);
                return false;
            }
        }
    }
}