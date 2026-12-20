namespace TaskManagerDemo.Models;

public sealed record WorkItemDetails(
    WorkItem Item,
    string AuthorLogin,
    string AssigneeLogin);