using BlogManager.Domain.Users;

namespace BlogManager.Infrastructure.Persistence.Seed;

internal static class SeedUsers
{
    public const string AdminEmail = "admin@example.com";
    public const string WriterEmail = "writer@example.com";

    public static readonly IReadOnlyList<(string Email, string DisplayName, string Password, UserRole Role, string Bio)> All =
    [
        (AdminEmail, "Amara Mensah", "Admin#Demo2026", UserRole.Admin, "Editor. Writes about payments, small business finance and the people behind the numbers."),
        (WriterEmail, "Theo Laurent", "Writer#Demo2026", UserRole.User, "Engineer on ledgers and payment APIs. Explains how money moves, and what breaks when it does."),
    ];
}
