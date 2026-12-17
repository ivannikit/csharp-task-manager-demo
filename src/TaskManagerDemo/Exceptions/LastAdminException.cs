using System;

namespace TaskManagerDemo.Exceptions;

public sealed class LastAdminException()
    : Exception("В системе должен остаться хотя бы один администратор.");