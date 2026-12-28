using System.Diagnostics;
using System.IO;
using System.Text;

namespace BrowserPicker
{
    /// <summary>One row in the picker: a browser together with one of its users.</summary>
    public sealed class BrowserEntry
    {
        /// <summary>Stays the same between runs, so the saved order and hidden rows keep working.</summary>
        public string Id { get; }
        public string Browser { get; }

        /// <summary>Profile name and email. Empty when the browser has a single unnamed user.</summary>
        public string User { get; }
        public string? PicturePath { get; }
        public string ExePath { get; }

        /// <summary>Arguments that select the user. The link goes after them.</summary>
        public string[] Arguments { get; }

        public BrowserEntry(string id, string browser, string user, string? picturePath, string exePath, params string[] arguments)
        {
            Id = id;
            Browser = browser;
            User = user;
            PicturePath = picturePath;
            ExePath = exePath;
            Arguments = arguments;
        }

        public void Open(Link link)
        {
            var line = new StringBuilder();
            foreach (string argument in Arguments) AppendQuoted(line, argument);
            AppendQuoted(line, link.Url);

            using (Process.Start(new ProcessStartInfo(ExePath, line.ToString())
            {
                UseShellExecute = false,
                WorkingDirectory = Path.GetDirectoryName(ExePath)
            })) { }
        }

        /// <summary>Quotes by the standard Windows rules, so a link can never turn into extra arguments.</summary>
        private static void AppendQuoted(StringBuilder line, string argument)
        {
            if (line.Length > 0) line.Append(' ');
            line.Append('"');
            int backslashes = 0;
            foreach (char c in argument)
            {
                if (c == '\\') { backslashes++; continue; }
                // Backslashes only need doubling in front of a quote.
                line.Append('\\', c == '"' ? backslashes * 2 + 1 : backslashes).Append(c);
                backslashes = 0;
            }
            line.Append('\\', backslashes * 2).Append('"');
        }
    }
}
