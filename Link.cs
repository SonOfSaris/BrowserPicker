using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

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
            // Browsers drop tabs and line breaks inside an address.
            text = Regex.Replace(text.Trim(), "[\t\r\n]", "");

            if (text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                text.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                string url = Escape(text);
                try
                {
                    // Browsers read a backslash as a slash, which can change what the host is.
                    var uri = new Uri(text.Replace('\\', '/'));
                    string site = uri.HostNameType == UriHostNameType.IPv6 ? "[" + IPAddress.Parse(uri.DnsSafeHost) + "]" : uri.IdnHost;
                    string rest = uri.PathAndQuery + uri.Fragment;
                    return new Link(url, uri.IsDefaultPort ? site : site + ":" + uri.Port, rest == "/" ? "" : rest);
                }
                catch (Exception)
                {
                    // Browsers accept some addresses that .NET does not. Pass those on instead of losing the link.
                    return new Link(url, text, "");
                }
            }

            if (Uri.TryCreate(text, UriKind.Absolute, out Uri file) && file.IsFile && File.Exists(file.LocalPath))
                return new Link(file.AbsoluteUri, Path.GetFileName(file.LocalPath), "");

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
