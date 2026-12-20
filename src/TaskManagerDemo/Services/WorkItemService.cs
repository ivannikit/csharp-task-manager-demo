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

        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Введите название задачи.", nameof(title));

        return _workItemRepository.CreateAsync(account.Id, title.Trim(), description ?? string.Empty, assigneeId);
    }

    public async Task<IReadOnlyList<Account>> GetAssigneesAsync(Account account)
    {
        if (!account.Role.CanCreateWorkItem())
            throw new AccessDeniedException();

        var accounts = await _accountRepository.GetAllAsync();
        return accounts.Where(candidate => candidate.Role.CanBeWorkItemAssignee()).ToArray();
    }
    
    public Task<IReadOnlyList<WorkItemDetails>> GetVisibleToAsync(Account account) =>
        _workItemRepository.GetVisibleToAsync(account.Id);

    public Task<bool> UpdateStatusAsync(Account account, long workItemId, WorkStatus status) =>
        _workItemRepository.UpdateStatusAsync(account.Id, workItemId, status);
}