using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace BrowserPicker
{
    /// <summary>Installing, and choosing which browsers the picker shows and in what order.</summary>
    public partial class SettingsWindow : Window
    {
        private readonly ObservableCollection<BrowserRow> rows;

        public SettingsWindow()
        {
            InitializeComponent();
            // Leave room for the rest of the window on a small screen
            Scroller.MaxHeight = Math.Max(150, Math.Min(440, SystemParameters.WorkArea.Height - 340));
            rows = new ObservableCollection<BrowserRow>(
                Settings.Arrange(BrowserFinder.Find()).Select((r, i) => new BrowserRow(r.Entry, r.Visible, i)));
            foreach (BrowserRow row in rows) row.VisibleChanged += Save;
            List.ItemsSource = rows;

            SourceInitialized += (_, _) => { if (Theme.IsDark) Native.UseDarkTitleBar(this); };
            Activated += (_, _) => ShowStatus(); // the default may have been changed in Windows settings meanwhile
            ShowStatus();
        }

        private void ShowStatus()
        {
            UninstallButton.Visibility = Registration.IsInstalled ? Visibility.Visible : Visibility.Collapsed;
            MainButton.Visibility = Visibility.Visible;

            if (!Registration.IsInstalled)
            {
                Status.Text = $"Not installed yet. Install it, then {Registration.DefaultStep} in the Windows settings page that opens.";
                MainButton.Content = "Install";
            }
            else if (Registration.CanUpdate)
            {
                Status.Text = $"Version {Registration.InstalledVersion} is installed. This is version {Registration.Version}.";
                MainButton.Content = "Update";
            }
            else if (!Registration.IsDefault)
            {
                Status.Text = $"Installed, but Windows still opens links with {Registration.CurrentDefaultName() ?? "another browser"}. "
                    + $"To change that, {Registration.DefaultStep} in Windows settings.";
                MainButton.Content = "Open Windows settings";
            }
            else
            {
                Status.Text = "Browser Picker is your default browser. Every link you click will ask where to open.";
                MainButton.Visibility = Visibility.Collapsed;
            }
        }

        private void OnMainButton(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!Registration.IsInstalled || Registration.CanUpdate) Registration.Install();
                if (!Registration.IsDefault) Registration.OpenWindowsSettings();
            }
            catch (Exception error)
            {
                ShowProblem("That did not work. If a Browser Picker window is open, close it and try again.", error);
            }
            ShowStatus();
        }

        private void OnUninstall(object sender, RoutedEventArgs e)
        {
            try
            {
                if (Registration.Uninstall()) Application.Current.Shutdown();
            }
            catch (Exception error)
            {
                ShowProblem("Browser Picker could not be removed completely.", error);
            }
        }

        private void OnMove(object sender, RoutedEventArgs e)
        {
            var button = (Button)sender;
            int from = rows.IndexOf((BrowserRow)button.DataContext);
            int to = from + int.Parse((string)button.Tag);
            if (to < 0 || to >= rows.Count) return;

            rows.Move(from, to);
            Save();
            // Moving a row drops the keyboard focus. Put it back, so the button can be pressed again.
            UpdateLayout();
            button.Focus();
        }

        private void Save()
        {
            try
            {
                Settings.Save(rows.Select(r => (r.Entry.Id, r.Visible)));
            }
            catch (Exception error)
            {
                ShowProblem("Your changes could not be saved.", error);
            }
        }

        private void ShowProblem(string text, Exception error) =>
            MessageBox.Show(this, text + "\n\n" + error.Message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
