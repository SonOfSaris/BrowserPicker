using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace BrowserPicker
{
    /// <summary>
    /// The order of the rows and which ones are hidden. Kept as a text file with one row per line:
    /// "show" or "hide", a tab, then the row's id.
    /// </summary>
    public static class Settings
    {
        public static readonly string Folder =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Browser Picker");
        private static readonly string FilePath = Path.Combine(Folder, "browsers.txt");

        /// <summary>Puts the browsers in the saved order. Ones not seen before go last and are visible.</summary>
        public static List<(BrowserEntry Entry, bool Visible)> Arrange(IEnumerable<BrowserEntry> entries)
        {
            var saved = new Dictionary<string, (int Position, bool Visible)>();
            foreach (string line in ReadLines())
            {
                string[] parts = line.Split(new[] { '\t' }, 2);
                if (parts.Length == 2) saved[parts[1]] = (saved.Count, parts[0] != "hide");
            }

            return entries
                .Select(e => saved.TryGetValue(e.Id, out var s) ? (Entry: e, s.Visible, s.Position) : (Entry: e, Visible: true, Position: int.MaxValue))
                .OrderBy(e => e.Position)
                .Select(e => (e.Entry, e.Visible))
                .ToList();
        }

        private static string[] ReadLines()
        {
            try
            {
                return File.Exists(FilePath) ? File.ReadAllLines(FilePath) : Array.Empty<string>();
            }
            catch (Exception)
            {
                return Array.Empty<string>(); // opening the link matters more than the order of the rows
            }
        }

        public static void Save(IEnumerable<(string Id, bool Visible)> rows)
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllLines(FilePath, rows.Select(r => (r.Visible ? "show" : "hide") + "\t" + r.Id));
        }
    }
}
