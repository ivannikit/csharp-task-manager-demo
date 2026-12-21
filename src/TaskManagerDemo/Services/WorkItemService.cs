using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TaskManagerDemo.Data;
using TaskManagerDemo.Exceptions;
using TaskManagerDemo.Models;

namespace TaskManagerDemo.Services;

public sealed class WorkItemService
{
    private readonly IWorkItemRepository _workItemRepository;
    private readonly IAccountRepository _accountRepository;

    public WorkItemService(
        IWorkItemRepository workItemRepository, 
        IAccountRepository accountRepository)
    {
        _workItemRepository = workItemRepository;
        _accountRepository = accountRepository;
    }

    public Task<long?> CreateAsync(Account account, string title, string? description, long assigneeId)
    {
        if (!account.Role.CanCreateWorkItem())
            throw new AccessDeniedException();

        title = TrimTitle(title);
        return _workItemRepository.CreateAsync(
            account.Id, title, description ?? string.Empty, assigneeId);
    }

    public Task<bool> UpdateAsync(
        Account account,
        WorkItem originalItem,
        string title,
        string? description,
        WorkStatus status,
        long assigneeId)
    {
        if (!account.Role.CanManageWorkItem(originalItem.AuthorId == account.Id))
            throw new AccessDeniedException();

        if (!Enum.IsDefined(status))
            throw new ArgumentOutOfRangeException(nameof(status));

        long? newAssigneeId = assigneeId == originalItem.AssigneeId ? null : assigneeId;
        title = TrimTitle(title);
        return _workItemRepository.UpdateAsync(
            account.Id,
            originalItem.Id,
            title,
            description ?? string.Empty,
            status,
            newAssigneeId);
    }

    public Task<bool> DeleteAsync(Account account, WorkItem item)
    {
        if (!account.Role.CanManageWorkItem(item.AuthorId == account.Id))
            throw new AccessDeniedException();

        return _workItemRepository.DeleteAsync(account.Id, item.Id);
    }

    public async Task<IReadOnlyList<Account>> GetAssigneesAsync(
        Account account,
        WorkItem? itemToEdit = null)
    {
        var canOpenEditor = itemToEdit is null
            ? account.Role.CanCreateWorkItem()
            : account.Role.CanManageWorkItem(itemToEdit.AuthorId == account.Id);

        if (!canOpenEditor)
            throw new AccessDeniedException();

        IReadOnlyList<Account> accounts = await _accountRepository.GetAllAsync();

        long? currentAssigneeId = itemToEdit?.AssigneeId;
        return accounts
            .Where(candidate =>
            {
                if(candidate.Id == currentAssigneeId)
                    return true;
                
                return candidate.Role.CanBeWorkItemAssignee();
            })
            .ToArray();
    }

    private static string TrimTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Введите название задачи.", nameof(title));

        return title.Trim();
    }
    
    public Task<IReadOnlyList<WorkItemDetails>> GetVisibleToAsync(Account account) =>
        _workItemRepository.GetVisibleToAsync(account.Id);

    public Task<bool> UpdateStatusAsync(Account account, long workItemId, WorkStatus status) =>
        _workItemRepository.UpdateStatusAsync(account.Id, workItemId, status);
}