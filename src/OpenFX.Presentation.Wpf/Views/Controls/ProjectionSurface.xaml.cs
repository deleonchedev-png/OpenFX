using System.IO;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using OpenFX.Application.Models;

namespace OpenFX.Presentation.Wpf.Views.Controls;

public partial class ProjectionSurface : System.Windows.Controls.UserControl
{
    private INotifyPropertyChanged? _styleSettingsNotifier;

    public static readonly DependencyProperty ContentStateProperty = DependencyProperty.Register(
        nameof(ContentState),
        typeof(ProjectionContent),
        typeof(ProjectionSurface),
        new PropertyMetadata(ProjectionContent.Empty, OnContentStateChanged));

    public static readonly DependencyProperty EnableVideoPlaybackProperty = DependencyProperty.Register(
        nameof(EnableVideoPlayback),
        typeof(bool),
        typeof(ProjectionSurface),
        new PropertyMetadata(false));

    public static readonly DependencyProperty StyleSettingsProperty = DependencyProperty.Register(
        nameof(StyleSettings),
        typeof(ProjectionStyleSettings),
        typeof(ProjectionSurface),
        new PropertyMetadata(ProjectionStyleSettings.Default.Clone(), OnStyleSettingsChanged));

    public ProjectionSurface()
    {
        InitializeComponent();
        Render(ProjectionContent.Empty);
    }

    public ProjectionContent ContentState
    {
        get => (ProjectionContent)GetValue(ContentStateProperty);
        set => SetValue(ContentStateProperty, value);
    }

    public bool EnableVideoPlayback
    {
        get => (bool)GetValue(EnableVideoPlaybackProperty);
        set => SetValue(EnableVideoPlaybackProperty, value);
    }

    public ProjectionStyleSettings StyleSettings
    {
        get => (ProjectionStyleSettings)GetValue(StyleSettingsProperty);
        set => SetValue(StyleSettingsProperty, value);
    }

    private static void OnContentStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ProjectionSurface surface && e.NewValue is ProjectionContent content)
        {
            surface.Render(content);
        }
    }

    private static void OnStyleSettingsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ProjectionSurface surface)
        {
            if (surface._styleSettingsNotifier is not null)
            {
                surface._styleSettingsNotifier.PropertyChanged -= surface.OnStyleSettingsPropertyChanged;
            }

            surface._styleSettingsNotifier = e.NewValue as INotifyPropertyChanged;
            if (surface._styleSettingsNotifier is not null)
            {
                surface._styleSettingsNotifier.PropertyChanged += surface.OnStyleSettingsPropertyChanged;
            }

            surface.ApplyStyleSettings();
            surface.Render(surface.ContentState);
        }
    }

    private void Render(ProjectionContent content)
    {
        ApplyStyleSettings();
        TitleBlock.Text = content.Title;
        BodyBlock.Text = content.Body;
        FooterBlock.Text = content.Footer ?? string.Empty;

        ImageLayer.Visibility = Visibility.Collapsed;
        BackgroundVideoLayer.Visibility = Visibility.Collapsed;
        VideoLayer.Visibility = Visibility.Collapsed;
        OverlayLayer.Visibility = Visibility.Visible;
        BackgroundVideoLayer.Stop();
        BackgroundVideoLayer.Source = null;
        VideoLayer.Stop();
        VideoLayer.Source = null;

        var hasBackgroundVideo = !string.IsNullOrWhiteSpace(StyleSettings?.BackgroundVideoPath) &&
                                 File.Exists(StyleSettings.BackgroundVideoPath) &&
                                 content.Kind is ProjectionContentKind.Text or ProjectionContentKind.Empty;

        if (hasBackgroundVideo)
        {
            BackgroundVideoLayer.Visibility = Visibility.Visible;
            BackgroundVideoLayer.Source = new Uri(StyleSettings!.BackgroundVideoPath);
            BackgroundVideoLayer.Position = TimeSpan.Zero;
            BackgroundVideoLayer.Play();
        }

        switch (content.Kind)
        {
            case ProjectionContentKind.Blackout:
                BackgroundVideoLayer.Visibility = Visibility.Collapsed;
                BackgroundVideoLayer.Stop();
                OverlayLayer.Visibility = Visibility.Collapsed;
                RootGrid.Background = System.Windows.Media.Brushes.Black;
                break;

            case ProjectionContentKind.Image:
                BackgroundVideoLayer.Visibility = Visibility.Collapsed;
                BackgroundVideoLayer.Stop();
                OverlayLayer.Visibility = Visibility.Collapsed;
                ImageLayer.Visibility = Visibility.Visible;
                ImageLayer.Source = LoadImage(content.MediaPath);
                break;

            case ProjectionContentKind.Video:
                BackgroundVideoLayer.Visibility = Visibility.Collapsed;
                BackgroundVideoLayer.Stop();
                OverlayLayer.Visibility = EnableVideoPlayback ? Visibility.Collapsed : Visibility.Visible;
                VideoLayer.Visibility = EnableVideoPlayback ? Visibility.Visible : Visibility.Collapsed;
                BodyBlock.Text = EnableVideoPlayback ? string.Empty : $"Video listo: {Path.GetFileName(content.MediaPath)}";

                if (EnableVideoPlayback && !string.IsNullOrWhiteSpace(content.MediaPath) && File.Exists(content.MediaPath))
                {
                    VideoLayer.Source = new Uri(content.MediaPath);
                    VideoLayer.Position = TimeSpan.Zero;
                    VideoLayer.Play();
                }
                break;
        }
    }

    private void ApplyStyleSettings()
    {
        var settings = StyleSettings ?? ProjectionStyleSettings.Default;
        var converter = new BrushConverter();
        var foreground = (System.Windows.Media.Brush?)converter.ConvertFromString(settings.ForegroundColor) ?? System.Windows.Media.Brushes.White;
        var accent = (System.Windows.Media.Brush?)converter.ConvertFromString(settings.AccentColor) ?? System.Windows.Media.Brushes.LightGray;
        var background = (System.Windows.Media.Brush?)converter.ConvertFromString(settings.BackgroundColor) ?? System.Windows.Media.Brushes.Black;

        RootGrid.Background = background;
        TitleBlock.FontFamily = new System.Windows.Media.FontFamily(settings.FontFamily);
        BodyBlock.FontFamily = new System.Windows.Media.FontFamily(settings.FontFamily);
        FooterBlock.FontFamily = new System.Windows.Media.FontFamily(settings.FontFamily);
        TitleBlock.FontSize = settings.TitleFontSize;
        BodyBlock.FontSize = settings.BodyFontSize;
        FooterBlock.FontSize = settings.FooterFontSize;
        TitleBlock.Foreground = foreground;
        BodyBlock.Foreground = foreground;
        FooterBlock.Foreground = accent;
        OverlayLayer.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)(Math.Clamp(settings.OverlayOpacity, 0, 1) * 255), 0, 0, 0));
        ContentRoot.Margin = new Thickness(settings.ContentPadding);

        var alignment = settings.TextAlignment switch
        {
            "Left" => TextAlignment.Left,
            "Right" => TextAlignment.Right,
            "Justify" => TextAlignment.Justify,
            _ => TextAlignment.Center
        };

        TitleBlock.TextAlignment = alignment;
        BodyBlock.TextAlignment = alignment;
        FooterBlock.TextAlignment = alignment;
    }

    private static ImageSource? LoadImage(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return null;
        }

        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.UriSource = new Uri(path);
        image.EndInit();
        image.Freeze();
        return image;
    }

    private void OnStyleSettingsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        ApplyStyleSettings();
        Render(ContentState);
    }

    private void BackgroundVideoLayer_OnMediaEnded(object sender, RoutedEventArgs e)
    {
        if (StyleSettings?.BackgroundVideoLoop == true && BackgroundVideoLayer.Source is not null)
        {
            BackgroundVideoLayer.Position = TimeSpan.Zero;
            BackgroundVideoLayer.Play();
        }
    }
}
