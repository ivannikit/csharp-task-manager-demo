using System.Threading.Tasks;

namespace TaskManagerDemo.Data;

public interface IAccountRepository
{
    Task<AccountCredentials?> FindByLoginAsync(string login);
}