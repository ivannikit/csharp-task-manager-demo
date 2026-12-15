using System;
using System.IO;
using Microsoft.Data.Sqlite;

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

        return new SqliteConnection(connectionString);
    }
}