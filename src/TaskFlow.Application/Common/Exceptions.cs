namespace TaskFlow.Application.Common;

/// <summary>Thrown when a resource does not exist or does not belong to the current user.</summary>
public sealed class NotFoundException(string resource, object key)
    : Exception($"{resource} '{key}' was not found.");

/// <summary>Thrown when a request conflicts with existing state (e.g. duplicate e-mail).</summary>
public sealed class ConflictException(string message) : Exception(message);

/// <summary>Thrown when login credentials are wrong. Deliberately vague to avoid user enumeration.</summary>
public sealed class InvalidCredentialsException() : Exception("Invalid e-mail or password.");
