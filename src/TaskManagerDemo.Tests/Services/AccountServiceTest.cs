using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using TaskManagerDemo.Data;
using TaskManagerDemo.Models;
using TaskManagerDemo.Services;

namespace TaskManagerDemo.Tests.Services;

public sealed class AccountServiceTest
{
    [Test]
    public async Task GetAllAsync_WithAdmin_ReturnsAccounts()
    {
        var accounts = new[]
        {
            new Account(1, "admin", AccountRole.Admin),
            new Account(2, "user", AccountRole.User)
        };

        var repository = new TestAccountRepository(accounts);
        var service = new AccountService(repository);
        var admin = accounts[0];

        var result = await service.GetAllAsync(admin);

        Assert.That(result, Is.EqualTo(accounts));
        Assert.That(repository.CallCount, Is.EqualTo(1));
    }

    [TestCase(AccountRole.User)]
    [TestCase(AccountRole.Manager)]
    public void GetAllAsync_WithoutAdminRole_RejectsAccess(AccountRole role)
    {
        var repository = new TestAccountRepository(Array.Empty<Account>());
        var service = new AccountService(repository);
        var account = new Account(1, "account", role);

        Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
        {
            await service.GetAllAsync(account);
        });

        Assert.That(repository.CallCount, Is.Zero);
    }

    private sealed class TestAccountRepository : IAccountRepository
    {
        private readonly IReadOnlyList<Account> _accounts;

        public TestAccountRepository(IReadOnlyList<Account> accounts)
        {
            _accounts = accounts;
        }

        public int CallCount { get; private set; }

        public Task<IReadOnlyList<Account>> GetAllAsync()
        {
            CallCount++;
            return Task.FromResult(_accounts);
        }

        public Task<AccountCredentials?> FindByLoginAsync(string login)
        {
            throw new NotSupportedException();
        }
    }
}