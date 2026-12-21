using System;
using System.IO;
using Microsoft.Data.Sqlite;
using TaskManagerDemo.Models;

namespace TaskManagerDemo.Data;

public sealed class DatabaseConnectionFactory
{
    public SqliteConnection CreateConnection()
    {
        var dataDirectory = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        dataDirectory = Path.Combine(dataDirectory, "TaskManagerDemo");
        Directory.CreateDirectory(dataDirectory);

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(dataDirectory, "taskmanager.db"),
            ForeignKeys = true
        }.ToString();

        var connection = new SqliteConnection(connectionString);

        connection.CreateFunction<int, bool>(
            "can_create_work_item",
            static role => ((AccountRole)role).CanCreateWorkItem(),
            isDeterministic: true);

        connection.CreateFunction<int, bool>(
            "can_be_work_item_assignee",
            static role => ((AccountRole)role).CanBeWorkItemAssignee(),
            isDeterministic: true);

        connection.CreateFunction<int, bool, bool, bool>(
            "can_access_work_item",
            static (role, isAuthor, isAssignee) =>
                ((AccountRole)role).CanAccessWorkItem(isAuthor, isAssignee),
            isDeterministic: true);
        
        connection.CreateFunction<int, bool, bool>(
            "can_manage_work_item",
            static (role, isAuthor) => ((AccountRole)role).CanManageWorkItem(isAuthor),
            isDeterministic: true);

        return connection;
    }
}