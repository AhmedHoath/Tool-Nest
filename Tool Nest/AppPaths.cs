using System;
using System.IO;

namespace Tool_Nest
{
    public static class AppPaths
    {
        public static string DataFolder
        {
            get
            {
                string path = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "ToolNest");
                Directory.CreateDirectory(path);
                return path;
            }
        }
    }
}