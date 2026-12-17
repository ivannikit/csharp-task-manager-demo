namespace TaskManagerDemo.Services;

public static class AccountInputValidator
{
    public static string? ValidateLogin(string? login)
    {
        if (string.IsNullOrWhiteSpace(login))
            return "Введите логин.";

        login = login.Trim();
        foreach (char character in login)
        {
            bool isAllowed =
                character is >= 'a' and <= 'z'
                    or >= 'A' and <= 'Z'
                    or >= '0' and <= '9'
                    or '_' or '-' or '.';

            if (!isAllowed)
                return "Логин может содержать латинские буквы, цифры и символы _, - и .";
        }

        return null;
    }

    public static string? ValidatePassword(string? password)
    {
        if (string.IsNullOrEmpty(password))
            return "Пароль не может быть пустым.";

        if (password.Length < 6)
            return "Пароль должен содержать не менее 6 символов.";

        return null;
    }
}