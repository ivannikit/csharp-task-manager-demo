using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using NUnit.Framework;
using TaskManagerDemo.Data;
using TaskManagerDemo.Exceptions;
using TaskManagerDemo.Models;
using TaskManagerDemo.Services;

namespace TaskManagerDemo.Tests.Services;

public sealed class CreateAccountTest
{
    private static readonly Account Admin =
        new(1, "admin", AccountRole.Admin);

    [Test]
    public async Task CreateAsync_WithValidData_SavesTrimmedLoginAndPasswordHash()
    {
        var repository = new TestAccountRepository();
        var hasher = new PasswordHasher<Account>();
        var service = new AccountService(repository, hasher);

        var account = await service.CreateAsync(
            Admin,
            " User_1 ",
            " pass ",
            AccountRole.User);

        Assert.That(account.Login, Is.EqualTo("User_1"));
        Assert.That(account.Role, Is.EqualTo(AccountRole.User));
        Assert.That(repository.CallCount, Is.EqualTo(1));
        Assert.That(repository.PasswordHash, Is.Not.Null);
        Assert.That(repository.PasswordHash, Is.Not.EqualTo(" pass "));

        var verification = hasher.VerifyHashedPassword(
            account,
            repository.PasswordHash!,
            " pass ");

        Assert.That(verification, Is.Not.EqualTo(PasswordVerificationResult.Failed));
    }

    [TestCase(AccountRole.User)]
    [TestCase(AccountRole.Manager)]
    public void CreateAsync_WithoutAdminRole_RejectsAccess(AccountRole role)
    {
        var repository = new TestAccountRepository();
        var service = new AccountService(repository, new PasswordHasher<Account>());
        var currentAccount = new Account(2, "account", role);

        Assert.ThrowsAsync<AccessDeniedException>(() =>
            service.CreateAsync(currentAccount, "user", "123456", AccountRole.User));

        Assert.That(repository.CallCount, Is.Zero);
    }

    [Test]
    public void CreateAsync_WithInvalidLogin_DoesNotSave()
    {
        var repository = new TestAccountRepository();
        var service = new AccountService(repository, new PasswordHasher<Account>());

        Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateAsync(Admin, "invalid login", "123456", AccountRole.User));

        Assert.That(repository.CallCount, Is.Zero);
    }

    private sealed class TestAccountRepository : IAccountRepository
    {
        public int CallCount { get; private set; }

        public string? PasswordHash { get; private set; }

        public Task<Account> CreateAsync(
            string login,
            string passwordHash,
            AccountRole role)
        {
            CallCount++;
            PasswordHash = passwordHash;

            return Task.FromResult(new Account(2, login, role));
        }
        
        public Task<Account?> UpdateAsync(long id, string login, AccountRole role, string? passwordHash)
        {
            throw new NotSupportedException();
        }
        
        public Task<bool> DeleteAsync(long id) => throw new NotSupportedException();

        public Task<AccountCredentials?> FindByLoginAsync(string login)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<Account>> GetAllAsync()
        {
            throw new NotSupportedException();
        }
    }
}