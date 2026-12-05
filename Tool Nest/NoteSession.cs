using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Windows.Storage;

namespace Tool_Nest
{
    public class NoteSessionTab
    {
        public string? FilePath { get; set; }
        public string Text { get; set; } = "";
        public bool Dirty { get; set; }
    }

    public class NoteSession
    {
        public List<NoteSessionTab> Tabs { get; set; } = new();
        public int SelectedIndex { get; set; }
    }

    public static class NoteSessionStore
    {
        private static string FilePath =>
            Path.Combine(AppPaths.DataFolder, "notepad-session.json");

        public static NoteSession Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return new NoteSession();
                return JsonSerializer.Deserialize<NoteSession>(File.ReadAllText(FilePath)) ?? new NoteSession();
            }
            catch (Exception)
            {
                return new NoteSession();
            }
        }

        public static void Save(NoteSession session)
        {
            try
            {
                string temp = FilePath + ".tmp";
                File.WriteAllText(temp, JsonSerializer.Serialize(session));
                File.Move(temp, FilePath, true);   // write-then-swap, so a crash can't corrupt it
            }
            catch (Exception ex)
            {
                AppLog.Write("NoteSessionStore.Save", ex);
            }
        }
    }
}