using System;
using System.IO;
using System.Text.Json;
using Windows.Storage;

namespace Tool_Nest
{
    public class AppSettings
    {
        public int? X { get; set; }
        public int? Y { get; set; }
        public int? Width { get; set; }
        public int? Height { get; set; }
        public bool Maximized { get; set; }
        public double NoteFontSize { get; set; } = 14;
    }

    public static class AppSettingsStore
    {
        private static string FilePath =>
            Path.Combine(AppPaths.DataFolder, "settings.json");

        public static AppSettings Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return new AppSettings();
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
            }
            catch (Exception)
            {
                return new AppSettings();
            }
        }

        public static void Save(AppSettings settings)
        {
            try
            {
                string temp = FilePath + ".tmp";
                File.WriteAllText(temp, JsonSerializer.Serialize(settings));
                File.Move(temp, FilePath, true);
            }
            catch (Exception ex)
            {
                AppLog.Write("AppSettingsStore.Save", ex);
            }
        }
    }
}