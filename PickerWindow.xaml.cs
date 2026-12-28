using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace BrowserPicker
{
    /// <summary>The window that asks where to open a link.</summary>
    public partial class PickerWindow : Window
    {
        private readonly Link link;
        private List<BrowserRow> rows = new();

        public PickerWindow(Link link)
        {
            this.link = link;
            InitializeComponent();
            Site.Text = link.Site;
            Rest.Text = link.Rest;
            Address.ToolTip = link.Url;
            LoadRows();

            SourceInitialized += (_, _) => Native.AddShadow(this);
            Loaded += (_, _) =>
            {
                Native.MoveToMouse(this);
                Activate();
                FocusFirstRow();
            };
            PreviewKeyDown += OnKey;
        }

        private void LoadRows()
        {
            var all = Settings.Arrange(BrowserFinder.Find());
            // With everything hidden there would be no way to open the link, so show it all instead.
            var shown = all.Any(r => r.Visible) ? all.Where(r => r.Visible) : all;
            rows = shown.Select((r, i) => new BrowserRow(r.Entry, true, i)).ToList();
            Choices.ItemsSource = rows;
        }

        private void FocusFirstRow()
        {
            UpdateLayout();
            Choices.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }

        private void OnChoose(object sender, RoutedEventArgs e) => Open((BrowserRow)((FrameworkElement)sender).DataContext);

        private void Open(BrowserRow row)
        {
            try
            {
                row.Entry.Open(link);
                Close();
            }
            catch (Exception error)
            {
                // Stay open, so another browser can still be picked.
                MessageBox.Show(this, $"{row.Entry.Browser} could not be started.\n\n{error.Message}", Title,
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OnKey(object sender, KeyEventArgs e)
        {
            int number = e.Key >= Key.D1 && e.Key <= Key.D9 ? e.Key - Key.D1
                       : e.Key >= Key.NumPad1 && e.Key <= Key.NumPad9 ? e.Key - Key.NumPad1
                       : -1;

            if (e.Key == Key.Escape) Close();
            else if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control) Copy();
            else if (number >= 0 && number < rows.Count && Keyboard.Modifiers == ModifierKeys.None) Open(rows[number]);
            else return;
            e.Handled = true;
        }

        private void OnCopy(object sender, RoutedEventArgs e) => Copy();

        private void Copy()
        {
            try
            {
                Clipboard.SetDataObject(link.Url, copy: true); // copy: keep it after this program ends
                Close();
            }
            catch (Exception error)
            {
                MessageBox.Show(this, "The link could not be copied. Another program may be using the clipboard.\n\n" + error.Message,
                    Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OnSettings(object sender, RoutedEventArgs e)
        {
            new SettingsWindow { Owner = this, Topmost = true, WindowStartupLocation = WindowStartupLocation.CenterScreen }.ShowDialog();
            // Uninstalling from the settings window ends the program.
            if (Application.Current == null || Dispatcher.HasShutdownStarted) return;
            LoadRows();
            FocusFirstRow();
            Native.KeepOnScreen(this);
        }

        private void OnClose(object sender, RoutedEventArgs e) => Close();

        private void OnHeaderMouseDown(object sender, MouseButtonEventArgs e) => DragMove();
    }
}
