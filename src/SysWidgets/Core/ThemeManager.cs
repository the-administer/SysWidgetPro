using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace SysWidgets.Core;

/// <summary>Describes a selectable visual theme.</summary>
public sealed record ThemeInfo(string Name, string DisplayName, Uri ResourceUri);

/// <summary>
/// Applies theme ResourceDictionaries to the application at runtime and notifies
/// all open widget windows so they can refresh their acrylic tint colour.
/// </summary>
public static class ThemeManager
{
    public static readonly IReadOnlyList<ThemeInfo> Themes = new List<ThemeInfo>
    {
        new("Midnight", "Midnight Glass", new Uri("/Themes/Midnight.xaml", UriKind.Relative)),
        new("Dark", "Obsidian Dark", new Uri("/Themes/Dark.xaml", UriKind.Relative)),
        new("Nord", "Nord Frost", new Uri("/Themes/Nord.xaml", UriKind.Relative)),
        new("Neon", "Neon Cyber", new Uri("/Themes/Neon.xaml", UriKind.Relative)),
        new("Sunset", "Sunset Glow", new Uri("/Themes/Sunset.xaml", UriKind.Relative)),
        new("Light", "Frosted Light", new Uri("/Themes/Light.xaml", UriKind.Relative)),
        new("Mono", "Mono Slate", new Uri("/Themes/Mono.xaml", UriKind.Relative)),
        new("Glass", "Transparent Glass", new Uri("/Themes/Glass.xaml", UriKind.Relative)),
    };

    public static string CurrentThemeName { get; private set; } = "Midnight";

    public static event Action? ThemeChanged;

    public static void Apply(string themeName)
    {
        var theme = Themes.FirstOrDefault(t => t.Name == themeName) ?? Themes[0];
        var dict = new ResourceDictionary { Source = theme.ResourceUri };

        var app = Application.Current;
        var existing = app.Resources.MergedDictionaries
            .FirstOrDefault(d => d.Contains("Theme.Marker"));

        if (existing != null)
        {
            app.Resources.MergedDictionaries.Remove(existing);
        }

        app.Resources.MergedDictionaries.Add(dict);
        CurrentThemeName = theme.Name;
        ThemeChanged?.Invoke();
    }

    /// <summary>The tint colour used to drive the native acrylic blur-behind effect.</summary>
    public static Color GetAcrylicTint()
    {
        if (Application.Current.Resources["Widget.AcrylicTint"] is Color color)
            return color;
        return Color.FromRgb(20, 20, 30);
    }

    public static byte GetAcrylicOpacity()
    {
        var tint = GetAcrylicTint();
        return tint.A > 0 ? tint.A : (byte)140;
    }
}
