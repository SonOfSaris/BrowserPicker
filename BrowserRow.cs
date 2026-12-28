using System;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BrowserPicker
{
    /// <summary>What a list needs to show one browser and user.</summary>
    public sealed class BrowserRow
    {
        public BrowserEntry Entry { get; }
        public ImageSource? Icon { get; }
        public ImageSource? Picture { get; }

        /// <summary>The number key that picks this row, if there is one.</summary>
        public string KeyHint { get; }

        /// <summary>Whether the picker shows this row. Bound to the tick box in the settings window.</summary>
        public bool Visible
        {
            get => visible;
            set
            {
                visible = value;
                VisibleChanged?.Invoke();
            }
        }
        private bool visible;

        public event Action? VisibleChanged;

        /// <summary>For screen readers.</summary>
        public string FullName => Entry.User == "" ? Entry.Browser : Entry.Browser + ", " + Entry.User;

        public BrowserRow(BrowserEntry entry, bool visible, int position)
        {
            Entry = entry;
            this.visible = visible;
            KeyHint = position < 9 ? (position + 1).ToString() : "";
            Icon = Native.ProgramIcon(entry.ExePath);
            Picture = LoadPicture(entry.PicturePath);
        }

        private static ImageSource? LoadPicture(string? path)
        {
            if (path == null) return null;
            try
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad; // do not keep the browser's file open
                image.DecodePixelWidth = 64;
                image.UriSource = new Uri(path);
                image.EndInit();
                image.Freeze();
                return image;
            }
            catch (Exception)
            {
                return null; // the picture is only decoration
            }
        }
    }
}
