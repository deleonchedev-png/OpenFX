using CommunityToolkit.Mvvm.ComponentModel;

namespace OpenFX.Application.Models;

public sealed partial class ProjectionStyleSettings : ObservableObject
{
    [ObservableProperty] private string _fontFamily = "Segoe UI";
    [ObservableProperty] private double _titleFontSize = 32;
    [ObservableProperty] private double _bodyFontSize = 46;
    [ObservableProperty] private double _footerFontSize = 24;
    [ObservableProperty] private string _foregroundColor = "#FFFFFFFF";
    [ObservableProperty] private string _accentColor = "#FFD0D8E4";
    [ObservableProperty] private string _backgroundColor = "#FF050607";
    [ObservableProperty] private double _overlayOpacity = 0.75;
    [ObservableProperty] private string _textAlignment = "Center";
    [ObservableProperty] private double _contentPadding = 48;

    public ProjectionStyleSettings Clone()
    {
        return new ProjectionStyleSettings
        {
            FontFamily = FontFamily,
            TitleFontSize = TitleFontSize,
            BodyFontSize = BodyFontSize,
            FooterFontSize = FooterFontSize,
            ForegroundColor = ForegroundColor,
            AccentColor = AccentColor,
            BackgroundColor = BackgroundColor,
            OverlayOpacity = OverlayOpacity,
            TextAlignment = TextAlignment,
            ContentPadding = ContentPadding
        };
    }

    public static ProjectionStyleSettings Default => new();
}
