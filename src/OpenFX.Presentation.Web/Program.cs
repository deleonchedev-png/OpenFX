using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Extensions.FileProviders;
using OpenFX.Application.Models;
using OpenFX.Application.Services;
using OpenFX.Core.Entities;
using OpenFX.Core.Repositories;
using OpenFX.Infrastructure.Persistence;
using OpenFX.Infrastructure.Repositories;
using OpenFX.Infrastructure.Services;
using OpenFX.Presentation.Web;

var builder = WebApplication.CreateBuilder(args);

var dataDirectory = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "OpenFX");

Directory.CreateDirectory(dataDirectory);

var databasePath = Path.Combine(dataDirectory, "openfx.db");
var settingsPath = Path.Combine(dataDirectory, "projection-settings.json");

DapperTypeHandlers.Register();

builder.Services.AddSingleton(new SqliteConnectionFactory($"Data Source={databasePath}"));
builder.Services.AddSingleton<SqliteDatabaseInitializer>();
builder.Services.AddSingleton<IProjectionSettingsService>(_ => new ProjectionSettingsService(settingsPath));
builder.Services.AddSingleton<ProjectionRuntimeState>();

builder.Services.AddSingleton<ISongRepository, SongRepository>();
builder.Services.AddSingleton<IServiceRepository, ServiceRepository>();
builder.Services.AddSingleton<IBibleRepository, BibleRepository>();
builder.Services.AddSingleton<IMediaAssetRepository, MediaAssetRepository>();
builder.Services.AddSingleton<IBibleImportService, BibleImportService>();

var app = builder.Build();

await app.Services.GetRequiredService<SqliteDatabaseInitializer>().InitializeAsync();
await app.Services.GetRequiredService<IProjectionSettingsService>().LoadAsync();

app.UseDefaultFiles();
app.UseStaticFiles();

var biblesFolder = Path.Combine(app.Environment.ContentRootPath, "..", "..", "bibles");
if (Directory.Exists(biblesFolder))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(Path.GetFullPath(biblesFolder)),
        RequestPath = "/bibles"
    });
}

app.MapGet("/api/dashboard", async (
    ISongRepository songRepository,
    IServiceRepository serviceRepository,
    IBibleRepository bibleRepository,
    IMediaAssetRepository mediaAssetRepository,
    IProjectionSettingsService projectionSettingsService,
    CancellationToken cancellationToken) =>
{
    var songs = await songRepository.GetAllAsync(cancellationToken);
    var services = await serviceRepository.GetAllAsync(cancellationToken);
    var bibles = await bibleRepository.GetBiblesAsync(cancellationToken);
    var media = await mediaAssetRepository.GetAllAsync(cancellationToken);

    return Results.Ok(new DashboardDto(
        Songs: songs.Count,
        Services: services.Count,
        Bibles: bibles.Count,
        Images: media.Count(asset => asset.AssetType == MediaAssetType.Image),
        Videos: media.Count(asset => asset.AssetType == MediaAssetType.Video),
        ThemePresets: projectionSettingsService.Presets.Count,
        RecentServices: services
            .OrderByDescending(service => service.CreatedAt)
            .Take(5)
            .Select(MapServiceCard)
            .ToArray(),
        RecentSongs: songs
            .Take(8)
            .Select(song => new SongCardDto(song.Id, song.Title, song.Author, song.Sections.Count))
            .ToArray(),
        AvailableModules: new[]
        {
            "Biblioteca de canciones",
            "Biblias y búsqueda de versículos",
            "Planeación de servicios",
            "Temas de proyección",
            "Media library",
            "API para futuro cliente desktop/web empaquetado"
        }));
});

app.MapGet("/api/songs", async (string? query, ISongRepository songRepository, CancellationToken cancellationToken) =>
{
    var songs = string.IsNullOrWhiteSpace(query)
        ? await songRepository.GetAllAsync(cancellationToken)
        : await songRepository.SearchAsync(query, cancellationToken);

    return Results.Ok(songs.Select(song => new SongDetailsDto(
        song.Id,
        song.Title,
        song.Author,
        song.Sections.Select(section => new SongSectionDto(section.Label, section.SortOrder, section.Content)).ToArray())));
});

app.MapPost("/api/songs", async (SongUpsertRequest request, ISongRepository songRepository, CancellationToken cancellationToken) =>
{
    var song = MapSong(request);
    await songRepository.UpsertAsync(song, cancellationToken);
    return Results.Ok(new SongMutationResponse(song.Id, song.Title, "Cancion guardada."));
});

app.MapPut("/api/songs/{id:guid}", async (Guid id, SongUpsertRequest request, ISongRepository songRepository, CancellationToken cancellationToken) =>
{
    var song = MapSong(request, id);
    await songRepository.UpsertAsync(song, cancellationToken);
    return Results.Ok(new SongMutationResponse(song.Id, song.Title, "Cancion actualizada."));
});

app.MapDelete("/api/songs/{id:guid}", async (Guid id, ISongRepository songRepository, CancellationToken cancellationToken) =>
{
    await songRepository.DeleteAsync(id, cancellationToken);
    return Results.Ok(new MutationStatusResponse("Cancion eliminada."));
});

app.MapGet("/api/services", async (IServiceRepository serviceRepository, CancellationToken cancellationToken) =>
{
    var services = await serviceRepository.GetAllAsync(cancellationToken);
    return Results.Ok(services
        .OrderByDescending(service => service.CreatedAt)
        .Select(service => new ServiceDetailsDto(
            service.Id,
            service.Name,
            service.CreatedAt,
            service.ThemePresetName,
            service.Items.Select(item => new ServiceItemDto(
                item.Id,
                item.SortOrder,
                item.ItemType.ToString(),
                item.Title,
                item.Content,
                item.Notes,
                item.ThemePresetName,
                item.FilePath)).ToArray())));
});

app.MapPost("/api/services", async (ServiceUpsertRequest request, IServiceRepository serviceRepository, CancellationToken cancellationToken) =>
{
    var service = MapService(request);
    await serviceRepository.UpsertAsync(service, cancellationToken);
    return Results.Ok(new MutationStatusResponse("Servicio guardado."));
});

app.MapPut("/api/services/{id:guid}", async (Guid id, ServiceUpsertRequest request, IServiceRepository serviceRepository, CancellationToken cancellationToken) =>
{
    var service = MapService(request, id);
    await serviceRepository.UpsertAsync(service, cancellationToken);
    return Results.Ok(new MutationStatusResponse("Servicio actualizado."));
});

app.MapDelete("/api/services/{id:guid}", async (Guid id, IServiceRepository serviceRepository, CancellationToken cancellationToken) =>
{
    await serviceRepository.DeleteAsync(id, cancellationToken);
    return Results.Ok(new MutationStatusResponse("Servicio eliminado."));
});

app.MapGet("/api/bibles", async (IBibleRepository bibleRepository, CancellationToken cancellationToken) =>
{
    var bibles = await bibleRepository.GetBiblesAsync(cancellationToken);
    return Results.Ok(bibles.Select(bible => new BibleDto(bible.Id, bible.Name, bible.Language)));
});

app.MapGet("/api/bibles/{bibleId:guid}/search", async (
    Guid bibleId,
    string q,
    IBibleRepository bibleRepository,
    CancellationToken cancellationToken) =>
{
    var verses = await bibleRepository.SearchVersesAsync(bibleId, q, 20, cancellationToken);
    return Results.Ok(verses.Select(verse => new BibleVerseDto(
        verse.Id,
        verse.BibleId,
        verse.Reference,
        verse.Text)));
});

app.MapGet("/api/bibles/{bibleId:guid}/reference", async (
    Guid bibleId,
    string reference,
    IBibleRepository bibleRepository,
    CancellationToken cancellationToken) =>
{
    var parsedReference = TryParseVerseReference(reference);
    if (parsedReference is null)
    {
        return Results.BadRequest(new MutationStatusResponse("Referencia invalida. Usa un formato como Juan 3:16 o Juan 3:16-17."));
    }

    var verses = await bibleRepository.GetVerseRangeAsync(
        bibleId,
        parsedReference.Book,
        parsedReference.Chapter,
        parsedReference.StartVerse,
        parsedReference.EndVerse,
        cancellationToken);

    return Results.Ok(verses.Select(verse => new BibleVerseDto(
        verse.Id,
        verse.BibleId,
        verse.Reference,
        verse.Text)));
});

app.MapPost("/api/bibles/import", async (
    BibleImportRequest request,
    IBibleImportService bibleImportService,
    IBibleRepository bibleRepository,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.FilePath))
    {
        return Results.BadRequest(new MutationStatusResponse("La ruta del archivo es obligatoria."));
    }

    if (!File.Exists(request.FilePath))
    {
        return Results.BadRequest(new MutationStatusResponse("El archivo indicado no existe."));
    }

    var importMode = string.IsNullOrWhiteSpace(request.Format)
        ? Path.GetExtension(request.FilePath).TrimStart('.').ToLowerInvariant()
        : request.Format.Trim().ToLowerInvariant();

    var result = importMode switch
    {
        "sqlite" or "db" or "sqlite3" => await bibleImportService.ImportFromSqliteAsync(request.FilePath, cancellationToken),
        "html" or "htm" => await bibleImportService.ImportFromHtmlAsync(request.FilePath, cancellationToken),
        "csv" => await bibleImportService.ImportFromCsvAsync(request.FilePath, cancellationToken),
        _ => throw new InvalidOperationException("Formato de Biblia no soportado.")
    };

    if (!string.IsNullOrWhiteSpace(request.Name))
    {
        result.Bible.Name = request.Name.Trim();
    }

    if (!string.IsNullOrWhiteSpace(request.Language))
    {
        result.Bible.Language = request.Language.Trim();
    }

    await bibleRepository.ImportAsync(result.Bible, result.Verses, cancellationToken);
    return Results.Ok(new MutationStatusResponse($"Biblia importada: {result.Bible.Name}."));
});

app.MapGet("/api/media", async (IMediaAssetRepository mediaAssetRepository, CancellationToken cancellationToken) =>
{
    var assets = await mediaAssetRepository.GetAllAsync(cancellationToken);
    return Results.Ok(assets.Select(asset => new MediaAssetDto(
        asset.Id,
        asset.Name,
        asset.AssetType.ToString(),
        asset.FilePath,
        asset.CreatedAt)));
});

app.MapPost("/api/media", async (MediaAssetWriteRequest request, IMediaAssetRepository mediaAssetRepository, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.FilePath))
    {
        return Results.BadRequest(new MutationStatusResponse("Nombre y ruta son obligatorios."));
    }

    if (!File.Exists(request.FilePath))
    {
        return Results.BadRequest(new MutationStatusResponse("La ruta del archivo no existe."));
    }

    if (!Enum.TryParse<MediaAssetType>(request.AssetType, true, out var assetType))
    {
        return Results.BadRequest(new MutationStatusResponse("Tipo de media no valido."));
    }

    var asset = new MediaAsset
    {
        Id = request.Id ?? Guid.NewGuid(),
        Name = request.Name.Trim(),
        FilePath = request.FilePath.Trim(),
        AssetType = assetType,
        CreatedAt = DateTimeOffset.UtcNow
    };

    await mediaAssetRepository.UpsertAsync(asset, cancellationToken);
    return Results.Ok(new MutationStatusResponse("Media guardada."));
});

app.MapDelete("/api/media/{id:guid}", async (Guid id, IMediaAssetRepository mediaAssetRepository, CancellationToken cancellationToken) =>
{
    await mediaAssetRepository.DeleteAsync(id, cancellationToken);
    return Results.Ok(new MutationStatusResponse("Media eliminada."));
});

app.MapGet("/api/files", (string path) =>
{
    if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
    {
        return Results.NotFound();
    }

    var extension = Path.GetExtension(path).ToLowerInvariant();
    var contentType = extension switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".gif" => "image/gif",
        ".mp4" => "video/mp4",
        ".mkv" => "video/x-matroska",
        ".webm" => "video/webm",
        _ => "application/octet-stream"
    };

    return Results.File(path, contentType, enableRangeProcessing: true);
});

app.MapGet("/api/settings/projection", (IProjectionSettingsService projectionSettingsService) =>
{
    var current = projectionSettingsService.Current;
    return Results.Ok(new ProjectionSettingsDto(
        current.FontFamily,
        current.TitleFontSize,
        current.BodyFontSize,
        current.FooterFontSize,
        current.ForegroundColor,
        current.AccentColor,
        current.BackgroundColor,
        current.OverlayOpacity,
        current.TextAlignment,
        current.ContentPadding,
        current.BackgroundVideoPath,
        current.BackgroundVideoLoop,
        projectionSettingsService.Presets.Select(preset => preset.Name).ToArray()));
});

app.MapGet("/api/settings/projection/presets", async (
    IProjectionSettingsService projectionSettingsService,
    CancellationToken cancellationToken) =>
{
    var presets = await projectionSettingsService.LoadPresetsAsync(cancellationToken);
    return Results.Ok(presets.Select(preset => new ProjectionPresetDto(
        preset.Name,
        new ProjectionSettingsDto(
            preset.Settings.FontFamily,
            preset.Settings.TitleFontSize,
            preset.Settings.BodyFontSize,
            preset.Settings.FooterFontSize,
            preset.Settings.ForegroundColor,
            preset.Settings.AccentColor,
            preset.Settings.BackgroundColor,
            preset.Settings.OverlayOpacity,
            preset.Settings.TextAlignment,
            preset.Settings.ContentPadding,
            preset.Settings.BackgroundVideoPath,
            preset.Settings.BackgroundVideoLoop,
            Array.Empty<string>()))));
});

app.MapPut("/api/settings/projection", async (
    ProjectionSettingsWriteRequest request,
    IProjectionSettingsService projectionSettingsService,
    CancellationToken cancellationToken) =>
{
    if (!string.IsNullOrWhiteSpace(request.BackgroundVideoPath) && !File.Exists(request.BackgroundVideoPath))
    {
        return Results.BadRequest(new MutationStatusResponse("La ruta del video de fondo no existe."));
    }

    var settings = new ProjectionStyleSettings
    {
        FontFamily = string.IsNullOrWhiteSpace(request.FontFamily) ? "Segoe UI" : request.FontFamily.Trim(),
        TitleFontSize = Clamp(request.TitleFontSize, 12, 160, 32),
        BodyFontSize = Clamp(request.BodyFontSize, 12, 220, 46),
        FooterFontSize = Clamp(request.FooterFontSize, 10, 120, 24),
        ForegroundColor = NormalizeColorOrDefault(request.ForegroundColor, "#FFFFFFFF"),
        AccentColor = NormalizeColorOrDefault(request.AccentColor, "#FFD0D8E4"),
        BackgroundColor = NormalizeColorOrDefault(request.BackgroundColor, "#FF050607"),
        OverlayOpacity = Clamp(request.OverlayOpacity, 0, 1, 0.75),
        TextAlignment = string.IsNullOrWhiteSpace(request.TextAlignment) ? "Center" : request.TextAlignment.Trim(),
        ContentPadding = Clamp(request.ContentPadding, 0, 240, 48),
        BackgroundVideoPath = request.BackgroundVideoPath?.Trim() ?? string.Empty,
        BackgroundVideoLoop = request.BackgroundVideoLoop
    };

    await projectionSettingsService.SaveAsync(settings, cancellationToken);
    return Results.Ok(new MutationStatusResponse("Configuracion de proyeccion guardada."));
});

app.MapPost("/api/settings/projection/reset", async (
    IProjectionSettingsService projectionSettingsService,
    CancellationToken cancellationToken) =>
{
    await projectionSettingsService.ResetAsync(cancellationToken);
    return Results.Ok(new MutationStatusResponse("Configuracion restablecida."));
});

app.MapPost("/api/settings/projection/presets", async (
    ProjectionPresetWriteRequest request,
    IProjectionSettingsService projectionSettingsService,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Name))
    {
        return Results.BadRequest(new MutationStatusResponse("El nombre del preset es obligatorio."));
    }

    var settings = new ProjectionStyleSettings
    {
        FontFamily = string.IsNullOrWhiteSpace(request.Settings.FontFamily) ? "Segoe UI" : request.Settings.FontFamily.Trim(),
        TitleFontSize = Clamp(request.Settings.TitleFontSize, 12, 160, 32),
        BodyFontSize = Clamp(request.Settings.BodyFontSize, 12, 220, 46),
        FooterFontSize = Clamp(request.Settings.FooterFontSize, 10, 120, 24),
        ForegroundColor = NormalizeColorOrDefault(request.Settings.ForegroundColor, "#FFFFFFFF"),
        AccentColor = NormalizeColorOrDefault(request.Settings.AccentColor, "#FFD0D8E4"),
        BackgroundColor = NormalizeColorOrDefault(request.Settings.BackgroundColor, "#FF050607"),
        OverlayOpacity = Clamp(request.Settings.OverlayOpacity, 0, 1, 0.75),
        TextAlignment = string.IsNullOrWhiteSpace(request.Settings.TextAlignment) ? "Center" : request.Settings.TextAlignment.Trim(),
        ContentPadding = Clamp(request.Settings.ContentPadding, 0, 240, 48),
        BackgroundVideoPath = request.Settings.BackgroundVideoPath?.Trim() ?? string.Empty,
        BackgroundVideoLoop = request.Settings.BackgroundVideoLoop
    };

    await projectionSettingsService.SavePresetAsync(request.Name.Trim(), settings, cancellationToken);
    return Results.Ok(new MutationStatusResponse("Preset guardado."));
});

app.MapPost("/api/settings/projection/presets/{name}/apply", async (
    string name,
    IProjectionSettingsService projectionSettingsService,
    CancellationToken cancellationToken) =>
{
    var presets = await projectionSettingsService.LoadPresetsAsync(cancellationToken);
    var preset = presets.FirstOrDefault(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
    if (preset is null)
    {
        return Results.NotFound(new MutationStatusResponse("Preset no encontrado."));
    }

    await projectionSettingsService.SaveAsync(preset.Settings, cancellationToken);
    return Results.Ok(new MutationStatusResponse("Preset aplicado."));
});

app.MapGet("/api/projection/preview", (ProjectionRuntimeState runtimeState) => Results.Ok(MapProjectionContentToDto(runtimeState.Preview)));
app.MapGet("/api/projection/live", (ProjectionRuntimeState runtimeState) => Results.Ok(MapProjectionContentToDto(runtimeState.Live)));

app.MapPost("/api/projection/preview", (ProjectionRequest request, ProjectionRuntimeState runtimeState) =>
{
    runtimeState.SetPreview(MapProjectionContent(request));
    return Results.Ok(new MutationStatusResponse("Vista previa actualizada."));
});

app.MapPost("/api/projection/live", (ProjectionRequest request, ProjectionRuntimeState runtimeState) =>
{
    runtimeState.SetLive(MapProjectionContent(request));
    return Results.Ok(new MutationStatusResponse("Proyeccion en vivo actualizada."));
});

app.MapPost("/api/projection/blackout", (ProjectionRuntimeState runtimeState) =>
{
    runtimeState.Blackout();
    return Results.Ok(new MutationStatusResponse("Blackout activado."));
});

app.Run();

static ServiceCardDto MapServiceCard(Service service)
{
    return new ServiceCardDto(
        service.Id,
        service.Name,
        service.CreatedAt,
        service.Items.Count,
        service.ThemePresetName);
}

static Song MapSong(SongUpsertRequest request, Guid? id = null)
{
    var songId = id ?? request.Id ?? Guid.NewGuid();
    return new Song
    {
        Id = songId,
        Title = request.Title.Trim(),
        Author = request.Author.Trim(),
        Sections = request.Sections
            .OrderBy(section => section.SortOrder)
            .Select(section => new SongSection
            {
                SongId = songId,
                Label = section.Label.Trim(),
                SortOrder = section.SortOrder,
                Content = section.Content.Trim()
            })
            .ToArray()
    };
}

static Service MapService(ServiceUpsertRequest request, Guid? id = null)
{
    var serviceId = id ?? request.Id ?? Guid.NewGuid();
    return new Service
    {
        Id = serviceId,
        Name = request.Name.Trim(),
        CreatedAt = request.CreatedAt ?? DateTimeOffset.Now,
        ThemePresetName = string.IsNullOrWhiteSpace(request.ThemePresetName) ? null : request.ThemePresetName.Trim(),
        Items = request.Items
            .OrderBy(item => item.SortOrder)
            .Select(item => new ServiceItem
            {
                Id = item.Id ?? Guid.NewGuid(),
                ServiceId = serviceId,
                SortOrder = item.SortOrder,
                ItemType = Enum.TryParse<ServiceItemType>(item.ItemType, true, out var parsedType) ? parsedType : ServiceItemType.Song,
                Title = item.Title.Trim(),
                Content = item.Content.Trim(),
                Notes = item.Notes.Trim(),
                ThemePresetName = string.IsNullOrWhiteSpace(item.ThemePresetName) ? null : item.ThemePresetName.Trim(),
                FilePath = string.IsNullOrWhiteSpace(item.FilePath) ? null : item.FilePath.Trim()
            })
            .ToArray()
    };
}

static ProjectionContent MapProjectionContent(ProjectionRequest request)
{
    var kind = Enum.TryParse<ProjectionContentKind>(request.Kind, true, out var parsedKind)
        ? parsedKind
        : ProjectionContentKind.Text;

    ServiceItemType? sourceType = Enum.TryParse<ServiceItemType>(request.SourceType, true, out var parsedSourceType)
        ? parsedSourceType
        : null;

    return new ProjectionContent
    {
        Kind = kind,
        Title = request.Title ?? string.Empty,
        Body = request.Body ?? string.Empty,
        Footer = request.Footer,
        MediaPath = request.MediaPath,
        SourceType = sourceType
    };
}

static ProjectionContentDto MapProjectionContentToDto(ProjectionContent content)
{
    return new ProjectionContentDto(
        content.Kind.ToString(),
        content.Title,
        content.Body,
        content.Footer,
        content.MediaPath,
        content.SourceType?.ToString());
}

static double Clamp(double value, double min, double max, double fallback)
{
    if (double.IsNaN(value) || double.IsInfinity(value))
    {
        return fallback;
    }

    return Math.Clamp(value, min, max);
}

static string NormalizeColorOrDefault(string? value, string fallback)
{
    if (string.IsNullOrWhiteSpace(value))
    {
        return fallback;
    }

    var normalized = value.Trim().ToUpperInvariant();
    var isValid = normalized.Length is 7 or 9
        && normalized[0] == '#'
        && normalized[1..].All(Uri.IsHexDigit);

    return isValid ? normalized : fallback;
}

static VerseReference? TryParseVerseReference(string reference)
{
    if (string.IsNullOrWhiteSpace(reference))
    {
        return null;
    }

    var match = Regex.Match(reference.Trim(), @"^(?<book>.+?)\s+(?<chapter>\d+):(?<start>\d+)(?:-(?<end>\d+))?$");
    if (!match.Success)
    {
        return null;
    }

    var startVerse = int.Parse(match.Groups["start"].Value);
    var endVerse = match.Groups["end"].Success ? int.Parse(match.Groups["end"].Value) : startVerse;
    if (endVerse < startVerse)
    {
        (startVerse, endVerse) = (endVerse, startVerse);
    }

    return new VerseReference(
        match.Groups["book"].Value.Trim(),
        int.Parse(match.Groups["chapter"].Value),
        startVerse,
        endVerse);
}

internal sealed record DashboardDto(
    int Songs,
    int Services,
    int Bibles,
    int Images,
    int Videos,
    int ThemePresets,
    IReadOnlyList<ServiceCardDto> RecentServices,
    IReadOnlyList<SongCardDto> RecentSongs,
    IReadOnlyList<string> AvailableModules);

internal sealed record ServiceCardDto(
    Guid Id,
    string Name,
    DateTimeOffset CreatedAt,
    int ItemCount,
    string? ThemePresetName);

internal sealed record SongCardDto(
    Guid Id,
    string Title,
    string Author,
    int Sections);

internal sealed record SongDetailsDto(
    Guid Id,
    string Title,
    string Author,
    IReadOnlyList<SongSectionDto> Sections);

internal sealed record SongSectionDto(
    string Label,
    int SortOrder,
    string Content);

internal sealed record ServiceDetailsDto(
    Guid Id,
    string Name,
    DateTimeOffset CreatedAt,
    string? ThemePresetName,
    IReadOnlyList<ServiceItemDto> Items);

internal sealed record ServiceItemDto(
    Guid Id,
    int SortOrder,
    string ItemType,
    string Title,
    string Content,
    string Notes,
    string? ThemePresetName,
    string? FilePath);

internal sealed record BibleDto(
    Guid Id,
    string Name,
    string Language);

internal sealed record BibleImportRequest(
    string FilePath,
    string? Format,
    string? Name,
    string? Language);

internal sealed record BibleVerseDto(
    Guid Id,
    Guid BibleId,
    string Reference,
    string Text);

internal sealed record MediaAssetDto(
    Guid Id,
    string Name,
    string AssetType,
    string FilePath,
    DateTimeOffset CreatedAt);

internal sealed record MediaAssetWriteRequest(
    Guid? Id,
    string Name,
    string FilePath,
    string AssetType);

internal sealed record ProjectionSettingsDto(
    string FontFamily,
    double TitleFontSize,
    double BodyFontSize,
    double FooterFontSize,
    string ForegroundColor,
    string AccentColor,
    string BackgroundColor,
    double OverlayOpacity,
    string TextAlignment,
    double ContentPadding,
    string BackgroundVideoPath,
    bool BackgroundVideoLoop,
    IReadOnlyList<string> Presets);

internal sealed record ProjectionPresetDto(
    string Name,
    ProjectionSettingsDto Settings);

internal sealed record SongUpsertRequest(
    Guid? Id,
    string Title,
    string Author,
    IReadOnlyList<SongSectionDto> Sections);

internal sealed record SongMutationResponse(
    Guid Id,
    string Title,
    string Message);

internal sealed record ServiceUpsertRequest(
    Guid? Id,
    string Name,
    DateTimeOffset? CreatedAt,
    string? ThemePresetName,
    IReadOnlyList<ServiceItemWriteDto> Items);

internal sealed record ServiceItemWriteDto(
    Guid? Id,
    int SortOrder,
    string ItemType,
    string Title,
    string Content,
    string Notes,
    string? ThemePresetName,
    string? FilePath);

internal sealed record MutationStatusResponse(string Message);

internal sealed record ProjectionRequest(
    string Kind,
    string? Title,
    string? Body,
    string? Footer,
    string? MediaPath,
    string? SourceType);

internal sealed record ProjectionContentDto(
    string Kind,
    string Title,
    string Body,
    string? Footer,
    string? MediaPath,
    string? SourceType);

internal sealed record ProjectionSettingsWriteRequest(
    string FontFamily,
    double TitleFontSize,
    double BodyFontSize,
    double FooterFontSize,
    string ForegroundColor,
    string AccentColor,
    string BackgroundColor,
    double OverlayOpacity,
    string TextAlignment,
    double ContentPadding,
    string? BackgroundVideoPath,
    bool BackgroundVideoLoop);

internal sealed record ProjectionPresetWriteRequest(
    string Name,
    ProjectionSettingsWriteRequest Settings);

internal sealed record VerseReference(
    string Book,
    int Chapter,
    int StartVerse,
    int EndVerse);
