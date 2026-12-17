using System;

namespace TaskManagerDemo.Exceptions;

public sealed class LastAdminException()
    : Exception("Нельзя изменить роль последнего администратора.");