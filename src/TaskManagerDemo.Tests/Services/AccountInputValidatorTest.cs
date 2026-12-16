using NUnit.Framework;
using TaskManagerDemo.Services;

namespace TaskManagerDemo.Tests.Services;

public sealed class AccountInputValidatorTest
{
    [TestCase("user")]
    [TestCase(" User_1-test. ")]
    public void ValidateLogin_WithAllowedCharacters_ReturnsNull(string login)
    {
        var error = AccountInputValidator.ValidateLogin(login);

        Assert.That(error, Is.Null);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("user name")]
    [TestCase("пользователь")]
    [TestCase("user@name")]
    public void ValidateLogin_WithInvalidLogin_ReturnsError(string? login)
    {
        var error = AccountInputValidator.ValidateLogin(login);

        Assert.That(error, Is.Not.Null);
    }

    [TestCase("123456")]
    [TestCase("      ")]
    [TestCase(" pass ")]
    public void ValidatePassword_WithSixOrMoreCharacters_ReturnsNull(string password)
    {
        var error = AccountInputValidator.ValidatePassword(password);

        Assert.That(error, Is.Null);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("12345")]
    [TestCase("     ")]
    public void ValidatePassword_WithShortPassword_ReturnsError(string? password)
    {
        var error = AccountInputValidator.ValidatePassword(password);

        Assert.That(error, Is.Not.Null);
    }
}