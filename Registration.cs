using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Win32;

namespace BrowserPicker
{
    /// <summary>
    /// Installs for the current user and tells Windows this program is a browser. Windows does not let a program
    /// make itself the default, so the last step is always the user's, in Windows settings.
    /// </summary>
    public static class Registration
    {
        public const string Key = "BrowserPicker";
        private const string Name = "Browser Picker";
        private const string Description = "Asks which browser and user to open each link with.";
        private const string Publisher = "SonOfSaris";
        private const string Website = "https://github.com/SonOfSaris/BrowserPicker";
        private const string LinkType = "BrowserPickerLink";
        private const string ClientPath = @"Clients\StartMenuInternet\" + Key;
        private const string UninstallPath = @"Microsoft\Windows\CurrentVersion\Uninstall\" + Key;

        private static readonly string InstallFolder =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Browser Picker");
        private static readonly string InstalledExe = Path.Combine(InstallFolder, "BrowserPicker.exe");
        private static readonly string StartMenuShortcut =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Name + ".lnk");
        private static readonly string RunningExe = Assembly.GetExecutingAssembly().Location;

        private static readonly bool Windows11 = Environment.OSVersion.Version.Build >= 22000;

        public static readonly string Version = Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
        public static string InstalledVersion => AssemblyName.GetAssemblyName(InstalledExe).Version.ToString(3);

        /// <summary>What the user has to do in Windows settings, as the middle part of a sentence.</summary>
        public static readonly string DefaultStep =
            Windows11 ? "press \"Set default\"" : "choose Browser Picker under \"Web browser\"";

        private static bool RunningInstalledCopy => RunningExe.Equals(InstalledExe, StringComparison.OrdinalIgnoreCase);

        public static bool IsInstalled
        {
            get
            {
                using RegistryKey? client = Registry.CurrentUser.OpenSubKey(@"Software\" + ClientPath);
                return client != null && File.Exists(InstalledExe);
            }
        }

        /// <summary>True when a different build is installed than the one that is running.</summary>
        public static bool CanUpdate =>
            IsInstalled && !RunningInstalledCopy && !File.ReadAllBytes(RunningExe).SequenceEqual(File.ReadAllBytes(InstalledExe));

        public static bool IsDefault => DefaultFor("http") == LinkType && DefaultFor("https") == LinkType;

        /// <summary>The name of the browser that Windows sends links to now, or null if it cannot be told.</summary>
        public static string? CurrentDefaultName()
        {
            string? type = DefaultFor("https");
            if (type == null) return null;

            foreach (RegistryKey hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
            {
                using RegistryKey? clients = hive.OpenSubKey(@"Software\Clients\StartMenuInternet");
                foreach (string name in clients?.GetSubKeyNames() ?? Array.Empty<string>())
                {
                    using RegistryKey? client = clients!.OpenSubKey(name);
                    using RegistryKey? links = client?.OpenSubKey(@"Capabilities\URLAssociations");
                    if (type.Equals(links?.GetValue("https") as string, StringComparison.OrdinalIgnoreCase))
                        return BrowserFinder.ShortName(client!.GetValue("") as string ?? name);
                }
            }
            return null;
        }

        private static string? DefaultFor(string protocol)
        {
            using RegistryKey? choice = Registry.CurrentUser.OpenSubKey(
                $@"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\{protocol}\UserChoice");
            return choice?.GetValue("ProgId") as string;
        }

        public static void Install()
        {
            if (!RunningInstalledCopy)
            {
                Directory.CreateDirectory(InstallFolder);
                CopyProgram(RunningExe, InstalledExe);
            }
            using (RegistryKey software = Registry.CurrentUser.CreateSubKey("Software")) Write(software, InstalledExe);
            Native.CreateShortcut(StartMenuShortcut, InstalledExe, Description);
            NotifyWindows();
        }

        /// <summary>
        /// A downloaded file is marked as coming from the internet, and a normal copy keeps that mark. Windows would
        /// then warn on every link, not just once. Writing only the contents leaves the mark behind.
        /// </summary>
        private static void CopyProgram(string from, string to) => File.WriteAllBytes(to, File.ReadAllBytes(from));

        /// <summary>Opens the page where the user picks the default browser.</summary>
        public static void OpenWindowsSettings()
        {
            Process.Start("ms-settings:defaultapps" + (Windows11 ? "?registeredAppUser=" + Uri.EscapeDataString(Name) : ""))?.Dispose();
        }

        /// <summary>Returns false if the user changed their mind.</summary>
        public static bool Uninstall()
        {
            bool wasDefault = IsDefault;
            string question = "Remove Browser Picker from this computer?"
                + (wasDefault ? "\n\nWindows settings will open so you can choose another default browser." : "");
            if (MessageBox.Show(question, Name, MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK)
                return false;

            using (RegistryKey software = Registry.CurrentUser.CreateSubKey("Software")) Remove(software);
            File.Delete(StartMenuShortcut);
            NotifyWindows();
            if (Directory.Exists(Settings.Folder)) Directory.Delete(Settings.Folder, recursive: true);

            // A running program cannot delete itself, so leave that to a command that waits a moment first.
            // Everything is run from the Windows folder, so a file with the same name elsewhere is never picked up.
            Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"),
                $"/d /c ping -n 3 127.0.0.1 >nul & del \"{InstalledExe}\" & rmdir \"{InstallFolder}\"")
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                WorkingDirectory = Environment.SystemDirectory
            })?.Dispose();

            if (wasDefault) OpenWindowsSettings();
            return true;
        }

        /// <summary>Writes the registry entries under the given "Software" key.</summary>
        public static void Write(RegistryKey software, string exe)
        {
            string icon = exe + ",0";

            // How to open a link or an HTML file
            Set(software, @"Classes\" + LinkType, ("", "Web link"), ("URL Protocol", ""), ("FriendlyTypeName", "Web link"));
            Set(software, $@"Classes\{LinkType}\DefaultIcon", ("", icon));
            Set(software, $@"Classes\{LinkType}\shell\open\command", ("", $"\"{exe}\" \"%1\""));
            Set(software, $@"Classes\{LinkType}\Application", ("ApplicationName", Name), ("ApplicationIcon", icon), ("ApplicationDescription", Description));

            // What puts it in the list of browsers in Windows settings
            Set(software, ClientPath, ("", Name));
            Set(software, ClientPath + @"\DefaultIcon", ("", icon));
            Set(software, ClientPath + @"\shell\open\command", ("", $"\"{exe}\""));
            Set(software, ClientPath + @"\Capabilities", ("ApplicationName", Name), ("ApplicationIcon", icon), ("ApplicationDescription", Description));
            Set(software, ClientPath + @"\Capabilities\StartMenu", ("StartMenuInternet", Key));
            Set(software, ClientPath + @"\Capabilities\URLAssociations", ("http", LinkType), ("https", LinkType));
            Set(software, ClientPath + @"\Capabilities\FileAssociations", (".htm", LinkType), (".html", LinkType));
            Set(software, "RegisteredApplications", (Name, $@"Software\{ClientPath}\Capabilities"));

            // The entry in Apps and features
            Set(software, UninstallPath,
                ("DisplayName", Name), ("DisplayIcon", icon), ("DisplayVersion", Version), ("Publisher", Publisher), ("URLInfoAbout", Website),
                ("InstallLocation", Path.GetDirectoryName(exe)), ("UninstallString", $"\"{exe}\" --uninstall"),
                ("NoModify", 1), ("NoRepair", 1));
        }

        public static void Remove(RegistryKey software)
        {
            software.DeleteSubKeyTree(@"Classes\" + LinkType, throwOnMissingSubKey: false);
            software.DeleteSubKeyTree(ClientPath, throwOnMissingSubKey: false);
            software.DeleteSubKeyTree(UninstallPath, throwOnMissingSubKey: false);
            using RegistryKey? applications = software.OpenSubKey("RegisteredApplications", writable: true);
            applications?.DeleteValue(Name, throwOnMissingValue: false);
        }

        private static void Set(RegistryKey software, string path, params (string Name, object Value)[] values)
        {
            using RegistryKey key = software.CreateSubKey(path);
            foreach (var (name, value) in values) key.SetValue(name, value);
        }

        private static void NotifyWindows() => SHChangeNotify(0x08000000 /* associations changed */, 0, IntPtr.Zero, IntPtr.Zero);

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int change, uint flags, IntPtr item1, IntPtr item2);
    }
}
