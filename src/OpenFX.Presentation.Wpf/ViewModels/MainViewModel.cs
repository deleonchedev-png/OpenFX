using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenFX.Application.Models;
using OpenFX.Application.Services;
using OpenFX.Application.UseCases;
using OpenFX.Core.Entities;
using OpenFX.Core.Repositories;

namespace OpenFX.Presentation.Wpf.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly ISongRepository _songRepository;
    private readonly IServiceRepository _serviceRepository;
    private readonly IBibleRepository _bibleRepository;
    private readonly IDisplayMonitorService _displayMonitorService;
    private readonly IProjectionService _projectionService;
    private readonly LoadServiceUseCase _loadServiceUseCase;
    private readonly ProjectItemUseCase _projectItemUseCase;
    private readonly ImportBibleUseCase _importBibleUseCase;
    private readonly SearchVerseUseCase _searchVerseUseCase;
    private readonly IProjectionSettingsService _projectionSettingsService;

    public MainViewModel(
        ISongRepository songRepository,
        IServiceRepository serviceRepository,
        IBibleRepository bibleRepository,
        IDisplayMonitorService displayMonitorService,
        IProjectionService projectionService,
        LoadServiceUseCase loadServiceUseCase,
        ProjectItemUseCase projectItemUseCase,
        ImportBibleUseCase importBibleUseCase,
        SearchVerseUseCase searchVerseUseCase,
        IProjectionSettingsService projectionSettingsService)
    {
        _songRepository = songRepository;
        _serviceRepository = serviceRepository;
        _bibleRepository = bibleRepository;
        _displayMonitorService = displayMonitorService;
        _projectionService = projectionService;
        _loadServiceUseCase = loadServiceUseCase;
        _projectItemUseCase = projectItemUseCase;
        _importBibleUseCase = importBibleUseCase;
        _searchVerseUseCase = searchVerseUseCase;
        _projectionSettingsService = projectionSettingsService;

        _projectionService.StateChanged += (_, _) =>
        {
            PreviewContent = _projectionService.PreviewContent;
            LiveContent = _projectionService.LiveContent;
            OnPropertyChanged(nameof(IsProjectionOpen));
        };

        _projectionSettingsService.SettingsChanged += (_, _) =>
        {
            ProjectionSettings = _projectionSettingsService.Current.Clone();
        };
    }

    public ObservableCollection<DisplayMonitor> Monitors { get; } = [];
    public ObservableCollection<Song> Songs { get; } = [];
    public ObservableCollection<Service> Services { get; } = [];
    public ObservableCollection<ServiceItem> ActiveServiceItems { get; } = [];
    public ObservableCollection<Bible> Bibles { get; } = [];
    public ObservableCollection<BibleVerse> VerseResults { get; } = [];
    public ObservableCollection<ServiceItem> ImageResources { get; } = [];
    public ObservableCollection<ServiceItem> VideoResources { get; } = [];
    public ObservableCollection<ServiceItem> SlideResources { get; } = [];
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
    [ObservableProperty] private string _leftPanelSearchQuery = string.Empty;

    public bool IsProjectionOpen => _projectionService.IsProjectionOpen;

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
        _ = LoadSelectedServiceAsync(value);
    }

    partial void OnSelectedServiceItemChanged(ServiceItem? value)
    {
        SelectedServiceItemNotes = value?.Notes ?? string.Empty;
    }

    partial void OnSelectedServiceItemNotesChanged(string value)
    {
        if (SelectedServiceItem is not null)
        {
            SelectedServiceItem.Notes = value;
        }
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
        LoadStaticResourceGroups();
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
    private async Task ImportBibleSqliteAsync()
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
    private Task AddVideoToServiceAsync()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Video (*.mp4;*.mkv)|*.mp4;*.mkv|Todos los archivos (*.*)|*.*"
        };

        if (dialog.ShowDialog() != true)
        {
            return Task.CompletedTask;
        }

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

        LoadStaticResourceGroups();
        StatusMessage = $"Video agregado al servicio: {Path.GetFileName(dialog.FileName)}.";
        return Task.CompletedTask;
    }

    [RelayCommand]
    private Task AddImageToServiceAsync()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Imagen (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png|Todos los archivos (*.*)|*.*"
        };

        if (dialog.ShowDialog() != true)
        {
            return Task.CompletedTask;
        }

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

        LoadStaticResourceGroups();
        StatusMessage = $"Imagen agregada al servicio: {Path.GetFileName(dialog.FileName)}.";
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

        service.Items = ActiveServiceItems.Select((item, index) =>
        {
            item.ServiceId = service.Id;
            item.SortOrder = index + 1;
            return item;
        }).ToList();

        await _serviceRepository.UpsertAsync(service);
        await LoadServicesAsync();
        LoadStaticResourceGroups();
        SelectedService = Services.FirstOrDefault(item => item.Id == service.Id);
        StatusMessage = $"Servicio '{service.Name}' guardado.";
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
    private Task DeleteSelectedServiceItemAsync()
    {
        if (SelectedServiceItem is null)
        {
            return Task.CompletedTask;
        }

        var removedTitle = SelectedServiceItem.Title;
        ActiveServiceItems.Remove(SelectedServiceItem);
        NormalizeServiceItems();
        LoadStaticResourceGroups();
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
        Services.Clear();
        foreach (var service in await _serviceRepository.GetAllAsync())
        {
            Services.Add(service);
        }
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

    private void LoadStaticResourceGroups()
    {
        ImageResources.Clear();
        VideoResources.Clear();
        SlideResources.Clear();

        foreach (var service in Services)
        {
            foreach (var item in service.Items.Where(item => item.ItemType == ServiceItemType.Image))
            {
                ImageResources.Add(item);
            }

            foreach (var item in service.Items.Where(item => item.ItemType == ServiceItemType.Video))
            {
                VideoResources.Add(item);
            }
        }

        SlideResources.Add(new ServiceItem
        {
            Title = "Diapositiva en blanco",
            Content = "Contenido libre para anuncios o cuentas regresivas",
            Notes = "Placeholder de diapositiva",
            ItemType = ServiceItemType.Image
        });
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
