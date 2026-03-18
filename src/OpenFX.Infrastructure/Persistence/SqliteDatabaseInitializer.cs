using Dapper;

namespace OpenFX.Infrastructure.Persistence;

public sealed class SqliteDatabaseInitializer(SqliteConnectionFactory connectionFactory)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        const string createTablesSql = """
            CREATE TABLE IF NOT EXISTS Songs (
                Id TEXT PRIMARY KEY,
                Title TEXT NOT NULL,
                Author TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS SongSections (
                Id TEXT PRIMARY KEY,
                SongId TEXT NOT NULL,
                Label TEXT NOT NULL,
                SortOrder INTEGER NOT NULL,
                Content TEXT NOT NULL,
                FOREIGN KEY (SongId) REFERENCES Songs(Id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS Bibles (
                Id TEXT PRIMARY KEY,
                Name TEXT NOT NULL,
                Language TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS BibleVerses (
                Id TEXT PRIMARY KEY,
                BibleId TEXT NOT NULL,
                Book TEXT NOT NULL,
                Chapter INTEGER NOT NULL,
                VerseNumber INTEGER NOT NULL,
                Text TEXT NOT NULL,
                FOREIGN KEY (BibleId) REFERENCES Bibles(Id) ON DELETE CASCADE
            );

            CREATE INDEX IF NOT EXISTS IX_BibleVerses_Search
                ON BibleVerses(BibleId, Book, Chapter, VerseNumber);

            CREATE TABLE IF NOT EXISTS Services (
                Id TEXT PRIMARY KEY,
                Name TEXT NOT NULL,
                CreatedAt TEXT NOT NULL,
                ThemePresetName TEXT NULL
            );

            CREATE TABLE IF NOT EXISTS ServiceItems (
                Id TEXT PRIMARY KEY,
                ServiceId TEXT NOT NULL,
                SortOrder INTEGER NOT NULL,
                ItemType INTEGER NOT NULL,
                Title TEXT NOT NULL,
                Content TEXT NOT NULL,
                Notes TEXT NOT NULL DEFAULT '',
                ThemePresetName TEXT NULL,
                FilePath TEXT NULL,
                ReferenceId TEXT NULL,
                FOREIGN KEY (ServiceId) REFERENCES Services(Id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS MediaAssets (
                Id TEXT PRIMARY KEY,
                Name TEXT NOT NULL,
                FilePath TEXT NOT NULL,
                AssetType INTEGER NOT NULL,
                CreatedAt TEXT NOT NULL
            );
            """;

        var migrationStatements = new[]
        {
            "ALTER TABLE Services ADD COLUMN ThemePresetName TEXT NULL;",
            "ALTER TABLE ServiceItems ADD COLUMN Notes TEXT NOT NULL DEFAULT '';",
            "ALTER TABLE ServiceItems ADD COLUMN ThemePresetName TEXT NULL;"
        };

        await using var connection = connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(createTablesSql, cancellationToken: cancellationToken));

        foreach (var statement in migrationStatements)
        {
            try
            {
                await connection.ExecuteAsync(new CommandDefinition(statement, cancellationToken: cancellationToken));
            }
            catch (Exception exception) when (
                exception.Message.Contains("duplicate column name", StringComparison.OrdinalIgnoreCase))
            {
                // Existing databases may already contain this column.
            }
        }
    }
}
