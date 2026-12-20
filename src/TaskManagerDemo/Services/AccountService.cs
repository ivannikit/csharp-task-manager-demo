using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using TaskManagerDemo.Data;
using TaskManagerDemo.Models;
using TaskManagerDemo.Exceptions;

namespace TaskManagerDemo.Services;

public sealed class AccountService
{
    private readonly IAccountRepository _accountRepository;
    private readonly IPasswordHasher<Account> _passwordHasher;

    public AccountService(
        IAccountRepository accountRepository,
        IPasswordHasher<Account> passwordHasher)
    {
        _accountRepository = accountRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<IReadOnlyList<Account>> GetAllAsync(Account account)
    {
        if (!account.Role.CanManageAccounts())
            throw new AccessDeniedException();

        return await _accountRepository.GetAllAsync();
    }
    
    public async Task<Account> CreateAsync(
        Account currentAccount,
        string login,
        string password,
        AccountRole role)
    {
        if (!currentAccount.Role.CanManageAccounts())
            throw new AccessDeniedException();

        var loginError = AccountInputValidator.ValidateLogin(login);
        if (loginError is not null)
            throw new ArgumentException(loginError, nameof(login));

        var passwordError = AccountInputValidator.ValidatePassword(password);
        if (passwordError is not null)
            throw new ArgumentException(passwordError, nameof(password));

        if (!Enum.IsDefined(role))
            throw new ArgumentOutOfRangeException(nameof(role));

        login = login.Trim();
        var account = new Account(0, login, role);
        var passwordHash = await Task.Run(() =>
            _passwordHasher.HashPassword(account, password));

        return await _accountRepository.CreateAsync(login, passwordHash, role);
    }
    
    public async Task<Account?> UpdateAsync(
        Account currentAccount,
        long id,
        string login,
        string? newPassword,
        AccountRole role)
    {
        if (!currentAccount.Role.CanManageAccounts())
            throw new AccessDeniedException();

        var loginError = AccountInputValidator.ValidateLogin(login);
        if (loginError is not null)
            throw new ArgumentException(loginError, nameof(login));

        if (!Enum.IsDefined(role))
            throw new ArgumentOutOfRangeException(nameof(role));

        login = login.Trim();
        string? passwordHash = null;
        if (!string.IsNullOrEmpty(newPassword))
        {
            var passwordError = AccountInputValidator.ValidatePassword(newPassword);
            if (passwordError is not null)
                throw new ArgumentException(passwordError, nameof(newPassword));

            var account = new Account(id, login, role);
            passwordHash = await Task.Run(() =>
                _passwordHasher.HashPassword(account, newPassword));
        }

        return await _accountRepository.UpdateAsync(id, login, role, passwordHash);
    }
    
    public async Task<bool> DeleteAsync(Account currentAccount, long id)
    {
        if (!currentAccount.Role.CanManageAccounts())
            throw new AccessDeniedException();

        return await _accountRepository.DeleteAsync(id);
    }
}