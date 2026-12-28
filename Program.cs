using System;
using System.Windows;

namespace BrowserPicker
{
    public static class Program
    {
        /// <summary>
        /// With a link or HTML file: ask where to open it. With nothing: show the settings.
        /// Only the first argument counts, so a link cannot smuggle in options.
        /// </summary>
        [STAThread]
        public static void Main(string[] args)
        {
            try
            {
                Run(args);
            }
            catch (Exception error)
            {
                ShowError(error, args);
            }
        }

        private static void Run(string[] args)
        {
            var app = new Application();
            app.DispatcherUnhandledException += (_, e) =>
            {
                ShowError(e.Exception, args);
                e.Handled = true;
                app.Shutdown(1);
            };

            if (args.Length > 0 && args[0] == "--uninstall")
            {
                Registration.Uninstall();
                return;
            }

            Theme.Apply(app.Resources);
            if (args.Length == 0)
            {
                app.Run(new SettingsWindow());
                return;
            }

            Link? link = Link.Parse(args[0]);
            if (link == null)
                MessageBox.Show("Browser Picker can only open web links and HTML files. This is neither:\n\n" + args[0],
                    "Browser Picker", MessageBoxButton.OK, MessageBoxImage.Warning);
            else
                app.Run(new PickerWindow(link));
        }

        /// <summary>Includes the link, so it is not lost. Ctrl+C copies the text of a message box.</summary>
        private static void ShowError(Exception error, string[] args) =>
            MessageBox.Show("Something went wrong.\n\n" + error.Message + (args.Length > 0 ? "\n\n" + args[0] : ""),
                "Browser Picker", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
