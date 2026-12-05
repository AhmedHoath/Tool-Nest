using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.Storage;
using Windows.Storage.Pickers;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.System;

namespace Tool_Nest
{
    public sealed partial class MainWindow : Window
    {
        public ObservableCollection<PasswordEntry> Entries { get; } = new();
        public ObservableCollection<PasswordEntry> FilteredEntries { get; } = new();


        public ObservableCollection<TodoItem> Todos { get; } = new();
        public ObservableCollection<TodoItem> ActiveTodos { get; } = new();
        public ObservableCollection<TodoItem> CompletedTodos { get; } = new();

        private double _noteFontSize = 14;

        private bool _restoringNotes;
        private Microsoft.UI.Dispatching.DispatcherQueueTimer? _sessionTimer;

        private Microsoft.UI.Windowing.AppWindow _appWindow = null!;
        private Windows.Graphics.RectInt32 _normalBounds;
        private bool _hasBounds;
        private bool _maximized;

        public MainWindow()
        {
            InitializeComponent();

            ExtendsContentIntoTitleBar = true;
            SetTitleBar(CustomDragRegion);
            InitWindowSettings();

            foreach (var entry in PasswordStore.Load())
                Entries.Add(entry);

            foreach (var item in TodoStore.Load())
                Todos.Add(item);

            RefreshTodos();
            ApplyFilter();

            ApplyFilter();
            _ = RestoreNotesAsync();
            Closed += (s, e) => { SaveSession(); SaveSettings(); };

        }

        private string _currentPage = "Passwords";

        private void ShowPage(string page)
        {
            PasswordsPage.Visibility = page == "Passwords" ? Visibility.Visible : Visibility.Collapsed;
            TodoPage.Visibility = page == "Todo" ? Visibility.Visible : Visibility.Collapsed;
            NotepadPage.Visibility = page == "Notepad" ? Visibility.Visible : Visibility.Collapsed;


            if (page == "Notepad") FocusCurrentNote();
        }

        // Fires only when the user clicks a sidebar item
        private void MainNav_ItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
        {
            if (args.InvokedItemContainer?.Tag is not string page) return;

            _currentPage = page;
            ShowPage(page);
        }

        // If the selection changes by itself, put the highlight back on the current page
        private void MainNav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
        {
            if (sender.SelectedItem is not NavigationViewItem item || item.Tag is not string page) return;

            if (page != _currentPage)
            {
                foreach (NavigationViewItem menuItem in sender.MenuItems)
                {
                    if ((string)menuItem.Tag == _currentPage)
                    {
                        sender.SelectedItem = menuItem;
                        break;
                    }
                }
                return;
            }

            ShowPage(page);
        }





        // ---------- Window and app settings ----------

        private void InitWindowSettings()
        {
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            _appWindow = Microsoft.UI.Windowing.AppWindow.GetFromWindowId(
                Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hwnd));

            var s = AppSettingsStore.Load();
            _noteFontSize = Math.Clamp(s.NoteFontSize, 8, 72);

            if (s.X is int x && s.Y is int y && s.Width is int w && s.Height is int h && w > 200 && h > 200)
            {
                var rect = new Windows.Graphics.RectInt32(x, y, w, h);

                // Only restore the position if it's still on a connected monitor
                var area = Microsoft.UI.Windowing.DisplayArea.GetFromRect(
                    rect, Microsoft.UI.Windowing.DisplayAreaFallback.None);

                if (area != null) _appWindow.MoveAndResize(rect);
                else _appWindow.Resize(new Windows.Graphics.SizeInt32(w, h));

                _normalBounds = rect;
                _hasBounds = true;
            }
            else
            {
                // First launch: default size in pixels
                _appWindow.Resize(new Windows.Graphics.SizeInt32(1100, 700));
            }

            _maximized = s.Maximized;
            if (_maximized && _appWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter p)
                p.Maximize();

            _appWindow.Changed += AppWindow_Changed;
        }

        // Remembers the normal (not maximized) size, so un-maximizing later still works
        private void AppWindow_Changed(Microsoft.UI.Windowing.AppWindow sender,
                                       Microsoft.UI.Windowing.AppWindowChangedEventArgs args)
        {
            if (sender.Presenter is not Microsoft.UI.Windowing.OverlappedPresenter p) return;

            if (p.State == Microsoft.UI.Windowing.OverlappedPresenterState.Restored)
            {
                _normalBounds = new Windows.Graphics.RectInt32(
                    sender.Position.X, sender.Position.Y, sender.Size.Width, sender.Size.Height);
                _hasBounds = true;
                _maximized = false;
            }
            else if (p.State == Microsoft.UI.Windowing.OverlappedPresenterState.Maximized)
            {
                _maximized = true;
            }
            // Minimized: keep whatever was true before
        }

        private void SaveSettings()
        {
            var s = new AppSettings
            {
                Maximized = _maximized,
                NoteFontSize = _noteFontSize
            };

            if (_hasBounds)
            {
                s.X = _normalBounds.X;
                s.Y = _normalBounds.Y;
                s.Width = _normalBounds.Width;
                s.Height = _normalBounds.Height;
            }

            AppSettingsStore.Save(s);
        }







        // ---------- Password Manager ----------


        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ServiceInput.Text) || string.IsNullOrEmpty(PasswordInput.Password))
            {
                StatusText.Text = "Service and password are required.";
                return;
            }

            Entries.Add(new PasswordEntry
            {
                Service = ServiceInput.Text.Trim(),
                Username = UsernameInput.Text.Trim(),
                Password = PasswordInput.Password
            });
            PasswordStore.Save(Entries);
            ApplyFilter();

            ServiceInput.Text = "";
            UsernameInput.Text = "";
            PasswordInput.Password = "";
            StatusText.Text = "Saved.";
        }

        private void CopyPassword_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is PasswordEntry entry)
            {
                CopyToClipboard(entry.Password);
                StatusText.Text = $"Password for {entry.Service} copied.";
            }
        }

        private async void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is not PasswordEntry entry) return;

            var dialog = new ContentDialog
            {
                Title = "Delete password?",
                Content = $"This will permanently delete the saved password for \"{entry.Service}\". This can't be undone.",
                PrimaryButtonText = "Delete",
                CloseButtonText = "Cancel",
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = ((FrameworkElement)sender).XamlRoot
            };

            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                Entries.Remove(entry);
                PasswordStore.Save(Entries);
                ApplyFilter();
                StatusText.Text = $"{entry.Service} deleted.";
            }
        }

        // ---------- Search ----------

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            string query = SearchBox.Text.Trim();

            FilteredEntries.Clear();
            foreach (var entry in Entries)
            {
                if (string.IsNullOrEmpty(query) ||
                    entry.Service.Contains(query, StringComparison.OrdinalIgnoreCase))
                {
                    FilteredEntries.Add(entry);
                }
            }
        }

        // ---------- Password Generator ----------

        private void GenerateButton_Click(object sender, RoutedEventArgs e)
        {
            GeneratedBox.Text = PasswordGenerator.Generate((int)LengthBox.Value, SymbolsCheck.IsChecked == true);
        }

        private void CopyGenerated_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(GeneratedBox.Text))
                CopyToClipboard(GeneratedBox.Text);
        }

        private void UseGenerated_Click(object sender, RoutedEventArgs e)
        {
            PasswordInput.Password = GeneratedBox.Text;
        }



        // ---------- Helpers ----------

        private static void CopyToClipboard(string text)
        {
            var package = new DataPackage();
            package.SetText(text);
            Clipboard.SetContent(package);
        }











        /// ---------- To-Do List ----------

        private void RefreshTodos()
        {
            ActiveTodos.Clear();
            CompletedTodos.Clear();

            foreach (var item in Todos)
            {
                if (item.IsDone) CompletedTodos.Add(item);
                else ActiveTodos.Add(item);
            }

            CompletedExpander.Header = $"Completed  {CompletedTodos.Count}";
            CompletedExpander.Visibility = CompletedTodos.Count > 0
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void AddTodo()
        {
            string text = TodoInput.Text.Trim();
            if (string.IsNullOrEmpty(text)) return;

            Todos.Add(new TodoItem { Text = text });
            TodoStore.Save(Todos);
            RefreshTodos();
            TodoInput.Text = "";
        }

        private void AddTodo_Click(object sender, RoutedEventArgs e)
        {
            AddTodo();
        }

        private void TodoInput_KeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
        {
            if (e.Key == Windows.System.VirtualKey.Enter)
                AddTodo();
        }

        private void TodoCheck_Click(object sender, RoutedEventArgs e)
        {
            var checkBox = (CheckBox)sender;
            if (checkBox.Tag is TodoItem item)
            {
                item.IsDone = checkBox.IsChecked == true;
                TodoStore.Save(Todos);
                RefreshTodos();
            }
        }

        private void DeleteTodo_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is TodoItem item)
            {
                Todos.Remove(item);
                TodoStore.Save(Todos);
                RefreshTodos();
            }
        }

        private void ClearCompleted_Click(object sender, RoutedEventArgs e)
        {
            for (int i = Todos.Count - 1; i >= 0; i--)
            {
                if (Todos[i].IsDone)
                    Todos.RemoveAt(i);
            }
            TodoStore.Save(Todos);
            RefreshTodos();
        }









        // ---------- Notepad ----------




        // ---------- Notepad session (keeps tabs between launches) ----------

        private void NoteTabs_TabItemsChanged(TabView sender, Windows.Foundation.Collections.IVectorChangedEventArgs args)
        {
            QueueSessionSave();
        }

        // Waits one second after the last change, then saves
        private void QueueSessionSave()
        {
            if (_restoringNotes) return;

            if (_sessionTimer == null)
            {
                _sessionTimer = DispatcherQueue.CreateTimer();
                _sessionTimer.Interval = TimeSpan.FromSeconds(1);
                _sessionTimer.IsRepeating = false;
                _sessionTimer.Tick += (s, e) => SaveSession();
            }
            _sessionTimer.Stop();
            _sessionTimer.Start();
        }

        private void SaveSession()
        {
            if (_restoringNotes) return;

            var session = new NoteSession();
            int index = 0;

            foreach (var item in NoteTabs.TabItems)
            {
                if (item is not TabViewItem { Tag: NoteDoc doc }) continue;

                // Saved, unchanged files are reloaded from disk, so only keep text that exists nowhere else
                bool keepText = doc.File == null || doc.Dirty;

                session.Tabs.Add(new NoteSessionTab
                {
                    FilePath = doc.File?.Path,
                    Text = keepText ? doc.Box.Text : "",
                    Dirty = doc.Dirty
                });

                if (item == NoteTabs.SelectedItem) session.SelectedIndex = index;
                index++;
            }

            NoteSessionStore.Save(session);
        }

        private async Task RestoreNotesAsync()
        {
            _restoringNotes = true;
            try
            {
                var session = NoteSessionStore.Load();
                NoteDoc? toSelect = null;

                for (int i = 0; i < session.Tabs.Count; i++)
                {
                    var saved = session.Tabs[i];
                    StorageFile? file = null;
                    string text = saved.Text;

                    if (!string.IsNullOrEmpty(saved.FilePath))
                    {
                        try
                        {
                            file = await StorageFile.GetFileFromPathAsync(saved.FilePath);
                            if (!saved.Dirty) text = await FileIO.ReadTextAsync(file);
                        }
                        catch (Exception)
                        {
                            // File was moved or deleted. Drop the tab unless it holds unsaved text.
                            file = null;
                            if (!saved.Dirty) continue;
                        }
                    }

                    var doc = CreateNoteTab(file, text);
                    if (saved.Dirty)
                    {
                        doc.Dirty = true;
                        UpdateTabHeader(doc);
                    }
                    if (i == session.SelectedIndex) toSelect = doc;
                }

                if (NoteTabs.TabItems.Count == 0)
                    CreateNoteTab(null, "");
                else if (toSelect != null)
                    NoteTabs.SelectedItem = toSelect.Tab;
            }
            finally
            {
                _restoringNotes = false;
            }

            SaveSession();
        }




        private void EnableZoom(TextBox box)
        {
            // "true" = also receive the event even if the TextBox already handled it
            box.AddHandler(UIElement.PointerWheelChangedEvent, new PointerEventHandler((s, e) =>
            {
                if (!e.KeyModifiers.HasFlag(VirtualKeyModifiers.Control)) return;

                int delta = e.GetCurrentPoint(box).Properties.MouseWheelDelta;
                _noteFontSize = Math.Clamp(_noteFontSize + (delta > 0 ? 1 : -1), 8, 72);

                // Apply to every open note tab
                foreach (var item in NoteTabs.TabItems)
                {
                    if (item is TabViewItem { Tag: NoteDoc doc })
                        doc.Box.FontSize = _noteFontSize;
                }
                SaveSettings();

                e.Handled = true;
            }), true);
        }



        private static ScrollViewer? FindScrollViewer(DependencyObject root)
        {
            int count = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                if (child is ScrollViewer sv) return sv;
                var found = FindScrollViewer(child);
                if (found != null) return found;
            }
            return null;
        }

        private void EnableSmoothScrolling(TextBox box)
        {
            const double Speed = 0.8;        // distance per wheel tick (0.5 = slower, 2.0 = faster)
            const double Smoothness = 0.10;  // glide time in seconds (lower = snappier, higher = floatier)

            ScrollViewer? scroller = null;
            double target = 0, current = 0;
            long lastFrame = 0;
            bool animating = false;

            void Stop()
            {
                if (!animating) return;
                Microsoft.UI.Xaml.Media.CompositionTarget.Rendering -= OnFrame;
                animating = false;
            }

            void OnFrame(object? s, object e)
            {
                if (scroller == null) { Stop(); return; }

                long now = System.Diagnostics.Stopwatch.GetTimestamp();
                double dt = (now - lastFrame) / (double)System.Diagnostics.Stopwatch.Frequency;
                lastFrame = now;

                // Move a fraction of the remaining distance each frame
                current += (target - current) * (1 - Math.Exp(-dt / Smoothness));

                if (Math.Abs(target - current) < 0.5)
                {
                    current = target;
                    Stop();
                }

                scroller.ChangeView(null, current, null, true);   // true = no built-in animation
            }

            box.Loaded += (s, e) => scroller = FindScrollViewer(box);

            box.AddHandler(UIElement.PointerWheelChangedEvent, new PointerEventHandler((s, e) =>
            {
                if (scroller == null) return;

                // Leave Ctrl+wheel (zoom) and sideways wheels alone
                if (e.KeyModifiers.HasFlag(VirtualKeyModifiers.Control)) return;
                var props = e.GetCurrentPoint(box).Properties;
                if (props.IsHorizontalMouseWheel) return;

                // Starting fresh: begin from where the view really is
                if (!animating)
                {
                    current = scroller.VerticalOffset;
                    target = current;
                }

                target = Math.Clamp(target - props.MouseWheelDelta * Speed, 0, scroller.ScrollableHeight);

                if (!animating)
                {
                    animating = true;
                    lastFrame = System.Diagnostics.Stopwatch.GetTimestamp();
                    Microsoft.UI.Xaml.Media.CompositionTarget.Rendering += OnFrame;
                }

                e.Handled = true;
            }), true);
        }


        private void NoteTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            FocusCurrentNote();
            QueueSessionSave();
        }

        private void FocusCurrentNote()
        {
            DispatcherQueue.TryEnqueue(() => CurrentNote?.Box.Focus(FocusState.Programmatic));
        }

        private NoteDoc? CurrentNote =>
            (NoteTabs.SelectedItem as TabViewItem)?.Tag as NoteDoc;

        private void UpdateTabHeader(NoteDoc doc)
        {
            doc.Tab.Header = (doc.File?.Name ?? "Untitled") + (doc.Dirty ? "  •" : "");
        }

        private NoteDoc CreateNoteTab(StorageFile? file, string text)
        {
            var box = new TextBox
            {

                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                IsSpellCheckEnabled = false,
                FontFamily = new Microsoft.UI.Xaml.Media.FontFamily("Consolas"),
                FontSize = _noteFontSize,
                BorderThickness = new Thickness(0),
                CornerRadius = new CornerRadius(0),
                Text = text
            };
            ScrollViewer.SetVerticalScrollBarVisibility(box, ScrollBarVisibility.Auto);


            // Make the box transparent in every state (normal, hover, focused)
            var clear = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
            box.Background = clear;
            foreach (var key in new[]
            {
                "TextControlBackground", "TextControlBackgroundPointerOver",
                "TextControlBackgroundFocused", "TextControlBackgroundDisabled",
                "TextControlBorderBrush", "TextControlBorderBrushPointerOver",
                "TextControlBorderBrushFocused", "TextControlBorderBrushDisabled"
            })
            {
                box.Resources[key] = clear;
            }

            // Put the cursor in the box as soon as it appears
            box.Loaded += (s, e) => box.Focus(FocusState.Programmatic);

            EnableSmoothScrolling(box);
            EnableZoom(box);


            var tab = new TabViewItem { Content = box };
            var doc = new NoteDoc { File = file, Tab = tab, Box = box };
            tab.Tag = doc;
            UpdateTabHeader(doc);

            // Attached after setting the text, so loading a file doesn't count as an edit
            box.TextChanged += (s, e) =>
            {
                doc.Dirty = true;
                UpdateTabHeader(doc);
                QueueSessionSave();
            };

            NoteTabs.TabItems.Add(tab);
            NoteTabs.SelectedItem = tab;

     
            MainNav.SelectedItem = MainNav.MenuItems[0];


            return doc;
        }

        private void NoteTabs_AddTabButtonClick(TabView sender, object args)
        {
            CreateNoteTab(null, "");
            MainNav.SelectedItem = MainNav.MenuItems[0];
        }

        private void NoteNew_Click(object sender, RoutedEventArgs e)
        {
            CreateNoteTab(null, "");
        }

        private async void NoteTabs_TabCloseRequested(TabView sender, TabViewTabCloseRequestedEventArgs args)
        {
            if (args.Tab.Tag is not NoteDoc doc) return;

            if (!await ConfirmDiscardNoteAsync(doc)) return;

            NoteTabs.TabItems.Remove(args.Tab);

            // Always keep at least one tab open
            if (NoteTabs.TabItems.Count == 0)
                CreateNoteTab(null, "");
        }

        private async void NoteOpen_Click(object sender, RoutedEventArgs e)
        {
            var picker = new FileOpenPicker();
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
            picker.FileTypeFilter.Add(".txt");
            picker.FileTypeFilter.Add("*");

            var files = await picker.PickMultipleFilesAsync();
            if (files == null) return;

            foreach (StorageFile file in files)
            {
                // If it's already open, just switch to that tab
                TabViewItem? existing = null;
                foreach (TabViewItem t in NoteTabs.TabItems)
                {
                    if (t.Tag is NoteDoc d && d.File?.Path == file.Path)
                    {
                        existing = t;
                        break;
                    }
                }
                if (existing != null)
                {
                    NoteTabs.SelectedItem = existing;
                    continue;
                }

                try
                {
                    string text = await FileIO.ReadTextAsync(file);
                    CreateNoteTab(file, text);
                }
                catch (Exception ex)
                {
                    await ShowMessageAsync("Couldn't open " + file.Name, ex.Message);
                }
            }
        }

        private async void NoteSave_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentNote is NoteDoc doc) await SaveNoteAsync(doc, false);
        }

        private async void NoteSaveAs_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentNote is NoteDoc doc) await SaveNoteAsync(doc, true);
        }

        // Returns true if the text was saved, false if cancelled or failed
        private async Task<bool> SaveNoteAsync(NoteDoc doc, bool saveAs)
        {
            if (doc.File == null || saveAs)
            {
                var picker = new FileSavePicker();
                WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
                picker.SuggestedFileName = doc.File?.DisplayName ?? "Untitled";
                picker.FileTypeChoices.Add("Text document", new List<string> { ".txt" });

                StorageFile? file = await picker.PickSaveFileAsync();
                if (file == null) return false;
                doc.File = file;
            }

            try
            {
                await FileIO.WriteTextAsync(doc.File, doc.Box.Text);
                doc.Dirty = false;
                UpdateTabHeader(doc);
                QueueSessionSave();
                return true;
            }
            catch (Exception ex)
            {
                await ShowMessageAsync("Couldn't save file", ex.Message);
                return false;
            }
        }

        // Returns true if it's OK to continue (saved, discarded, or nothing to save)
        private async Task<bool> ConfirmDiscardNoteAsync(NoteDoc doc)
        {
            if (!doc.Dirty) return true;

            var dialog = new ContentDialog
            {
                Title = "Save changes?",
                Content = $"Do you want to save changes to {doc.File?.Name ?? "Untitled"}?",
                PrimaryButtonText = "Save",
                SecondaryButtonText = "Don't save",
                CloseButtonText = "Cancel",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = NoteTabs.XamlRoot
            };

            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary) return await SaveNoteAsync(doc, false);
            return result == ContentDialogResult.Secondary;
        }

        private async Task ShowMessageAsync(string title, string message)
        {
            var dialog = new ContentDialog
            {
                Title = title,
                Content = message,
                CloseButtonText = "OK",
                XamlRoot = NoteTabs.XamlRoot
            };
            await dialog.ShowAsync();
        }




    }
}