using Microsoft.UI.Xaml.Controls;
using Windows.Storage;

namespace Tool_Nest
{
    public class NoteDoc
    {
        public StorageFile? File { get; set; }
        public bool Dirty { get; set; }
        public TabViewItem Tab { get; set; } = null!;
        public TextBox Box { get; set; } = null!;
    }
}