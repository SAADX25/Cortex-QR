using System;
using System.Collections.ObjectModel;
using System.Windows;
using CortexQR.Services.Interfaces;
using MaterialDesignThemes.Wpf;

namespace CortexQR.Services;

public sealed class ThemeService : IThemeService
{
    private static readonly Uri DarkColorsUri = new("pack://application:,,,/Resources/Themes/Colors.Dark.xaml", UriKind.Absolute);
    private static readonly Uri LightColorsUri = new("pack://application:,,,/Resources/Themes/Colors.Light.xaml", UriKind.Absolute);

    public bool IsDarkMode { get; private set; } = true;

    public void ApplyTheme(bool isDarkMode)
    {
        IsDarkMode = isDarkMode;

        Application? app = Application.Current;
        if (app?.Resources == null)
            return;

        Uri targetUri = isDarkMode ? DarkColorsUri : LightColorsUri;
        var newColors = new ResourceDictionary { Source = targetUri };

        Collection<ResourceDictionary> merged = app.Resources.MergedDictionaries;
        int colorIndex = -1;
        for (int i = 0; i < merged.Count; i++)
        {
            string source = merged[i].Source?.OriginalString ?? string.Empty;
            if (source.Contains("Colors.Dark.xaml", StringComparison.OrdinalIgnoreCase) ||
                source.Contains("Colors.Light.xaml", StringComparison.OrdinalIgnoreCase))
            {
                colorIndex = i;
                break;
            }
        }

        // Remove and re-insert at top-level Application.Resources.MergedDictionaries
        // so WPF immediately notifies every DynamicResource across all windows and controls.
        if (colorIndex >= 0)
        {
            merged.RemoveAt(colorIndex);
            merged.Insert(colorIndex, newColors);
        }
        else
        {
            merged.Add(newColors);
        }

        try
        {
            var paletteHelper = new PaletteHelper();
            Theme mdTheme = paletteHelper.GetTheme();
            mdTheme.SetBaseTheme(isDarkMode ? BaseTheme.Dark : BaseTheme.Light);
            paletteHelper.SetTheme(mdTheme);
        }
        catch
        {
            // MaterialDesign theme sync is best-effort
        }
    }
}
