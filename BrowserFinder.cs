using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Win32;

namespace BrowserPicker
{
    /// <summary>Finds the installed browsers and the users (profiles) inside each one.</summary>
    public static class BrowserFinder
    {
        private static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        private static readonly string Roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        /// <summary>Firefox and browsers built on it, with the folder each keeps profiles.ini in.</summary>
        private static readonly Dictionary<string, string> FirefoxFolders = new(StringComparer.OrdinalIgnoreCase)
        {
            ["firefox.exe"] = @"Mozilla\Firefox",
            ["librewolf.exe"] = "librewolf",
            ["waterfox.exe"] = "Waterfox",
            ["zen.exe"] = "zen",
            ["floorp.exe"] = "Floorp",
        };

        private sealed class User
        {
            public string Key = "";
            public string Label = "";
            public string? Picture;
            public string[] Arguments = Array.Empty<string>();
        }

        public static List<BrowserEntry> Find()
        {
            var entries = new List<BrowserEntry>();
            foreach (var (key, name, exe) in InstalledBrowsers())
            {
                List<User> users;
                try
                {
                    users = FindUsers(name, exe);
                }
                catch (Exception)
                {
                    // An unreadable profile list must not hide the browser. It is still offered without users.
                    users = new List<User>();
                }

                if (users.Count == 0) users.Add(new User());
                foreach (User user in users)
                    entries.Add(new BrowserEntry(key + "|" + user.Key, ShortName(name), user.Label, user.Picture, exe, user.Arguments));
            }
            return entries;
        }

        /// <summary>Opera registers itself as "Opera Stable".</summary>
        public static string ShortName(string name) => Regex.Replace(name, " Stable$", "");

        private static IEnumerable<(string Key, string Name, string Exe)> InstalledBrowsers()
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var places = new[]
            {
                (RegistryHive.CurrentUser, RegistryView.Registry64),
                (RegistryHive.LocalMachine, RegistryView.Registry64),
                (RegistryHive.LocalMachine, RegistryView.Registry32),
            };
            foreach (var (hive, view) in places)
            {
                using RegistryKey root = RegistryKey.OpenBaseKey(hive, view);
                using RegistryKey? clients = root.OpenSubKey(@"Software\Clients\StartMenuInternet");
                if (clients == null) continue;

                foreach (string key in clients.GetSubKeyNames())
                {
                    using RegistryKey? client = clients.OpenSubKey(key);
                    using RegistryKey? command = client?.OpenSubKey(@"shell\open\command");
                    Match match = Regex.Match(command?.GetValue("") as string ?? "", @"^\s*""?(.+?\.exe)", RegexOptions.IgnoreCase);
                    if (!match.Success) continue;

                    string exe = Environment.ExpandEnvironmentVariables(match.Groups[1].Value);
                    // Internet Explorer only forwards to Edge now, and listing this program would loop.
                    if (key == Registration.Key || exe.EndsWith(@"\iexplore.exe", StringComparison.OrdinalIgnoreCase)) continue;
                    if (!File.Exists(exe) || !seen.Add(exe)) continue;

                    string? name = client!.GetValue("") as string;
                    yield return (key, string.IsNullOrEmpty(name) ? key : name!, exe);
                }
            }
        }

        private static List<User> FindUsers(string browserName, string exe)
        {
            if (FirefoxFolders.TryGetValue(Path.GetFileName(exe), out string folder))
                return FirefoxUsers(Path.Combine(Roaming, folder));

            string? userData = ChromiumUserData(browserName, exe);
            return userData == null ? new List<User>() : ChromiumUsers(userData);
        }

        // Chromium browsers (Chrome, Edge, Brave, Vivaldi, Opera and others)

        private static string? ChromiumUserData(string browserName, string exe)
        {
            var candidates = new List<string> { Path.Combine(Roaming, "Opera Software", browserName) };

            // <Vendor>\<Product>\Application\x.exe keeps its data in %LOCALAPPDATA%\<Vendor>\<Product>\User Data.
            // Some browsers have no vendor folder.
            string[] parts = exe.Split('\\');
            if (parts.Length >= 5 && parts[parts.Length - 2].Equals("Application", StringComparison.OrdinalIgnoreCase))
            {
                string product = parts[parts.Length - 3], vendor = parts[parts.Length - 4];
                candidates.Add(Path.Combine(Local, vendor, product, "User Data"));
                candidates.Add(Path.Combine(Local, product, "User Data"));
            }
            return candidates.FirstOrDefault(folder => File.Exists(Path.Combine(folder, "Local State")));
        }

        private static List<User> ChromiumUsers(string userData)
        {
            // This reader presents JSON as XML. Unlike the other JSON classes in .NET Framework it loads quickly.
            using var stream = OpenShared(Path.Combine(userData, "Local State"));
            using var json = JsonReaderWriterFactory.CreateJsonReader(stream, XmlDictionaryReaderQuotas.Max);
            XElement? profiles = XElement.Load(json).Element("profile")?.Element("info_cache");
            if (profiles == null) return new List<User>();

            var found = profiles.Elements()
                // A key that is not a valid XML name, such as "Profile 1", ends up in an attribute.
                .Select(info => (Key: info.Attribute("item")?.Value ?? info.Name.LocalName, Info: info))
                .Where(p => Directory.Exists(Path.Combine(userData, p.Key)))
                .OrderBy(p => p.Key == "Default" ? 0 : p.Key.Length).ThenBy(p => p.Key, StringComparer.Ordinal)
                .ToList();

            return found.Select(p =>
            {
                string name = Text(p.Info, "name"), email = Text(p.Info, "user_name");
                // A name like "Profile 1" that the browser made up says less than the email does.
                bool madeUp = Text(p.Info, "is_using_default_name") == "true";
                if (madeUp && (email != "" || found.Count == 1)) name = "";

                return new User
                {
                    Key = p.Key,
                    Label = string.Join("  ·  ", new[] { name, email }.Where(s => s != "").Distinct()),
                    Picture = Directory.EnumerateFiles(Path.Combine(userData, p.Key), "* Profile Picture.png").FirstOrDefault(),
                    Arguments = found.Count == 1 ? Array.Empty<string>() : new[] { "--profile-directory=" + p.Key },
                };
            }).ToList();
        }

        private static string Text(XElement parent, string name) => parent.Element(name)?.Value.Trim() ?? "";

        /// <summary>Opens a file that a running browser may have open too.</summary>
        private static FileStream OpenShared(string path) =>
            new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

        // Firefox and its relatives

        private static List<User> FirefoxUsers(string root)
        {
            var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            // Current Firefox versions keep the profiles made from the menu in a database, not in profiles.ini.
            string groups = Path.Combine(root, "Profile Groups");
            if (Directory.Exists(groups))
                foreach (string database in Directory.GetFiles(groups, "*.sqlite"))
                    foreach (string[] row in Sqlite.Query(database, "SELECT path, name FROM Profiles ORDER BY id"))
                        AddFirefoxProfile(names, Path.Combine(root, row[0]), row[1]);

            string ini = Path.Combine(root, "profiles.ini");
            if (File.Exists(ini))
            {
                using var reader = new StreamReader(OpenShared(ini));
                string section = "", name = "", path = "";
                foreach (string line in reader.ReadToEnd().Split('\n').Select(l => l.Trim()).Concat(new[] { "[end]" }))
                {
                    if (line.StartsWith("["))
                    {
                        if (section.StartsWith("[Profile") && path != "")
                            AddFirefoxProfile(names, Path.Combine(root, path.Replace('/', '\\')), name);
                        (section, name, path) = (line, "", "");
                    }
                    else if (line.StartsWith("Name=")) name = line.Substring(5);
                    else if (line.StartsWith("Path=")) path = line.Substring(5);
                }
            }

            // With a single user there is nothing to select, and the name is one that Firefox made up.
            bool single = names.Count == 1;
            return names.Select(p => new User
            {
                Key = Path.GetFileName(p.Key),
                Label = single ? "" : p.Value,
                Arguments = single ? new[] { "-url" } : new[] { "-profile", p.Key, "-url" },
            }).ToList();
        }

        private static void AddFirefoxProfile(Dictionary<string, string> names, string folder, string name)
        {
            folder = Path.GetFullPath(folder);
            // Firefox creates spare profiles that it never uses. Those have no prefs.js.
            if (!names.ContainsKey(folder) && File.Exists(Path.Combine(folder, "prefs.js"))) names.Add(folder, name);
        }
    }
}
