using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Only load Windows' own libraries, never a file of the same name next to the exe (which may be in Downloads).
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace BrowserPicker
{
    /// <summary>The few things WPF cannot do by itself.</summary>
    internal static class Native
    {
        /// <summary>The icon of a program, large enough to stay sharp on a scaled display.</summary>
        public static ImageSource? ProgramIcon(string exe)
        {
            var icons = new IntPtr[1];
            uint count = PrivateExtractIcons(exe, 0, 64, 64, icons, null, 1, 0);
            if (count == 0 || count == uint.MaxValue || icons[0] == IntPtr.Zero) return null;
            try
            {
                BitmapSource image = Imaging.CreateBitmapSourceFromHIcon(icons[0], Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                image.Freeze();
                return image;
            }
            finally
            {
                DestroyIcon(icons[0]);
            }
        }

        /// <summary>Gives a borderless window the normal Windows shadow.</summary>
        public static void AddShadow(Window window)
        {
            var margins = new Margins { Bottom = 1 };
            DwmExtendFrameIntoClientArea(new WindowInteropHelper(window).Handle, ref margins);
        }

        public static void UseDarkTitleBar(Window window)
        {
            int on = 1;
            DwmSetWindowAttribute(new WindowInteropHelper(window).Handle, 20 /* immersive dark mode */, ref on, sizeof(int));
        }

        public static void CreateShortcut(string file, string program, string description)
        {
            var link = (IShellLink)new ShellLink();
            link.SetPath(program);
            link.SetWorkingDirectory(System.IO.Path.GetDirectoryName(program));
            link.SetDescription(description);
            ((IPersistFile)link).Save(file, true);
        }

        /// <summary>Puts the window at the mouse, with the mouse over its top part and all of it on that screen.</summary>
        public static void MoveToMouse(Window window)
        {
            IntPtr handle = new WindowInteropHelper(window).Handle;
            GetCursorPos(out Point mouse);

            // Go to the right screen first. If its scaling is different, this makes Windows resize the window.
            SetWindowPos(handle, IntPtr.Zero, mouse.X, mouse.Y, 0, 0, KeepSize);

            GetWindowRect(handle, out Rect size);
            MoveInside(handle, mouse, mouse.X - (size.Right - size.Left) / 2, mouse.Y - 20);
        }

        /// <summary>Moves the window only as far as needed to have all of it on the screen.</summary>
        public static void KeepOnScreen(Window window)
        {
            IntPtr handle = new WindowInteropHelper(window).Handle;
            GetWindowRect(handle, out Rect now);
            MoveInside(handle, new Point { X = now.Left, Y = now.Top }, now.Left, now.Top);
        }

        private static void MoveInside(IntPtr handle, Point screenAt, int left, int top)
        {
            GetWindowRect(handle, out Rect size);
            int width = size.Right - size.Left, height = size.Bottom - size.Top;

            var info = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
            GetMonitorInfo(MonitorFromPoint(screenAt, 2 /* nearest */), ref info);
            Rect area = info.WorkArea;

            left = Math.Max(area.Left, Math.Min(left, area.Right - width));
            top = Math.Max(area.Top, Math.Min(top, area.Bottom - height));
            SetWindowPos(handle, IntPtr.Zero, left, top, 0, 0, KeepSize);
        }

        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        private class ShellLink { }

        // Windows calls these by position, so the unused ones have to stay in the list.
        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellLink
        {
            void GetPath(IntPtr file, int length, IntPtr findData, uint flags);
            void GetIDList(out IntPtr list);
            void SetIDList(IntPtr list);
            void GetDescription(IntPtr text, int length);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string text);
            void GetWorkingDirectory(IntPtr folder, int length);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string folder);
            void GetArguments(IntPtr arguments, int length);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string arguments);
            void GetHotkey(out short key);
            void SetHotkey(short key);
            void GetShowCmd(out int show);
            void SetShowCmd(int show);
            void GetIconLocation(IntPtr file, int length, out int index);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string file, int index);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string file, uint reserved);
            void Resolve(IntPtr window, uint flags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string file);
        }

        private const uint KeepSize = 0x0001 | 0x0004 | 0x0010; // no size, no z-order, no activate

        [StructLayout(LayoutKind.Sequential)] private struct Point { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] private struct Rect { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] private struct Margins { public int Left, Right, Top, Bottom; }
        [StructLayout(LayoutKind.Sequential)] private struct MonitorInfo { public int Size; public Rect Monitor, WorkArea; public uint Flags; }

        [DllImport("user32.dll", EntryPoint = "PrivateExtractIconsW", CharSet = CharSet.Unicode)]
        private static extern uint PrivateExtractIcons(string file, int index, int width, int height, IntPtr[] icons, uint[]? ids, uint count, uint flags);
        [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr icon);
        [DllImport("user32.dll")] private static extern bool GetCursorPos(out Point point);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out Rect rect);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(Point point, uint flags);
        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
        [DllImport("dwmapi.dll")] private static extern int DwmExtendFrameIntoClientArea(IntPtr window, ref Margins margins);
        [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
    }
}
