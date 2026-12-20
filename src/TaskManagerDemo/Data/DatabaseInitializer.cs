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
        
        if (version is < 0 or > 2)
            throw new InvalidOperationException("Unsupported database version.");

        if (version == 0)
        {
            await CreateAccountsTableAsync(connection, transaction);
            await CreateInitialAdminAsync(connection, transaction);
            await SetVersionAsync(connection, transaction, 1);
            version = 1;
        }
        
        if (version == 1)
        {
            await CreateWorkItemsTableAsync(connection, transaction);
            await SetVersionAsync(connection, transaction, 2);
            version = 2;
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
        var admin = new Account(1, "admin", AccountRolePolicy.AdministratorRole);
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
    
    private static async Task CreateWorkItemsTableAsync(
        SqliteConnection connection,
        SqliteTransaction transaction)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            CREATE TABLE WorkItems (
                Id INTEGER PRIMARY KEY,
                Title TEXT NOT NULL,
                Description TEXT NOT NULL DEFAULT '',
                CreatedTime INTEGER NOT NULL,
                Status INTEGER NOT NULL DEFAULT 0 CHECK (Status IN (0, 1, 2)),
                AuthorId INTEGER NOT NULL REFERENCES Accounts (Id) ON DELETE RESTRICT,
                AssigneeId INTEGER NOT NULL REFERENCES Accounts (Id) ON DELETE RESTRICT
            );
            """;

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