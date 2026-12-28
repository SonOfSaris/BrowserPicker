using System;
using System.IO;
using System.Text;

namespace BrowserPicker
{
    /// <summary>A link that is safe to pass to a browser on its command line.</summary>
    public sealed class Link
    {
        /// <summary>What gets sent to the browser.</summary>
        public string Url { get; }

        /// <summary>The part that says where the link really goes: the host, or a file name.</summary>
        public string Site { get; }

        /// <summary>Everything after the host.</summary>
        public string Rest { get; }

        private Link(string url, string site, string rest)
        {
            Url = url;
            Site = site;
            Rest = rest;
        }

        /// <summary>Returns null for anything that is not a web link or an existing local file.</summary>
        public static Link? Parse(string text)
        {
            text = text.Trim();
            bool isWeb = text.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                      || text.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
            bool parsed = Uri.TryCreate(text, UriKind.Absolute, out Uri uri);

            if (isWeb)
            {
                string url = Escape(text);
                // Browsers accept some addresses that .NET does not. Pass those on instead of losing the link.
                if (!parsed) return new Link(url, text, "");

                string site = uri.IsDefaultPort ? uri.IdnHost : uri.IdnHost + ":" + uri.Port;
                string rest = uri.PathAndQuery + uri.Fragment;
                return new Link(url, site, rest == "/" ? "" : rest);
            }

            if (parsed && uri.IsFile && File.Exists(uri.LocalPath))
                return new Link(uri.AbsoluteUri, Path.GetFileName(uri.LocalPath), "");

            return null;
        }

        /// <summary>
        /// Percent-encodes only the characters that are not allowed in a URL. The rest stays exactly as it was,
        /// because rewriting it can break signed links.
        /// </summary>
        private static string Escape(string url)
        {
            var result = new StringBuilder(url.Length);
            foreach (char c in url)
            {
                if (c <= ' ' || c == '"' || c == '<' || c == '>' || c == 0x7F)
                    result.Append('%').Append(((int)c).ToString("X2"));
                else
                    result.Append(c);
            }
            return result.ToString();
        }
    }
}
