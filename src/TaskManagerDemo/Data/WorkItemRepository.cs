using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TaskManagerDemo.Models;

namespace TaskManagerDemo.Data;

public sealed class WorkItemRepository : IWorkItemRepository
{
    private readonly DatabaseConnectionFactory _connectionFactory;

    public WorkItemRepository(DatabaseConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public Task<IReadOnlyList<WorkItemDetails>> GetVisibleToAsync(long accountId)
    {
        return Task.Run<IReadOnlyList<WorkItemDetails>>(async () =>
        {
            await using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT item.Id, item.Title, item.Description, item.CreatedTime,
                       item.Status, item.AuthorId, item.AssigneeId,
                       author.Login, assignee.Login
                FROM WorkItems AS item
                JOIN Accounts AS viewer ON viewer.Id = $accountId
                JOIN Accounts AS author ON author.Id = item.AuthorId
                JOIN Accounts AS assignee ON assignee.Id = item.AssigneeId
                WHERE CASE viewer.Role
                    WHEN $userRole THEN item.AssigneeId = viewer.Id
                    WHEN $managerRole THEN (item.AuthorId = viewer.Id OR item.AssigneeId = viewer.Id)
                    WHEN $adminRole THEN 1
                    ELSE 0
                END
                ORDER BY item.CreatedTime DESC, item.Id DESC;
                """;

            command.Parameters.AddWithValue("$accountId", accountId);
            command.Parameters.AddWithValue("$userRole", (int)AccountRole.User);
            command.Parameters.AddWithValue("$managerRole", (int)AccountRole.Manager);
            command.Parameters.AddWithValue("$adminRole", (int)AccountRole.Admin);

            var items = new List<WorkItemDetails>();
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                long id = reader.GetInt64(0);
                string title = reader.GetString(1);
                string description = reader.GetString(2);
                
                long unixCteatedTime = reader.GetInt64(3);
                var createdTime = DateTimeOffset.FromUnixTimeMilliseconds(unixCteatedTime).UtcDateTime;

                var status = (WorkStatus)reader.GetInt32(4);
                long authorId = reader.GetInt64(5);
                long assigneeId = reader.GetInt64(6);
                
                var item = new WorkItem(id, title, description, createdTime, status, authorId, assigneeId);
                string authorLogin = reader.GetString(7);
                string assigneeLogin = reader.GetString(8);
                
                var itemDetails = new WorkItemDetails(item, authorLogin, assigneeLogin);
                items.Add(itemDetails);
            }

            return items;
        });
    }
    
    public Task<long?> CreateAsync(long accountId, string title, string description, long assigneeId)
    {
        return Task.Run<long?>(async () =>
        {
            await using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = """
                  INSERT INTO WorkItems (Title, Description, CreatedTime, Status, AuthorId, AssigneeId)
                  SELECT $title, $description, $createdTime, $status, actor.Id, assignee.Id
                  FROM Accounts AS actor
                  JOIN Accounts AS assignee
                      ON assignee.Id = $assigneeId AND assignee.Role = $userRole
                  WHERE actor.Id = $accountId
                    AND actor.Role IN ($managerRole, $adminRole)
                  RETURNING Id;
                  """;

            command.Parameters.AddWithValue("$title", title);
            command.Parameters.AddWithValue("$description", description);
            command.Parameters.AddWithValue("$createdTime", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            command.Parameters.AddWithValue("$status", (int)WorkStatus.New);
            command.Parameters.AddWithValue("$accountId", accountId);
            command.Parameters.AddWithValue("$assigneeId", assigneeId);
            command.Parameters.AddWithValue("$userRole", (int)AccountRole.User);
            command.Parameters.AddWithValue("$managerRole", (int)AccountRole.Manager);
            command.Parameters.AddWithValue("$adminRole", (int)AccountRole.Admin);

            var result = await command.ExecuteScalarAsync();
            
            if(result is null)
                return null;
            
            return Convert.ToInt64(result);
        });
    }
    
    public Task<bool> UpdateStatusAsync(long accountId, long workItemId, WorkStatus status)
    {
        if (!Enum.IsDefined(status))
            throw new ArgumentOutOfRangeException(nameof(status));

        return Task.Run(async () =>
        {
            await using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = """
                UPDATE WorkItems
                SET Status = $status
                WHERE Id = $workItemId
                  AND EXISTS (
                      SELECT 1
                      FROM Accounts AS actor
                      WHERE actor.Id = $accountId
                        AND (
                            actor.Role = $adminRole
                            OR (
                                actor.Role = $managerRole
                                AND WorkItems.AuthorId = actor.Id
                            )
                            OR (
                                actor.Role IN ($userRole, $managerRole)
                                AND WorkItems.AssigneeId = actor.Id
                            )
                        )
                  );
                """;

            command.Parameters.AddWithValue("$status", (int)status);
            command.Parameters.AddWithValue("$workItemId", workItemId);
            command.Parameters.AddWithValue("$accountId", accountId);
            command.Parameters.AddWithValue("$userRole", (int)AccountRole.User);
            command.Parameters.AddWithValue("$managerRole", (int)AccountRole.Manager);
            command.Parameters.AddWithValue("$adminRole", (int)AccountRole.Admin);

            var updatedRows = await command.ExecuteNonQueryAsync();
            return updatedRows == 1;
        });
    }
}