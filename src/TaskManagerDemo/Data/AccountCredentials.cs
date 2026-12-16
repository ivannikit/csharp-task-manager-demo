using TaskManagerDemo.Models;

namespace TaskManagerDemo.Data;

public sealed record AccountCredentials(
    Account Account,
    string PasswordHash);