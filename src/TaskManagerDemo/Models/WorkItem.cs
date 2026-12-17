using System;

namespace TaskManagerDemo.Models;

public sealed record WorkItem(
    long Id,
    string Title,
    string Description,
    DateTime CreatedTime,
    WorkStatus Status,
    long AuthorId,
    long AssigneeId);