using Microsoft.Data.Sqlite;

namespace OpenFX.Infrastructure.Persistence;

public sealed class SqliteConnectionFactory
{
    public SqliteConnectionFactory(string connectionString)
    {
        ConnectionString = connectionString;
    }

    public string ConnectionString { get; }

    public SqliteConnection Create() => new(ConnectionString);
}
