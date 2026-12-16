using BlogManager.Infrastructure.Auth;

namespace BlogManager.UnitTests.Infrastructure;

public sealed class IdentityPasswordHasherTests
{
    private readonly IdentityPasswordHasher _hasher = new();

    [Fact]
    public void Hash_is_salted_and_verifies_only_the_original_password()
    {
        var first = _hasher.Hash("correct-horse-battery");
        var second = _hasher.Hash("correct-horse-battery");

        first.ShouldNotBe(second);
        first.ShouldNotContain("correct-horse-battery");
        _hasher.Verify(first, "correct-horse-battery").ShouldBeTrue();
        _hasher.Verify(first, "wrong-password").ShouldBeFalse();
    }
}
