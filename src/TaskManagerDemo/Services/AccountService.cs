using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TaskManagerDemo.Data;
using TaskManagerDemo.Models;

namespace TaskManagerDemo.Services;

public sealed class AccountService
{
    private readonly IAccountRepository _accountRepository;

    public AccountService(IAccountRepository accountRepository)
    {
        _accountRepository = accountRepository;
    }

    public async Task<IReadOnlyList<Account>> GetAllAsync(Account account)
    {
        if (account.Role != AccountRole.Admin)
            throw new UnauthorizedAccessException();

        return await _accountRepository.GetAllAsync();
    }
}