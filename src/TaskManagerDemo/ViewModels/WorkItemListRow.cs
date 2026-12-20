using System;
using TaskManagerDemo.Models;

namespace TaskManagerDemo.ViewModels;

public sealed record WorkItemListRow
{
    public WorkItem Item { get; }
    public string AuthorLogin { get; }
    public string AssigneeLogin { get; }
    public bool ShowAssigneeInList { get; }

    public static WorkItemListRow FromDetails(WorkItemDetails details, bool showAssigneeInList) =>
        new(details.Item, details.AuthorLogin, details.AssigneeLogin, showAssigneeInList);

    public WorkItemListRow(
        WorkItem item,
        string authorLogin,
        string assigneeLogin,
        bool showAssigneeInList)
    {
        Item = item;
        AuthorLogin = authorLogin;
        AssigneeLogin = assigneeLogin;
        ShowAssigneeInList = showAssigneeInList;
    }

    public DateTime LocalCreatedTime => Item.CreatedTime.ToLocalTime();
    public string StatusText => WorkStatusOption.GetText(Item.Status);
}