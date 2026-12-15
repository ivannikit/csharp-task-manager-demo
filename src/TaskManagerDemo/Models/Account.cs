namespace TaskManagerDemo.Models;

public sealed record Account(
    long Id,
    string Login,
    AccountRole Role);