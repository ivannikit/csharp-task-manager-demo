using System;
using System.Threading.Tasks;

namespace TaskManagerDemo.Data;

public sealed class DatabaseInitializer
{
    private readonly DatabaseConnectionFactory _connectionFactory;

    public DatabaseInitializer(DatabaseConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public Task InitializeAsync()
    {
        return Task.Run(async () =>
        {
            await using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync();

            await using var transaction = await connection.BeginTransactionAsync();

            await using var versionCommand = connection.CreateCommand();
            versionCommand.Transaction = (Microsoft.Data.Sqlite.SqliteTransaction)transaction;
            versionCommand.CommandText = "PRAGMA user_version;";

            var version = Convert.ToInt32(await versionCommand.ExecuteScalarAsync());

            if (version > 1)
                throw new InvalidOperationException("Unsupported database version.");

            if (version == 0)
            {
                await using var createCommand = connection.CreateCommand();
                createCommand.Transaction = (Microsoft.Data.Sqlite.SqliteTransaction)transaction;
                createCommand.CommandText = """
                                            CREATE TABLE Accounts (
                                                Id INTEGER PRIMARY KEY,
                                                Login TEXT NOT NULL COLLATE NOCASE UNIQUE,
                                                PasswordHash TEXT NOT NULL,
                                                Role INTEGER NOT NULL CHECK (Role IN (0, 1, 2))
                                            );

                                            PRAGMA user_version = 1;
                                            """;

                await createCommand.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
        });
    }
}