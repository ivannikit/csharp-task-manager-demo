using System.Collections.Generic;
using System.Threading.Tasks;
using TaskManagerDemo.Models;

namespace TaskManagerDemo.Data;

public sealed class AccountRepository : IAccountRepository
{
    private readonly DatabaseConnectionFactory _connectionFactory;

    public AccountRepository(DatabaseConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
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
}