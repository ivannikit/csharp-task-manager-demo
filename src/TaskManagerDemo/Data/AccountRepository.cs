using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using TaskManagerDemo.Exceptions;
using TaskManagerDemo.Models;

namespace TaskManagerDemo.Data;

public sealed class AccountRepository : IAccountRepository
{
    private const int SqliteConstraintUnique = 2067;
    
    private readonly DatabaseConnectionFactory _connectionFactory;

    public AccountRepository(DatabaseConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }
    
    public Task<Account> CreateAsync(string login, string passwordHash, AccountRole role)
    {
        return Task.Run(async () =>
        {
            await using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = """
                                  INSERT INTO Accounts (Login, PasswordHash, Role)
                                  VALUES ($login, $passwordHash, $role)
                                  RETURNING Id;
                                  """;

            command.Parameters.AddWithValue("$login", login);
            command.Parameters.AddWithValue("$passwordHash", passwordHash);
            command.Parameters.AddWithValue("$role", (int)role);

            try
            {
                var id = Convert.ToInt64(await command.ExecuteScalarAsync());
                return new Account(id, login, role);
            }
            catch (SqliteException exception) 
                when (exception.SqliteExtendedErrorCode == SqliteConstraintUnique)
            {
                throw new LoginAlreadyExistsException(exception);
            }
        });
    }

    public Task<Account?> UpdateAsync(long id, string login, AccountRole role, string? passwordHash)
    {
        return Task.Run<Account?>(async () =>
        {
            await using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync();

            await using var transaction = connection.BeginTransaction(deferred: false);

            var currentRole = await FindRoleAsync(connection, transaction, id);
            if (currentRole is null)
                return null;

            if (currentRole == AccountRole.Admin && role != AccountRole.Admin)
                await EnsureAnotherAdminExistsAsync(connection, transaction, id);

            await using var updateCommand = connection.CreateCommand();
            updateCommand.Transaction = transaction;
            updateCommand.CommandText = """
                                        UPDATE Accounts
                                        SET Login = $login, Role = $role
                                        WHERE Id = $id;
                                        """;
            updateCommand.Parameters.AddWithValue("$login", login);
            updateCommand.Parameters.AddWithValue("$role", (int)role);
            updateCommand.Parameters.AddWithValue("$id", id);

            try
            {
                await updateCommand.ExecuteNonQueryAsync();
            }
            catch (SqliteException exception)
                when (exception.SqliteExtendedErrorCode == SqliteConstraintUnique)
            {
                throw new LoginAlreadyExistsException(exception);
            }

            if (passwordHash is not null)
            {
                await using var passwordCommand = connection.CreateCommand();
                passwordCommand.Transaction = transaction;
                passwordCommand.CommandText = """
                                              UPDATE Accounts
                                              SET PasswordHash = $passwordHash
                                              WHERE Id = $id;
                                              """;
                passwordCommand.Parameters.AddWithValue("$passwordHash", passwordHash);
                passwordCommand.Parameters.AddWithValue("$id", id);

                await passwordCommand.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
            return new Account(id, login, role);
        });
    }
    
    public Task<bool> DeleteAsync(long id)
    {
        return Task.Run(async () =>
        {
            await using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync();

            await using var transaction = connection.BeginTransaction(deferred: false);

            var currentRole = await FindRoleAsync(connection, transaction, id);
            if (currentRole is null)
                return false;

            if (currentRole == AccountRole.Admin)
                await EnsureAnotherAdminExistsAsync(connection, transaction, id);

            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "DELETE FROM Accounts WHERE Id = $id;";
            command.Parameters.AddWithValue("$id", id);
            var deletedRows = await command.ExecuteNonQueryAsync();

            await transaction.CommitAsync();
            return deletedRows == 1;
        });
    }

    public Task<AccountCredentials?> FindByLoginAsync(string login)
    {
        return Task.Run(async () =>
        {
            await using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = """
                                  SELECT Id, Login, Role, PasswordHash
                                  FROM Accounts
                                  WHERE Login = $login;
                                  """;

            command.Parameters.AddWithValue("$login", login);

            await using var reader = await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
                return null;

            long id = reader.GetInt64(0);
            string storedLogin = reader.GetString(1);
            AccountRole role = (AccountRole)reader.GetInt32(2);
            var account = new Account(id, storedLogin, role);

            string passwordHash = reader.GetString(3);
            return new AccountCredentials(account, passwordHash);
        });
    }
    
    public Task<IReadOnlyList<Account>> GetAllAsync()
    {
        return Task.Run(async () =>
        {
            await using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = """
                                  SELECT Id, Login, Role
                                  FROM Accounts
                                  ORDER BY Login COLLATE NOCASE, Id;
                                  """;

            await using var reader = await command.ExecuteReaderAsync();
            var accounts = new List<Account>();

            while (await reader.ReadAsync())
            {
                var account = new Account(
                    reader.GetInt64(0),
                    reader.GetString(1),
                    (AccountRole)reader.GetInt32(2));

                accounts.Add(account);
            }

            return (IReadOnlyList<Account>)accounts;
        });
    }
    
    private static async Task<AccountRole?> FindRoleAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        long id)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
                              SELECT Role
                              FROM Accounts
                              WHERE Id = $id;
                              """;
        command.Parameters.AddWithValue("$id", id);

        var storedRole = await command.ExecuteScalarAsync();
        return storedRole is null ? null : (AccountRole)Convert.ToInt32(storedRole);
    }

    private static async Task EnsureAnotherAdminExistsAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        long id)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
                              SELECT 1
                              FROM Accounts
                              WHERE Role = $adminRole AND Id <> $id
                              LIMIT 1;
                              """;
        command.Parameters.AddWithValue("$adminRole", (int)AccountRole.Admin);
        command.Parameters.AddWithValue("$id", id);

        if (await command.ExecuteScalarAsync() is null)
            throw new LastAdminException();
    }
}