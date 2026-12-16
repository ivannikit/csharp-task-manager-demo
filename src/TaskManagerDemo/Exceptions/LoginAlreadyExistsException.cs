using System;

namespace TaskManagerDemo.Exceptions;

public sealed class LoginAlreadyExistsException(Exception innerException)
    : Exception("Этот логин уже занят.", innerException);