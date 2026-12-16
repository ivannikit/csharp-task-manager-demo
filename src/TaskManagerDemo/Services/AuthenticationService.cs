using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using TaskManagerDemo.Data;
using TaskManagerDemo.Models;

namespace TaskManagerDemo.Services;

public sealed class AuthenticationService
{
    private readonly IAccountRepository _accountRepository;
    private readonly IPasswordHasher<Account> _passwordHasher;

    public AuthenticationService(
        IAccountRepository accountRepository,
        IPasswordHasher<Account> passwordHasher)
    {
        _accountRepository = accountRepository;
        _passwordHasher = passwordHasher;
    }
    
    public async Task<Account?> AuthenticateAsync(string login, string password)
    {
        login = login.Trim();
        var credentials = await _accountRepository.FindByLoginAsync(login);

        if (credentials is null)
            return null;

        var result = await Task.Run(() =>
            _passwordHasher.VerifyHashedPassword(
                credentials.Account,
                credentials.PasswordHash,
                password));

        return result == PasswordVerificationResult.Failed
            ? null
            : credentials.Account;
    }
}