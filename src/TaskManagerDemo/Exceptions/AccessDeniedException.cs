using System;

namespace TaskManagerDemo.Exceptions;

public sealed class AccessDeniedException() : 
    Exception("Недостаточно прав для выполнения операции.");