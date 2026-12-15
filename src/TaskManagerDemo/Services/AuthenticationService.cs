using TaskManagerDemo.Models;

namespace TaskManagerDemo.Services;

public sealed class AuthenticationService
{
    public Account? Authenticate(string login, string password)
    {
        if (login == "demo" && password == "demo")
            return new Account(1, login, AccountRole.Admin);

        return null;
    }
}