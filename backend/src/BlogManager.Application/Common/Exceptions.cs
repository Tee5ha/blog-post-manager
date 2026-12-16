namespace BlogManager.Application.Common;

public abstract class AppException(string message) : Exception(message);

public sealed class NotFoundException(string message = "The requested resource was not found.")
    : AppException(message);

public sealed class ForbiddenException(string message = "You do not have permission to change this resource.")
    : AppException(message);

public sealed class UnauthorizedException(string message = "You need to sign in to do that.")
    : AppException(message);

public sealed class ConflictException(string message)
    : AppException(message);

public sealed class PreconditionFailedException(string message = "This resource was changed by someone else. Reload it and try again.")
    : AppException(message);

public sealed class PreconditionRequiredException(string message = "This request must include an If-Match header with the resource's ETag.")
    : AppException(message);
