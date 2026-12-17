using System.Collections.Generic;
using System.Threading.Tasks;
using TaskManagerDemo.Models;

namespace TaskManagerDemo.Data;

public interface IAccountRepository
{
    Task<Account> CreateAsync(string login, string passwordHash, AccountRole role);
    
    Task<Account?> UpdateAsync(long id, string login, AccountRole role, string? passwordHash);
    
    Task<bool> DeleteAsync(long id);
    
    Task<AccountCredentials?> FindByLoginAsync(string login);
    
    Task<IReadOnlyList<Account>> GetAllAsync();
}