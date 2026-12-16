using Microsoft.AspNetCore.Identity;

namespace BlogManager.Infrastructure.Auth;

internal sealed class IdentityPasswordHasher : Application.Auth.IPasswordHasher
{
    private static readonly PasswordOwner Owner = new();
    private readonly PasswordHasher<PasswordOwner> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(Owner, password);

    public bool Verify(string passwordHash, string password) =>
        _hasher.VerifyHashedPassword(Owner, passwordHash, password) != PasswordVerificationResult.Failed;

    private sealed class PasswordOwner;
}
