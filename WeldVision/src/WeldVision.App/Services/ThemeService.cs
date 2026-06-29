using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;

namespace WeldVision.App.Services;

public sealed class ThemeService : IThemeService
{
    private static readonly IReadOnlyDictionary<string, Color> LightTheme = new Dictionary<string, Color>
    {
        ["WindowBackgroundBrush"] = (Color)ColorConverter.ConvertFromString("#F2EFE9"),
        ["PanelBrush"] = (Color)ColorConverter.ConvertFromString("#FFFDF9"),
        ["PanelAltBrush"] = (Color)ColorConverter.ConvertFromString("#FFF8F3"),
        ["PanelAccentBrush"] = (Color)ColorConverter.ConvertFromString("#FFF7F1"),
        ["PanelSubtleBrush"] = (Color)ColorConverter.ConvertFromString("#FFF5E9"),
        ["CardBrush"] = (Color)ColorConverter.ConvertFromString("#FFFDF9"),
        ["AccentBrush"] = (Color)ColorConverter.ConvertFromString("#B54E1E"),
        ["AccentSoftBrush"] = (Color)ColorConverter.ConvertFromString("#E6C3B3"),
        ["AccentStrongBrush"] = (Color)ColorConverter.ConvertFromString("#264653"),
        ["SuccessBrush"] = (Color)ColorConverter.ConvertFromString("#1F6F5F"),
        ["InfoBrush"] = (Color)ColorConverter.ConvertFromString("#F5FBFF"),
        ["InfoBorderBrush"] = (Color)ColorConverter.ConvertFromString("#D4E8F1"),
        ["BorderBrush"] = (Color)ColorConverter.ConvertFromString("#E7DED1"),
        ["BorderSoftBrush"] = (Color)ColorConverter.ConvertFromString("#E9DDCF"),
        ["TextBrush"] = (Color)ColorConverter.ConvertFromString("#1D2329"),
        ["MutedBrush"] = (Color)ColorConverter.ConvertFromString("#56616B"),
        ["ErrorBrush"] = (Color)ColorConverter.ConvertFromString("#A33A2A"),
        ["SelectionChipBrush"] = (Color)ColorConverter.ConvertFromString("#FFE7D8"),
        ["RowSelectionBrush"] = (Color)ColorConverter.ConvertFromString("#F6D2BF"),
        ["RowSelectionInactiveBrush"] = (Color)ColorConverter.ConvertFromString("#ECD9CF"),
        ["ButtonForegroundBrush"] = (Color)ColorConverter.ConvertFromString("#FDFBF8"),
        ["ComboItemHoverBrush"] = (Color)ColorConverter.ConvertFromString("#F3E1D6")
    };

    private static readonly IReadOnlyDictionary<string, Color> DarkTheme = new Dictionary<string, Color>
    {
        ["WindowBackgroundBrush"] = (Color)ColorConverter.ConvertFromString("#11161B"),
        ["PanelBrush"] = (Color)ColorConverter.ConvertFromString("#182129"),
        ["PanelAltBrush"] = (Color)ColorConverter.ConvertFromString("#1D2831"),
        ["PanelAccentBrush"] = (Color)ColorConverter.ConvertFromString("#202E38"),
        ["PanelSubtleBrush"] = (Color)ColorConverter.ConvertFromString("#273844"),
        ["CardBrush"] = (Color)ColorConverter.ConvertFromString("#1C262F"),
        ["AccentBrush"] = (Color)ColorConverter.ConvertFromString("#F08A4B"),
        ["AccentSoftBrush"] = (Color)ColorConverter.ConvertFromString("#6F4B3D"),
        ["AccentStrongBrush"] = (Color)ColorConverter.ConvertFromString("#335C67"),
        ["SuccessBrush"] = (Color)ColorConverter.ConvertFromString("#2A9D8F"),
        ["InfoBrush"] = (Color)ColorConverter.ConvertFromString("#24333D"),
        ["InfoBorderBrush"] = (Color)ColorConverter.ConvertFromString("#3C5867"),
        ["BorderBrush"] = (Color)ColorConverter.ConvertFromString("#31414D"),
        ["BorderSoftBrush"] = (Color)ColorConverter.ConvertFromString("#38505D"),
        ["TextBrush"] = (Color)ColorConverter.ConvertFromString("#F4F6F8"),
        ["MutedBrush"] = (Color)ColorConverter.ConvertFromString("#B6C1CB"),
        ["ErrorBrush"] = (Color)ColorConverter.ConvertFromString("#FF8B8B"),
        ["SelectionChipBrush"] = (Color)ColorConverter.ConvertFromString("#553C33"),
        ["RowSelectionBrush"] = (Color)ColorConverter.ConvertFromString("#704632"),
        ["RowSelectionInactiveBrush"] = (Color)ColorConverter.ConvertFromString("#4D3A32"),
        ["ButtonForegroundBrush"] = (Color)ColorConverter.ConvertFromString("#F7FAFC"),
        ["ComboItemHoverBrush"] = (Color)ColorConverter.ConvertFromString("#2C3C47")
    };

    private ApplicationTheme _currentTheme;

    public event PropertyChangedEventHandler? PropertyChanged;

    public ApplicationTheme CurrentTheme => _currentTheme;

    public void ApplyTheme(ApplicationTheme theme)
    {
        if (_currentTheme == theme)
        {
            return;
        }

        _currentTheme = theme;
        var palette = theme == ApplicationTheme.Dark ? DarkTheme : LightTheme;
        var resources = System.Windows.Application.Current.Resources;

        foreach (var (key, color) in palette)
        {
            resources[key] = new SolidColorBrush(color);
        }

        OnPropertyChanged(nameof(CurrentTheme));
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
