using System;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace BrowserPicker
{
    /// <summary>Follows the light or dark app setting in Windows.</summary>
    internal static class Theme
    {
        public static bool IsDark { get; private set; }

        public static void Apply(ResourceDictionary resources)
        {
            using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                IsDark = key?.GetValue("AppsUseLightTheme") is 0;

            void Color(string name, string dark, string light)
            {
                var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(IsDark ? dark : light));
                brush.Freeze();
                resources[name] = brush;
            }

            Color("Surface", "#202225", "#FFFFFF");
            Color("Hover", "#2F3237", "#EEF1F5");
            Color("Line", "#3F434A", "#D3D7DD");
            Color("Text", "#F2F3F5", "#1B1D20");
            Color("Quiet", "#A9AEB7", "#5C626B");
            Color("Accent", "#6AA5FF", "#1A62D6");
            Color("OnAccent", "#10141A", "#FFFFFF");

            resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/BrowserPicker;component/Styles.xaml")
            });
        }
    }
}
