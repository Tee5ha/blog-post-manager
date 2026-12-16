using BlogManager.Domain.Users;

namespace BlogManager.Infrastructure.Persistence.Seed;

internal static class SeedUsers
{
    public const string AdminEmail = "admin@example.com";
    public const string WriterEmail = "writer@example.com";

    public static readonly IReadOnlyList<(string Email, string DisplayName, string Password, UserRole Role)> All =
    [
        (AdminEmail, "Amara Mensah", "Admin#Demo2026", UserRole.Admin),
        (WriterEmail, "Theo Laurent", "Writer#Demo2026", UserRole.User),
    ];
}
