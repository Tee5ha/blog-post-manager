using BlogManager.Application.Common;
using Npgsql;

namespace BlogManager.Infrastructure.Persistence;

internal static class DatabaseErrors
{
    public static AppException? Translate(PostgresException exception) => exception.SqlState switch
    {
        PostgresErrorCodes.UniqueViolation =>
            new ConflictException("This change conflicts with data saved at the same moment. Please try again."),
        PostgresErrorCodes.ForeignKeyViolation when exception.ConstraintName?.Contains("_users_", StringComparison.Ordinal) == true =>
            new UnauthorizedException("Your account could not be found. Please sign in again."),
        PostgresErrorCodes.ForeignKeyViolation =>
            new NotFoundException("Something this change refers to no longer exists."),
        _ => null,
    };
}
