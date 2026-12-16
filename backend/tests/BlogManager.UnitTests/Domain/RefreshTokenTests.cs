using BlogManager.Domain.Users;
using BlogManager.UnitTests.Support;

namespace BlogManager.UnitTests.Domain;

public sealed class RefreshTokenTests
{
    [Fact]
    public void Token_is_active_until_it_expires()
    {
        var token = RefreshToken.Issue(Guid.NewGuid(), Guid.NewGuid(), "hash", FixedClock.Start, TimeSpan.FromDays(7));

        token.IsActive(FixedClock.Start.AddDays(6)).ShouldBeTrue();
        token.IsActive(FixedClock.Start.AddDays(7)).ShouldBeFalse();
    }

    [Fact]
    public void Revoking_records_the_replacement_once()
    {
        var token = RefreshToken.Issue(Guid.NewGuid(), Guid.NewGuid(), "hash", FixedClock.Start, TimeSpan.FromDays(7));
        var replacement = Guid.NewGuid();

        token.Revoke(FixedClock.Start, replacement);
        token.Revoke(FixedClock.Start.AddHours(1), Guid.NewGuid());

        token.IsActive(FixedClock.Start).ShouldBeFalse();
        token.RevokedAt.ShouldBe(FixedClock.Start);
        token.ReplacedById.ShouldBe(replacement);
    }
}
