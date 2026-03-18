using System.Text.RegularExpressions;
using System.Globalization;
using HtmlAgilityPack;
using Microsoft.Data.Sqlite;
using OpenFX.Application.Services;
using OpenFX.Core.Entities;

namespace OpenFX.Infrastructure.Services;

public sealed class BibleImportService : IBibleImportService
{
    public async Task<(Bible Bible, IReadOnlyList<BibleVerse> Verses)> ImportFromSqliteAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var builder = new SqliteConnectionStringBuilder { DataSource = filePath, Mode = SqliteOpenMode.ReadOnly };
        await using var connection = new SqliteConnection(builder.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        var bibleName = Path.GetFileNameWithoutExtension(filePath);
        var bible = new Bible
        {
            Id = Guid.NewGuid(),
            Name = bibleName,
            Language = "es"
        };

        var verses = new List<BibleVerse>();
        var command = connection.CreateCommand();
        command.CommandText = """
            SELECT book, chapter, verse, text
            FROM verses
            ORDER BY book, chapter, verse;
            """;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            verses.Add(new BibleVerse
            {
                Id = Guid.NewGuid(),
                BibleId = bible.Id,
                Book = reader.GetString(0),
                Chapter = reader.GetInt32(1),
                VerseNumber = reader.GetInt32(2),
                Text = reader.GetString(3)
            });
        }

        return (bible, verses);
    }

    public Task<(Bible Bible, IReadOnlyList<BibleVerse> Verses)> ImportFromHtmlAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var document = new HtmlDocument();
        document.Load(filePath);

        var bible = new Bible
        {
            Id = Guid.NewGuid(),
            Name = Path.GetFileNameWithoutExtension(filePath),
            Language = "es"
        };

        var verses = new List<BibleVerse>();
        var nodes = document.DocumentNode.SelectNodes("//div[@data-book and @data-chapter and @data-verse]");
        if (nodes is not null)
        {
            foreach (var node in nodes)
            {
                cancellationToken.ThrowIfCancellationRequested();
                verses.Add(new BibleVerse
                {
                    Id = Guid.NewGuid(),
                    BibleId = bible.Id,
                    Book = node.GetAttributeValue("data-book", string.Empty),
                    Chapter = node.GetAttributeValue("data-chapter", 1),
                    VerseNumber = node.GetAttributeValue("data-verse", 1),
                    Text = Regex.Replace(node.InnerText, "\\s+", " ").Trim()
                });
            }
        }

        return Task.FromResult<(Bible, IReadOnlyList<BibleVerse>)>((bible, verses));
    }

    public async Task<(Bible Bible, IReadOnlyList<BibleVerse> Verses)> ImportFromCsvAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var bible = new Bible
        {
            Id = Guid.NewGuid(),
            Name = Path.GetFileNameWithoutExtension(filePath),
            Language = "es"
        };

        var verses = new List<BibleVerse>();
        var lines = await File.ReadAllLinesAsync(filePath, cancellationToken);
        foreach (var line in lines.Skip(1))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var columns = ParseCsvLine(line);
            if (columns.Count < 4)
            {
                continue;
            }

            verses.Add(new BibleVerse
            {
                Id = Guid.NewGuid(),
                BibleId = bible.Id,
                Book = columns[0].Trim(),
                Chapter = int.Parse(columns[1], CultureInfo.InvariantCulture),
                VerseNumber = int.Parse(columns[2], CultureInfo.InvariantCulture),
                Text = columns[3].Trim()
            });
        }

        return (bible, verses);
    }

    private static List<string> ParseCsvLine(string line)
    {
        var result = new List<string>();
        var current = new System.Text.StringBuilder();
        var inQuotes = false;

        foreach (var character in line)
        {
            if (character == '"')
            {
                inQuotes = !inQuotes;
                continue;
            }

            if (character == ',' && !inQuotes)
            {
                result.Add(current.ToString());
                current.Clear();
                continue;
            }

            current.Append(character);
        }

        result.Add(current.ToString());
        return result;
    }
}
