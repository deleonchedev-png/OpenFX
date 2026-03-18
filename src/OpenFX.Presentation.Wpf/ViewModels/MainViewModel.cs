using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenFX.Application.Models;
using OpenFX.Application.Services;
using OpenFX.Application.UseCases;
using OpenFX.Core.Entities;
using OpenFX.Core.Repositories;
using OpenFX.Presentation.Wpf.Services;
using MediaBrush = System.Windows.Media.Brush;
using MediaColor = System.Windows.Media.Color;

namespace OpenFX.Presentation.Wpf.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly ISongRepository _songRepository;
    private readonly IServiceRepository _serviceRepository;
    private readonly IBibleRepository _bibleRepository;
    private readonly IMediaAssetRepository _mediaAssetRepository;
    private readonly IDisplayMonitorService _displayMonitorService;
    private readonly IProjectionService _projectionService;
    private readonly LoadServiceUseCase _loadServiceUseCase;
    private readonly ProjectItemUseCase _projectItemUseCase;
    private readonly ImportBibleUseCase _importBibleUseCase;
    private readonly SearchVerseUseCase _searchVerseUseCase;
    private readonly IProjectionSettingsService _projectionSettingsService;
    private readonly ThemeSettingsService _themeSettingsService;
    private INotifyPropertyChanged? _projectionSettingsNotifier;

    public MainViewModel(
        ISongRepository songRepository,
        IServiceRepository serviceRepository,
        IBibleRepository bibleRepository,
        IMediaAssetRepository mediaAssetRepository,
        IDisplayMonitorService displayMonitorService,
        IProjectionService projectionService,
        LoadServiceUseCase loadServiceUseCase,
        ProjectItemUseCase projectItemUseCase,
        ImportBibleUseCase importBibleUseCase,
        SearchVerseUseCase searchVerseUseCase,
        IProjectionSettingsService projectionSettingsService,
        ThemeSettingsService themeSettingsService)
    {
        _songRepository = songRepository;
        _serviceRepository = serviceRepository;
        _bibleRepository = bibleRepository;
        _mediaAssetRepository = mediaAssetRepository;
        _displayMonitorService = displayMonitorService;
        _projectionService = projectionService;
        _loadServiceUseCase = loadServiceUseCase;
        _projectItemUseCase = projectItemUseCase;
        _importBibleUseCase = importBibleUseCase;
        _searchVerseUseCase = searchVerseUseCase;
        _projectionSettingsService = projectionSettingsService;
        _themeSettingsService = themeSettingsService;

        // Initialize theme from settings
        IsDarkMode = _themeSettingsService.IsDarkMode;

        _projectionService.StateChanged += (_, _) =>
        {
            PreviewContent = _projectionService.PreviewContent;
            LiveContent = _projectionService.LiveContent;
            OnPropertyChanged(nameof(IsProjectionOpen));
        };

        _projectionSettingsService.SettingsChanged += (_, _) =>
        {
            ProjectionSettings = _projectionSettingsService.Current.Clone();
            ReloadThemePresets();
        };

        _themeSettingsService.SettingsChanged += (_, settings) =>
        {
            IsDarkMode = settings.IsDarkMode;
        };

        AttachProjectionSettings(ProjectionSettings);
    }

    public ObservableCollection<DisplayMonitor> Monitors { get; } = [];
    public ObservableCollection<Song> Songs { get; } = [];
    public ObservableCollection<Service> Services { get; } = [];
    public ObservableCollection<ServiceItem> ActiveServiceItems { get; } = [];
    public ObservableCollection<Bible> Bibles { get; } = [];
    public ObservableCollection<BibleVerse> VerseResults { get; } = [];
    public ObservableCollection<MediaAsset> ImageResources { get; } = [];
    public ObservableCollection<MediaAsset> VideoResources { get; } = [];
    public ObservableCollection<ProjectionThemePreset> ThemePresets { get; } = [];
    public ObservableCollection<string> AvailableFonts { get; } = [];
    public ObservableCollection<string> AlignmentOptions { get; } = ["Left", "Center", "Right", "Justify"];

    [ObservableProperty] private DisplayMonitor? _selectedMonitor;
    [ObservableProperty] private Song? _selectedSong;
    [ObservableProperty] private Service? _selectedService;
    [ObservableProperty] private ServiceItem? _selectedServiceItem;
    [ObservableProperty] private Bible? _selectedBible;
    [ObservableProperty] private BibleVerse? _selectedVerse;
    [ObservableProperty] private ProjectionContent _previewContent = ProjectionContent.Empty;
    [ObservableProperty] private ProjectionContent _liveContent = ProjectionContent.Empty;
    [ObservableProperty] private string _songTitle = string.Empty;
    [ObservableProperty] private string _songAuthor = string.Empty;
    [ObservableProperty] private string _songLyrics = string.Empty;
    [ObservableProperty] private string _songSearchQuery = string.Empty;
    [ObservableProperty] private string _verseSearchQuery = "gracia";
    [ObservableProperty] private string _statusMessage = "Listo para operar.";
    [ObservableProperty] private ProjectionStyleSettings _projectionSettings = ProjectionStyleSettings.Default.Clone();
    [ObservableProperty] private string _serviceName = string.Empty;
    [ObservableProperty] private string _selectedServiceItemNotes = string.Empty;
    [ObservableProperty] private string _themePresetName = string.Empty;
    [ObservableProperty] private ProjectionThemePreset? _selectedThemePreset;
    [ObservableProperty] private bool _isDarkMode;
    [ObservableProperty] private MediaAsset? _selectedImageResource;
    [ObservableProperty] private MediaAsset? _selectedVideoResource;

    public bool IsProjectionOpen => _projectionService.IsProjectionOpen;
    public string WindowBackground => IsDarkMode ? "#0D1117" : "#FFFFFF";
    public string PanelBackground => IsDarkMode ? "#161B22" : "#F6F8FA";
    public string PanelAltBackground => IsDarkMode ? "#1C2128" : "#F3F4F6";
    public string PanelBorder => IsDarkMode ? "#30363D" : "#D0D7DE";
    public string PrimaryTextColor => IsDarkMode ? "#F0F6FC" : "#24292F";
    public string SecondaryTextColor => IsDarkMode ? "#8B949E" : "#656D76";
    public string SurfaceBackground => IsDarkMode ? "#21262D" : "#FFFFFF";
    public string AccentTextColor => IsDarkMode ? "#58A6FF" : "#0969DA";
    public string SuccessTextColor => IsDarkMode ? "#3FB950" : "#1A7F37";
    public string WarningTextColor => IsDarkMode ? "#D29922" : "#9A6700";
    public string ErrorTextColor => IsDarkMode ? "#F85149" : "#D1242F";
    public string ThemeToggleGlyph => IsDarkMode ? "☀" : "🌙";
    public string ThemeToggleLabel => IsDarkMode ? "Claro" : "Oscuro";
    public MediaBrush ForegroundColorPreviewBrush => CreatePreviewBrush(ProjectionSettings.ForegroundColor, Colors.White);
    public MediaBrush AccentColorPreviewBrush => CreatePreviewBrush(ProjectionSettings.AccentColor, Colors.LightGray);
    public MediaBrush BackgroundColorPreviewBrush => CreatePreviewBrush(ProjectionSettings.BackgroundColor, Colors.Black);
    public MediaBrush ForegroundColorValidationBrush => CreatePreviewBrush(IsForegroundColorValid ? SecondaryTextColor : ErrorTextColor, Colors.White);
    public MediaBrush AccentColorValidationBrush => CreatePreviewBrush(IsAccentColorValid ? SecondaryTextColor : ErrorTextColor, Colors.White);
    public MediaBrush BackgroundColorValidationBrush => CreatePreviewBrush(IsBackgroundColorValid ? SecondaryTextColor : ErrorTextColor, Colors.White);
    public MediaBrush BackgroundVideoValidationBrush => CreatePreviewBrush(IsBackgroundVideoPathValid ? SecondaryTextColor : ErrorTextColor, Colors.White);
    public bool IsForegroundColorValid => IsValidColor(ProjectionSettings.ForegroundColor);
    public bool IsAccentColorValid => IsValidColor(ProjectionSettings.AccentColor);
    public bool IsBackgroundColorValid => IsValidColor(ProjectionSettings.BackgroundColor);
    public string ForegroundColorValidationMessage => IsForegroundColorValid ? "Color válido." : "Formato inválido. Usa #RRGGBB o #AARRGGBB.";
    public string AccentColorValidationMessage => IsAccentColorValid ? "Color válido." : "Formato inválido. Usa #RRGGBB o #AARRGGBB.";
    public string BackgroundColorValidationMessage => IsBackgroundColorValid ? "Color válido." : "Formato inválido. Usa #RRGGBB o #AARRGGBB.";
    public bool HasBackgroundVideo => !string.IsNullOrWhiteSpace(ProjectionSettings.BackgroundVideoPath);
    public bool IsBackgroundVideoPathValid => !HasBackgroundVideo || File.Exists(ProjectionSettings.BackgroundVideoPath);
    public string BackgroundVideoValidationMessage => !HasBackgroundVideo
        ? "Sin video de fondo."
        : IsBackgroundVideoPathValid
            ? "Archivo detectado."
            : "La ruta no existe o no es accesible.";

    partial void OnSelectedSongChanged(Song? value)
    {
        if (value is null)
        {
            return;
        }

        SongTitle = value.Title;
        SongAuthor = value.Author;
        SongLyrics = string.Join(Environment.NewLine + Environment.NewLine, value.Sections.OrderBy(section => section.SortOrder).Select(section => $"{section.Label}{Environment.NewLine}{section.Content}"));
    }

    partial void OnSelectedServiceChanged(Service? value)
    {
        ServiceName = value?.Name ?? string.Empty;
        ThemePresetName = value?.ThemePresetName ?? string.Empty;
        _ = LoadSelectedServiceAsync(value);
    }

    partial void OnSelectedServiceItemChanged(ServiceItem? value)
    {
        SelectedServiceItemNotes = value?.Notes ?? string.Empty;
        ThemePresetName = value?.ThemePresetName ?? SelectedService?.ThemePresetName ?? string.Empty;
    }

    partial void OnSelectedServiceItemNotesChanged(string value)
    {
        if (SelectedServiceItem is not null)
        {
            SelectedServiceItem.Notes = value;
        }
    }

    partial void OnIsDarkModeChanged(bool value)
    {
        OnPropertyChanged(nameof(WindowBackground));
        OnPropertyChanged(nameof(PanelBackground));
        OnPropertyChanged(nameof(PanelAltBackground));
        OnPropertyChanged(nameof(PanelBorder));
        OnPropertyChanged(nameof(PrimaryTextColor));
        OnPropertyChanged(nameof(SecondaryTextColor));
        OnPropertyChanged(nameof(SurfaceBackground));
        OnPropertyChanged(nameof(AccentTextColor));
        OnPropertyChanged(nameof(SuccessTextColor));
        OnPropertyChanged(nameof(WarningTextColor));
        OnPropertyChanged(nameof(ErrorTextColor));
        OnPropertyChanged(nameof(ThemeToggleGlyph));
        OnPropertyChanged(nameof(ThemeToggleLabel));
    }

    partial void OnProjectionSettingsChanged(ProjectionStyleSettings value)
    {
        AttachProjectionSettings(value);
        NotifyProjectionValidationStateChanged();
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        await LoadProjectionSettingsAsync();
        await EnsureSeedDataAsync();
        await ReloadAsync();
        PreviewContent = _projectionService.PreviewContent;
        LiveContent = _projectionService.LiveContent;
    }

    [RelayCommand]
    private async Task ReloadAsync()
    {
        Monitors.Clear();
        EnsureFonts();
        foreach (var monitor in _displayMonitorService.GetMonitors())
        {
            Monitors.Add(monitor);
        }

        SelectedMonitor ??= Monitors.FirstOrDefault(monitor => !monitor.IsPrimary) ?? Monitors.FirstOrDefault();
        await LoadSongsAsync();
        await LoadServicesAsync();
        await LoadBiblesAsync();
        await LoadStaticResourceGroupsAsync();
        StatusMessage = $"Datos cargados. Canciones: {Songs.Count}, servicios: {Services.Count}, biblias: {Bibles.Count}.";
    }

    [RelayCommand]
    private async Task SearchSongsAsync()
    {
        Songs.Clear();
        var songs = string.IsNullOrWhiteSpace(SongSearchQuery)
            ? await _songRepository.GetAllAsync()
            : await _songRepository.SearchAsync(SongSearchQuery);

        foreach (var song in songs)
        {
            Songs.Add(song);
        }
    }

    [RelayCommand]
    private async Task SaveSongAsync()
    {
        var song = SelectedSong ?? new Song();
        song.Title = SongTitle.Trim();
        song.Author = SongAuthor.Trim();
        song.Sections = ParseSongSections(song.Id, SongLyrics);

        await _songRepository.UpsertAsync(song);
        SelectedSong = song;
        await LoadSongsAsync();
        StatusMessage = $"Cancion '{song.Title}' guardada.";
    }

    [RelayCommand]
    private void NewSong()
    {
        SelectedSong = null;
        SongTitle = string.Empty;
        SongAuthor = string.Empty;
        SongLyrics = string.Empty;
        StatusMessage = "Editor de cancion limpio.";
    }

    [RelayCommand]
    private async Task DeleteSongAsync()
    {
        if (SelectedSong is null)
        {
            return;
        }

        await _songRepository.DeleteAsync(SelectedSong.Id);
        NewSong();
        await LoadSongsAsync();
        StatusMessage = "Cancion eliminada.";
    }

    [RelayCommand]
    private async Task OpenProjectionAsync()
    {
        if (SelectedMonitor is null)
        {
            StatusMessage = "No hay monitor seleccionado.";
            return;
        }

        await _projectionService.OpenProjectionAsync(SelectedMonitor);
        StatusMessage = $"Proyeccion abierta en {SelectedMonitor.Name}.";
        OnPropertyChanged(nameof(IsProjectionOpen));
    }

    [RelayCommand]
    private async Task CloseProjectionAsync()
    {
        await _projectionService.CloseProjectionAsync();
        StatusMessage = "Ventana de proyeccion cerrada.";
        OnPropertyChanged(nameof(IsProjectionOpen));
    }

    [RelayCommand]
    private async Task PreviewSelectedItemAsync()
    {
        if (SelectedServiceItem is null)
        {
            return;
        }

        ApplyThemeOverride(SelectedServiceItem);
        await _projectItemUseCase.PreviewAsync(SelectedServiceItem);
        StatusMessage = $"Vista previa: {SelectedServiceItem.Title}.";
    }

    [RelayCommand]
    private async Task ProjectSelectedItemAsync()
    {
        if (SelectedServiceItem is null)
        {
            return;
        }

        ApplyThemeOverride(SelectedServiceItem);
        await _projectItemUseCase.ProjectAsync(SelectedServiceItem);
        StatusMessage = $"Contenido proyectado: {SelectedServiceItem.Title}.";
    }

    [RelayCommand]
    private async Task SearchVersesAsync()
    {
        VerseResults.Clear();
        if (SelectedBible is null || string.IsNullOrWhiteSpace(VerseSearchQuery))
        {
            return;
        }

        foreach (var verse in await _searchVerseUseCase.ExecuteAsync(SelectedBible.Id, VerseSearchQuery))
        {
            VerseResults.Add(verse);
        }

        StatusMessage = $"{VerseResults.Count} versiculos encontrados.";
    }

    [RelayCommand]
    private async Task PreviewSelectedVerseAsync()
    {
        if (SelectedVerse is null)
        {
            return;
        }

        await _projectionService.ShowPreviewAsync(new ProjectionContent
        {
            Kind = ProjectionContentKind.Text,
            Title = SelectedVerse.Reference,
            Body = SelectedVerse.Text,
            Footer = SelectedBible?.Name,
            SourceType = ServiceItemType.Verse
        });

        StatusMessage = $"Vista previa de {SelectedVerse.Reference}.";
    }

    [RelayCommand]
    private async Task ProjectSelectedVerseAsync()
    {
        if (SelectedVerse is null)
        {
            return;
        }

        await _projectionService.ProjectAsync(new ProjectionContent
        {
            Kind = ProjectionContentKind.Text,
            Title = SelectedVerse.Reference,
            Body = SelectedVerse.Text,
            Footer = SelectedBible?.Name,
            SourceType = ServiceItemType.Verse
        });

        StatusMessage = $"Versiculo proyectado: {SelectedVerse.Reference}.";
    }

    [RelayCommand]
    private Task AddSelectedSongToServiceAsync()
    {
        if (SelectedSong is null)
        {
            return Task.CompletedTask;
        }

        ActiveServiceItems.Add(new ServiceItem
        {
            ServiceId = SelectedService?.Id ?? Guid.Empty,
            SortOrder = ActiveServiceItems.Count + 1,
            ItemType = ServiceItemType.Song,
            Title = SelectedSong.Title,
            Content = string.Join(Environment.NewLine + Environment.NewLine, SelectedSong.Sections.OrderBy(section => section.SortOrder).Select(section => section.Content)),
            Notes = $"Cancion: {SelectedSong.Title}",
            ReferenceId = SelectedSong.Id
        });

        StatusMessage = $"Cancion agregada al servicio: {SelectedSong.Title}.";
        return Task.CompletedTask;
    }

    [RelayCommand]
    private Task AddSelectedVerseToServiceAsync()
    {
        if (SelectedVerse is null)
        {
            return Task.CompletedTask;
        }

        ActiveServiceItems.Add(new ServiceItem
        {
            ServiceId = SelectedService?.Id ?? Guid.Empty,
            SortOrder = ActiveServiceItems.Count + 1,
            ItemType = ServiceItemType.Verse,
            Title = SelectedVerse.Reference,
            Content = SelectedVerse.Text,
            Notes = $"Biblia: {SelectedBible?.Name}",
            ReferenceId = SelectedVerse.Id
        });

        StatusMessage = $"Versiculo agregado al servicio: {SelectedVerse.Reference}.";
        return Task.CompletedTask;
    }

    [RelayCommand]
    private async Task AddVideoToServiceAsync()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Video (*.mp4;*.mkv)|*.mp4;*.mkv|Todos los archivos (*.*)|*.*"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        await _mediaAssetRepository.UpsertAsync(new MediaAsset
        {
            Name = Path.GetFileNameWithoutExtension(dialog.FileName),
            FilePath = dialog.FileName,
            AssetType = MediaAssetType.Video,
            CreatedAt = DateTimeOffset.Now
        });

        ActiveServiceItems.Add(new ServiceItem
        {
            ServiceId = SelectedService?.Id ?? Guid.Empty,
            SortOrder = ActiveServiceItems.Count + 1,
            ItemType = ServiceItemType.Video,
            Title = Path.GetFileNameWithoutExtension(dialog.FileName),
            Content = "Reproduccion nativa optimizada",
            Notes = "Video agregado al servicio",
            FilePath = dialog.FileName
        });

        await LoadStaticResourceGroupsAsync();
        StatusMessage = $"Video agregado al servicio: {Path.GetFileName(dialog.FileName)}.";
    }

    [RelayCommand]
    private async Task AddImageToServiceAsync()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Imagen (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png|Todos los archivos (*.*)|*.*"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        await _mediaAssetRepository.UpsertAsync(new MediaAsset
        {
            Name = Path.GetFileNameWithoutExtension(dialog.FileName),
            FilePath = dialog.FileName,
            AssetType = MediaAssetType.Image,
            CreatedAt = DateTimeOffset.Now
        });

        ActiveServiceItems.Add(new ServiceItem
        {
            ServiceId = SelectedService?.Id ?? Guid.Empty,
            SortOrder = ActiveServiceItems.Count + 1,
            ItemType = ServiceItemType.Image,
            Title = Path.GetFileNameWithoutExtension(dialog.FileName),
            Content = "Imagen precargada",
            Notes = "Imagen agregada al servicio",
            FilePath = dialog.FileName
        });

        await LoadStaticResourceGroupsAsync();
        StatusMessage = $"Imagen agregada al servicio: {Path.GetFileName(dialog.FileName)}.";
    }

    [RelayCommand]
    private Task AddSelectedImageResourceToServiceAsync()
    {
        if (SelectedImageResource is null)
        {
            return Task.CompletedTask;
        }

        ActiveServiceItems.Add(new ServiceItem
        {
            ServiceId = SelectedService?.Id ?? Guid.Empty,
            SortOrder = ActiveServiceItems.Count + 1,
            ItemType = ServiceItemType.Image,
            Title = SelectedImageResource.Name,
            Content = "Imagen de biblioteca",
            Notes = "Desde biblioteca multimedia",
            FilePath = SelectedImageResource.FilePath
        });

        StatusMessage = $"Imagen agregada desde biblioteca: {SelectedImageResource.Name}.";
        return Task.CompletedTask;
    }

    [RelayCommand]
    private Task AddSelectedVideoResourceToServiceAsync()
    {
        if (SelectedVideoResource is null)
        {
            return Task.CompletedTask;
        }

        ActiveServiceItems.Add(new ServiceItem
        {
            ServiceId = SelectedService?.Id ?? Guid.Empty,
            SortOrder = ActiveServiceItems.Count + 1,
            ItemType = ServiceItemType.Video,
            Title = SelectedVideoResource.Name,
            Content = "Video de biblioteca",
            Notes = "Desde biblioteca multimedia",
            FilePath = SelectedVideoResource.FilePath
        });

        StatusMessage = $"Video agregado desde biblioteca: {SelectedVideoResource.Name}.";
        return Task.CompletedTask;
    }

    [RelayCommand]
    private async Task SaveProjectionSettingsAsync()
    {
        await _projectionSettingsService.SaveAsync(ProjectionSettings);
        StatusMessage = "Configuracion de proyeccion guardada.";
    }

    [RelayCommand]
    private async Task ResetProjectionSettingsAsync()
    {
        await _projectionSettingsService.ResetAsync();
        ProjectionSettings = _projectionSettingsService.Current.Clone();
        StatusMessage = "Configuracion de proyeccion restaurada.";
    }

    [RelayCommand]
    private async Task SaveServiceAsync()
    {
        var service = SelectedService ?? new Service
        {
            Name = string.IsNullOrWhiteSpace(ServiceName) ? $"Servicio {DateTime.Now:yyyy-MM-dd HH:mm}" : ServiceName.Trim(),
            CreatedAt = DateTimeOffset.Now
        };

        service.Name = string.IsNullOrWhiteSpace(ServiceName) ? service.Name : ServiceName.Trim();
        service.ThemePresetName = string.IsNullOrWhiteSpace(ThemePresetName) ? null : ThemePresetName.Trim();

        service.Items = ActiveServiceItems.Select((item, index) =>
        {
            item.ServiceId = service.Id;
            item.SortOrder = index + 1;
            return item;
        }).ToList();

        await _serviceRepository.UpsertAsync(service);
        await LoadServicesAsync();
        await LoadStaticResourceGroupsAsync();
        SelectedService = Services.FirstOrDefault(item => item.Id == service.Id);
        StatusMessage = $"Servicio '{service.Name}' guardado.";
    }

    [RelayCommand]
    private Task NewServiceAsync()
    {
        SelectedService = null;
        ServiceName = string.Empty;
        ThemePresetName = string.Empty;
        SelectedServiceItem = null;
        SelectedServiceItemNotes = string.Empty;
        ActiveServiceItems.Clear();
        StatusMessage = "Nuevo servicio listo para editar.";
        return Task.CompletedTask;
    }

    [RelayCommand]
    private async Task DeleteSelectedServiceAsync()
    {
        if (SelectedService is null)
        {
            StatusMessage = "No hay servicio seleccionado.";
            return;
        }

        var deletedName = SelectedService.Name;
        await _serviceRepository.DeleteAsync(SelectedService.Id);
        await LoadServicesAsync();

        if (Services.Count > 0)
        {
            SelectedService = Services.First();
        }
        else
        {
            await NewServiceAsync();
        }

        StatusMessage = $"Servicio eliminado: {deletedName}.";
    }

    [RelayCommand]
    private async Task BlackoutLiveAsync()
    {
        await _projectionService.BlackoutAsync();
        StatusMessage = "Pantalla en vivo en blackout.";
    }

    [RelayCommand]
    private async Task ImportBibleAsync()
    {
        var bible = await ImportBibleByFilePickerAsync();
        if (bible is null)
        {
            return;
        }

        await LoadBiblesAsync();
        SelectedBible = Bibles.FirstOrDefault(item => item.Id == bible.Id);
        StatusMessage = $"Biblia importada: {bible.Name}.";
    }

    [RelayCommand]
    private async Task ImportBiblesFromFolderAsync()
    {
        var biblesFolder = FindBiblesFolder();

        if (biblesFolder is null)
        {
            StatusMessage = "No se encontró la carpeta de biblias.";
            return;
        }

        var sqliteFiles = Directory.GetFiles(biblesFolder, "*.sqlite");
        if (sqliteFiles.Length == 0)
        {
            StatusMessage = "No se encontraron archivos SQLite en la carpeta de biblias.";
            return;
        }

        var importedCount = 0;
        var skippedCount = 0;

        foreach (var filePath in sqliteFiles)
        {
            try
            {
                var fileName = Path.GetFileNameWithoutExtension(filePath);
                
                // Check if bible is already imported
                if (Bibles.Any(b => b.Name.Equals(fileName, StringComparison.OrdinalIgnoreCase)))
                {
                    skippedCount++;
                    continue;
                }

                await _importBibleUseCase.ImportFromSqliteAsync(filePath);
                importedCount++;
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error al importar {Path.GetFileName(filePath)}: {ex.Message}";
                return;
            }
        }

        await LoadBiblesAsync();
        
        if (importedCount > 0)
        {
            StatusMessage = $"Se importaron {importedCount} biblias correctamente. {skippedCount} ya existían.";
        }
        else
        {
            StatusMessage = $"No se importaron nuevas biblias. {skippedCount} ya existían.";
        }
    }

    [RelayCommand]
    private Task ToggleDarkModeAsync()
    {
        _themeSettingsService.IsDarkMode = !_themeSettingsService.IsDarkMode;
        StatusMessage = _themeSettingsService.IsDarkMode ? "Modo oscuro activado." : "Modo claro activado.";
        return Task.CompletedTask;
    }

    [RelayCommand]
    private Task SelectBackgroundVideoAsync()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Video (*.mp4;*.mkv)|*.mp4;*.mkv|Todos los archivos (*.*)|*.*"
        };

        if (dialog.ShowDialog() == true)
        {
            ProjectionSettings.BackgroundVideoPath = dialog.FileName;
            StatusMessage = $"Video de fondo seleccionado: {Path.GetFileName(dialog.FileName)}.";
        }

        return Task.CompletedTask;
    }

    [RelayCommand]
    private async Task SaveThemePresetAsync()
    {
        var presetName = string.IsNullOrWhiteSpace(ThemePresetName) ? $"Tema {DateTime.Now:yyyyMMdd-HHmmss}" : ThemePresetName.Trim();
        await _projectionSettingsService.SavePresetAsync(presetName, ProjectionSettings);
        ReloadThemePresets();
        SelectedThemePreset = ThemePresets.FirstOrDefault(item => item.Name == presetName);
        StatusMessage = $"Tema guardado: {presetName}.";
    }

    [RelayCommand]
    private Task LoadSelectedThemePresetAsync()
    {
        if (SelectedThemePreset is null)
        {
            return Task.CompletedTask;
        }

        ProjectionSettings = SelectedThemePreset.Settings.Clone();
        ThemePresetName = SelectedThemePreset.Name;
        StatusMessage = $"Tema cargado: {SelectedThemePreset.Name}.";
        return Task.CompletedTask;
    }

    [RelayCommand]
    private Task AssignThemeToSelectedServiceAsync()
    {
        if (SelectedService is null)
        {
            return Task.CompletedTask;
        }

        SelectedService.ThemePresetName = string.IsNullOrWhiteSpace(ThemePresetName) ? null : ThemePresetName.Trim();
        StatusMessage = $"Tema asignado al servicio: {SelectedService.ThemePresetName ?? "ninguno"}.";
        return Task.CompletedTask;
    }

    [RelayCommand]
    private Task AssignThemeToSelectedItemAsync()
    {
        if (SelectedServiceItem is null)
        {
            return Task.CompletedTask;
        }

        SelectedServiceItem.ThemePresetName = string.IsNullOrWhiteSpace(ThemePresetName) ? null : ThemePresetName.Trim();
        StatusMessage = $"Tema asignado al item: {SelectedServiceItem.ThemePresetName ?? "ninguno"}.";
        return Task.CompletedTask;
    }

    [RelayCommand]
    private Task DeleteSelectedServiceItemAsync()
    {
        if (SelectedServiceItem is null)
        {
            return Task.CompletedTask;
        }

        var removedTitle = SelectedServiceItem.Title;
        ActiveServiceItems.Remove(SelectedServiceItem);
        NormalizeServiceItems();
        SelectedServiceItem = ActiveServiceItems.FirstOrDefault();
        StatusMessage = $"Elemento eliminado del servicio: {removedTitle}.";
        return Task.CompletedTask;
    }

    [RelayCommand]
    private Task MoveSelectedServiceItemUpAsync()
    {
        if (SelectedServiceItem is null)
        {
            return Task.CompletedTask;
        }

        ReorderServiceItem(SelectedServiceItem, Math.Max(0, ActiveServiceItems.IndexOf(SelectedServiceItem) - 1));
        return Task.CompletedTask;
    }

    [RelayCommand]
    private Task MoveSelectedServiceItemDownAsync()
    {
        if (SelectedServiceItem is null)
        {
            return Task.CompletedTask;
        }

        ReorderServiceItem(SelectedServiceItem, Math.Min(ActiveServiceItems.Count - 1, ActiveServiceItems.IndexOf(SelectedServiceItem) + 1));
        return Task.CompletedTask;
    }

    [RelayCommand]
    private async Task CreateDemoServiceAsync()
    {
        var songs = await _songRepository.GetAllAsync();
        var firstSong = songs.FirstOrDefault();
        var service = new Service
        {
            Name = "Culto Dominical Demo",
            CreatedAt = DateTimeOffset.Now,
            Items = firstSong is null
                ? []
                : new[]
                {
                    new ServiceItem
                    {
                        ServiceId = Guid.Empty,
                        SortOrder = 1,
                        ItemType = ServiceItemType.Song,
                        Title = firstSong.Title,
                        Content = string.Join(Environment.NewLine + Environment.NewLine, firstSong.Sections.OrderBy(section => section.SortOrder).Select(section => section.Content)),
                        Notes = "Entrada principal del culto",
                        ReferenceId = firstSong.Id
                    }
                }
        };

        await _serviceRepository.UpsertAsync(service);
        await LoadServicesAsync();
        SelectedService = Services.FirstOrDefault(item => item.Id == service.Id);
        StatusMessage = "Servicio demo creado.";
    }

    private async Task LoadSongsAsync()
    {
        Songs.Clear();
        foreach (var song in await _songRepository.GetAllAsync())
        {
            Songs.Add(song);
        }
    }

    private async Task LoadServicesAsync()
    {
        var selectedServiceId = SelectedService?.Id;
        Services.Clear();
        foreach (var service in await _serviceRepository.GetAllAsync())
        {
            Services.Add(service);
        }

        SelectedService = selectedServiceId is null
            ? Services.FirstOrDefault()
            : Services.FirstOrDefault(service => service.Id == selectedServiceId) ?? Services.FirstOrDefault();
    }

    private async Task LoadBiblesAsync()
    {
        Bibles.Clear();
        foreach (var bible in await _bibleRepository.GetBiblesAsync())
        {
            Bibles.Add(bible);
        }

        SelectedBible ??= Bibles.FirstOrDefault();
    }

    private async Task LoadSelectedServiceAsync(Service? service)
    {
        ActiveServiceItems.Clear();
        if (service is null)
        {
            return;
        }

        var loaded = await _loadServiceUseCase.ExecuteAsync(service.Id);
        if (loaded is null)
        {
            return;
        }

        foreach (var item in loaded.Items.OrderBy(item => item.SortOrder))
        {
            ActiveServiceItems.Add(item);
        }

        SelectedServiceItem = ActiveServiceItems.FirstOrDefault();
    }

    private async Task EnsureSeedDataAsync()
    {
        if ((await _songRepository.GetAllAsync()).Count == 0)
        {
            var song = new Song
            {
                Title = "Sublime Gracia",
                Author = "John Newton"
            };

            song.Sections = new[]
            {
                new SongSection { SongId = song.Id, SortOrder = 1, Label = "Verso 1", Content = "Sublime gracia del Senor\nQue a un infeliz salvo" },
                new SongSection { SongId = song.Id, SortOrder = 2, Label = "Coro", Content = "Fui ciego mas hoy miro yo\nPerdido y el me hallo" }
            };

            await _songRepository.UpsertAsync(song);
        }

        if ((await _bibleRepository.GetBiblesAsync()).Count == 0)
        {
            var bible = new Bible { Name = "RVR60 Demo", Language = "es" };
            var verses = new[]
            {
                new BibleVerse { Id = Guid.NewGuid(), BibleId = bible.Id, Book = "Salmos", Chapter = 23, VerseNumber = 1, Text = "Jehova es mi pastor; nada me faltara." },
                new BibleVerse { Id = Guid.NewGuid(), BibleId = bible.Id, Book = "Juan", Chapter = 3, VerseNumber = 16, Text = "Porque de tal manera amo Dios al mundo, que ha dado a su Hijo unigenito." },
                new BibleVerse { Id = Guid.NewGuid(), BibleId = bible.Id, Book = "Efesios", Chapter = 2, VerseNumber = 8, Text = "Porque por gracia sois salvos por medio de la fe." }
            };

            await _bibleRepository.ImportAsync(bible, verses);
        }

        if ((await _serviceRepository.GetAllAsync()).Count == 0)
        {
            await CreateDemoServiceAsync();
        }
    }

    private async Task LoadProjectionSettingsAsync()
    {
        ProjectionSettings = await _projectionSettingsService.LoadAsync();
        ReloadThemePresets();
    }

    private async Task<Bible?> ImportBibleByFilePickerAsync()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Biblias (*.sqlite;*.db;*.sqlite3;*.html;*.htm;*.csv)|*.sqlite;*.db;*.sqlite3;*.html;*.htm;*.csv|SQLite (*.sqlite;*.db;*.sqlite3)|*.sqlite;*.db;*.sqlite3|HTML (*.html;*.htm)|*.html;*.htm|CSV (*.csv)|*.csv|Todos los archivos (*.*)|*.*"
        };

        if (dialog.ShowDialog() != true)
        {
            return null;
        }

        var extension = Path.GetExtension(dialog.FileName).ToLowerInvariant();
        return extension switch
        {
            ".sqlite" or ".db" or ".sqlite3" => await _importBibleUseCase.ImportFromSqliteAsync(dialog.FileName),
            ".html" or ".htm" => await _importBibleUseCase.ImportFromHtmlAsync(dialog.FileName),
            ".csv" => await _importBibleUseCase.ImportFromCsvAsync(dialog.FileName),
            _ => throw new InvalidOperationException($"Formato de Biblia no soportado: {extension}")
        };
    }

    private async Task LoadStaticResourceGroupsAsync()
    {
        ImageResources.Clear();
        VideoResources.Clear();

        foreach (var asset in await _mediaAssetRepository.GetByTypeAsync(MediaAssetType.Image))
        {
            ImageResources.Add(asset);
        }

        foreach (var asset in await _mediaAssetRepository.GetByTypeAsync(MediaAssetType.Video))
        {
            VideoResources.Add(asset);
        }
    }

    private static string? FindBiblesFolder()
    {
        var candidateRoots = new[]
        {
            Directory.GetCurrentDirectory(),
            AppContext.BaseDirectory
        };

        foreach (var root in candidateRoots.Where(Directory.Exists))
        {
            var current = new DirectoryInfo(root);
            while (current is not null)
            {
                var candidate = Path.Combine(current.FullName, "bibles");
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }

                current = current.Parent;
            }
        }

        return null;
    }

    private void ReloadThemePresets()
    {
        ThemePresets.Clear();
        foreach (var preset in _projectionSettingsService.Presets)
        {
            ThemePresets.Add(preset);
        }
    }

    private void AttachProjectionSettings(ProjectionStyleSettings settings)
    {
        if (_projectionSettingsNotifier is not null)
        {
            _projectionSettingsNotifier.PropertyChanged -= OnProjectionSettingsPropertyChanged;
        }

        _projectionSettingsNotifier = settings;
        _projectionSettingsNotifier.PropertyChanged += OnProjectionSettingsPropertyChanged;
    }

    private void OnProjectionSettingsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        NotifyProjectionValidationStateChanged();
    }

    private void NotifyProjectionValidationStateChanged()
    {
        OnPropertyChanged(nameof(ForegroundColorPreviewBrush));
        OnPropertyChanged(nameof(AccentColorPreviewBrush));
        OnPropertyChanged(nameof(BackgroundColorPreviewBrush));
        OnPropertyChanged(nameof(ForegroundColorValidationBrush));
        OnPropertyChanged(nameof(AccentColorValidationBrush));
        OnPropertyChanged(nameof(BackgroundColorValidationBrush));
        OnPropertyChanged(nameof(BackgroundVideoValidationBrush));
        OnPropertyChanged(nameof(IsForegroundColorValid));
        OnPropertyChanged(nameof(IsAccentColorValid));
        OnPropertyChanged(nameof(IsBackgroundColorValid));
        OnPropertyChanged(nameof(ForegroundColorValidationMessage));
        OnPropertyChanged(nameof(AccentColorValidationMessage));
        OnPropertyChanged(nameof(BackgroundColorValidationMessage));
        OnPropertyChanged(nameof(HasBackgroundVideo));
        OnPropertyChanged(nameof(IsBackgroundVideoPathValid));
        OnPropertyChanged(nameof(BackgroundVideoValidationMessage));
    }

    private static MediaBrush CreatePreviewBrush(string colorValue, MediaColor fallbackColor)
    {
        if (TryParseColor(colorValue, out var parsedColor))
        {
            var brush = new SolidColorBrush(parsedColor);
            brush.Freeze();
            return brush;
        }

        var fallbackBrush = new SolidColorBrush(fallbackColor);
        fallbackBrush.Freeze();
        return fallbackBrush;
    }

    private static bool IsValidColor(string colorValue) => TryParseColor(colorValue, out _);

    private static bool TryParseColor(string colorValue, out MediaColor color)
    {
        try
        {
            var converted = System.Windows.Media.ColorConverter.ConvertFromString(colorValue);
            if (converted is MediaColor parsedColor)
            {
                color = parsedColor;
                return true;
            }
        }
        catch
        {
            // Ignore parse failures and report invalid input through the UI.
        }

        color = default;
        return false;
    }

    private void ApplyThemeOverride(ServiceItem item)
    {
        var themeName = item.ThemePresetName ?? SelectedService?.ThemePresetName;
        if (string.IsNullOrWhiteSpace(themeName))
        {
            return;
        }

        var preset = ThemePresets.FirstOrDefault(entry => string.Equals(entry.Name, themeName, StringComparison.OrdinalIgnoreCase));
        if (preset is not null)
        {
            ProjectionSettings = preset.Settings.Clone();
        }
    }

    private void EnsureFonts()
    {
        if (AvailableFonts.Count > 0)
        {
            return;
        }

        foreach (var font in Fonts.SystemFontFamilies
                     .Select(font => font.Source)
                     .OrderBy(name => name))
        {
            AvailableFonts.Add(font);
        }
    }

    private static IReadOnlyList<SongSection> ParseSongSections(Guid songId, string lyrics)
    {
        var blocks = lyrics.Split([Environment.NewLine + Environment.NewLine], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var sections = new List<SongSection>();

        for (var index = 0; index < blocks.Length; index++)
        {
            var lines = blocks[index].Split([Environment.NewLine], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var label = lines.Length > 1 ? lines[0] : $"Seccion {index + 1}";
            var content = lines.Length > 1 ? string.Join(Environment.NewLine, lines.Skip(1)) : lines.FirstOrDefault() ?? string.Empty;
            sections.Add(new SongSection
            {
                SongId = songId,
                Label = label,
                SortOrder = index + 1,
                Content = content
            });
        }

        return sections;
    }

    public void ReorderServiceItem(ServiceItem draggedItem, int targetIndex)
    {
        var sourceIndex = ActiveServiceItems.IndexOf(draggedItem);
        if (sourceIndex < 0 || targetIndex < 0 || targetIndex >= ActiveServiceItems.Count || sourceIndex == targetIndex)
        {
            return;
        }

        ActiveServiceItems.Move(sourceIndex, targetIndex);
        NormalizeServiceItems();
        SelectedServiceItem = draggedItem;
        StatusMessage = $"Elemento reordenado: {draggedItem.Title}.";
    }

    private void NormalizeServiceItems()
    {
        for (var index = 0; index < ActiveServiceItems.Count; index++)
        {
            ActiveServiceItems[index].SortOrder = index + 1;
            ActiveServiceItems[index].ServiceId = SelectedService?.Id ?? ActiveServiceItems[index].ServiceId;
        }
    }
}
