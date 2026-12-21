using System.Collections.Generic;
using System.Threading.Tasks;
using TaskManagerDemo.Models;

namespace TaskManagerDemo.Data;

public interface IWorkItemRepository
{
    Task<IReadOnlyList<WorkItemDetails>> GetVisibleToAsync(long accountId);
    
    Task<long?> CreateAsync(long accountId, string title, string description, long assigneeId);
    
    Task<bool> UpdateStatusAsync(long accountId, long workItemId, WorkStatus status);
    
    Task<bool> UpdateAsync(
        long accountId,
        long workItemId,
        string title,
        string description,
        WorkStatus status,
        long? newAssigneeId);

    Task<bool> DeleteAsync(long accountId, long workItemId);
}