using System.Collections.Generic;
using System.Threading.Tasks;
using TaskManagerDemo.Models;

namespace TaskManagerDemo.Data;

public interface IWorkItemRepository
{
    Task<IReadOnlyList<WorkItemDetails>> GetVisibleToAsync(long accountId);
    
    Task<bool> UpdateStatusAsync(long accountId, long workItemId, WorkStatus status);
}