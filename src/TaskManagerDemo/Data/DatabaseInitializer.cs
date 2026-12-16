using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using TaskManagerDemo.Models;

namespace TaskManagerDemo.Data;

public sealed class DatabaseInitializer
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly IPasswordHasher<Account> _passwordHasher;

    public DatabaseInitializer(
        DatabaseConnectionFactory connectionFactory,
        IPasswordHasher<Account> passwordHasher)
    {
        _connectionFactory = connectionFactory;
        _passwordHasher = passwordHasher;
    }

    public Task InitializeAsync()
    {
        return Task.Run(InitializeDatabaseAsync);
    }

    private async Task InitializeDatabaseAsync()
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync();

        var version = await GetVersionAsync(connection, transaction);
        
        if (version > 1)
            throw new InvalidOperationException("Unsupported database version.");

        if (version == 0)
        {
            await CreateAccountsTableAsync(connection, transaction);
            await CreateInitialAdminAsync(connection, transaction);
            await SetVersionAsync(connection, transaction, 1);
        }

        await transaction.CommitAsync();
    }

    private static async Task<int> GetVersionAsync(
        SqliteConnection connection,
        SqliteTransaction transaction)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "PRAGMA user_version;";

        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    private static async Task CreateAccountsTableAsync(
        SqliteConnection connection,
        SqliteTransaction transaction)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            CREATE TABLE Accounts (
                Id INTEGER PRIMARY KEY,
                Login TEXT NOT NULL COLLATE NOCASE UNIQUE,
                PasswordHash TEXT NOT NULL,
                Role INTEGER NOT NULL CHECK (Role IN (0, 1, 2))
            );
            """;

        await command.ExecuteNonQueryAsync();
    }

    private async Task CreateInitialAdminAsync(
        SqliteConnection connection,
        SqliteTransaction transaction)
    {
        var admin = new Account(1, "admin", AccountRole.Admin);
        var passwordHash = _passwordHasher.HashPassword(admin, "123456");

        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO Accounts (Id, Login, PasswordHash, Role)
            VALUES ($id, $login, $passwordHash, $role);
            """;

        command.Parameters.AddWithValue("$id", admin.Id);
        command.Parameters.AddWithValue("$login", admin.Login);
        command.Parameters.AddWithValue("$passwordHash", passwordHash);
        command.Parameters.AddWithValue("$role", (int)admin.Role);

        await command.ExecuteNonQueryAsync();
    }

    private static async Task SetVersionAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        int version)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"PRAGMA user_version = {version};";

        await command.ExecuteNonQueryAsync();
    }
}