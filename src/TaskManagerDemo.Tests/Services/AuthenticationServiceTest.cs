using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using NUnit.Framework;
using TaskManagerDemo.Data;
using TaskManagerDemo.Models;
using TaskManagerDemo.Services;

namespace TaskManagerDemo.Tests.Services;

public sealed class AuthenticationServiceTest
{
    private static readonly Account TestAccount =
        new(1, "admin", AccountRole.Admin);

    [Test]
    public async Task AuthenticateAsync_WithCorrectCredentials_ReturnsAccount()
    {
        var service = CreateService();
        var account = await service.AuthenticateAsync("admin", "123456");

        Assert.That(account, Is.EqualTo(TestAccount));
    }

    [Test]
    public async Task AuthenticateAsync_WithIncorrectPassword_ReturnsNull()
    {
        var service = CreateService();
        var account = await service.AuthenticateAsync("admin", "wrong");

        Assert.That(account, Is.Null);
    }

    [Test]
    public async Task AuthenticateAsync_WithUnknownLogin_ReturnsNull()
    {
        var service = CreateService();
        var account = await service.AuthenticateAsync("unknown", "123456");

        Assert.That(account, Is.Null);
    }

    [Test]
    public async Task AuthenticateAsync_WithSpacesAroundLogin_TrimsLogin()
    {
        var service = CreateService();
        var account = await service.AuthenticateAsync(" admin ", "123456");

        Assert.That(account, Is.EqualTo(TestAccount));
    }

    private static AuthenticationService CreateService()
    {
        var hasher = new PasswordHasher<Account>();
        var hash = hasher.HashPassword(TestAccount, "123456");
        var repository = new TestAccountRepository(
            new AccountCredentials(TestAccount, hash));

        return new AuthenticationService(repository, hasher);
    }

    private sealed class TestAccountRepository : IAccountRepository
    {
        private readonly AccountCredentials _credentials;

        public TestAccountRepository(AccountCredentials credentials)
        {
            _credentials = credentials;
        }
        
        public Task<Account> CreateAsync(string login, string passwordHash, AccountRole role)
        {
            throw new NotSupportedException();
        }
        
        public Task<Account?> UpdateAsync(long id, string login, AccountRole role, string? passwordHash)
        {
            throw new NotSupportedException();
        }
        
        public Task<bool> DeleteAsync(long id) => throw new NotSupportedException();

        public Task<AccountCredentials?> FindByLoginAsync(string login)
        {
            var matches = string.Equals(
                login,
                _credentials.Account.Login,
                StringComparison.OrdinalIgnoreCase);

            return Task.FromResult(matches ? _credentials : null);
        }
        
        public Task<System.Collections.Generic.IReadOnlyList<Account>> GetAllAsync()
        {
            throw new NotSupportedException();
        }
    }
}