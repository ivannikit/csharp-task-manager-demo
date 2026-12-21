namespace TaskManagerDemo.Models;

public static class AccountRolePolicy
{
    public const AccountRole DefaultRole = AccountRole.User;
    public const AccountRole AdministratorRole = AccountRole.Admin;

    public static bool IsAdmin(this AccountRole role) => role == AdministratorRole;

    public static bool CanManageAccounts(this AccountRole role) => role.IsAdmin();

    public static bool CanCreateWorkItem(this AccountRole role) =>
        role is AccountRole.Manager or AccountRole.Admin;

    public static bool CanBeWorkItemAssignee(this AccountRole role) => role == AccountRole.User;

    public static bool IsWorkItemAssigneeVisibleInList(this AccountRole role) =>
        role is AccountRole.Manager or AccountRole.Admin;

    public static bool CanManageWorkItem(this AccountRole role, bool isAuthor) =>
        role.IsAdmin() || (role == AccountRole.Manager && isAuthor);
    
    public static bool CanAccessWorkItem(this AccountRole role, bool isAuthor, bool isAssignee) =>
        role switch
        {
            AccountRole.User => isAssignee,
            AccountRole.Manager => isAuthor || isAssignee,
            AccountRole.Admin => true,
            _ => false
        };
    
    public static bool CanSearchWorkItems(this AccountRole role) => role.IsAdmin();

    public static bool RequiresAnotherAdmin(
        this AccountRole currentRole,
        AccountRole? replacementRole = null) =>
        currentRole.IsAdmin() && replacementRole != AdministratorRole;

    public static bool RequiresNewSession(this AccountRole currentRole, AccountRole newRole) =>
        currentRole != newRole;
}
