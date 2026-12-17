using BlogManager.Domain.Common;
using BlogManager.Domain.Users;
using BlogManager.UnitTests.Support;

namespace BlogManager.UnitTests.Domain;

public sealed class UserTests
{
    [Fact]
    public void Email_is_normalized()
    {
        User.Create("  Reader@Example.COM ", "Reader", "hash", UserRole.User, FixedClock.Start).Email.ShouldBe("reader@example.com");
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("")]
    [InlineData("name@localhost")]
    [InlineData("a b@example.com")]
    public void Invalid_email_is_rejected(string email)
    {
        Should.Throw<DomainException>(() => User.Create(email, "Reader", "hash", UserRole.User, FixedClock.Start)).Field.ShouldBe("email");
    }

    [Fact]
    public void Account_locks_after_five_failed_logins_for_fifteen_minutes()
    {
        var user = TestData.User();
        var now = FixedClock.Start;

        for (var i = 0; i < User.MaxFailedLogins - 1; i++)
        {
            user.RegisterFailedLogin(now);
        }

        user.IsLockedOut(now).ShouldBeFalse();

        user.RegisterFailedLogin(now);

        user.IsLockedOut(now).ShouldBeTrue();
        user.IsLockedOut(now.AddMinutes(14)).ShouldBeTrue();
        user.IsLockedOut(now.AddMinutes(15)).ShouldBeFalse();
    }

    [Fact]
    public void Failure_after_an_expired_lockout_starts_a_fresh_count()
    {
        var user = TestData.User();
        for (var i = 0; i < User.MaxFailedLogins; i++)
        {
            user.RegisterFailedLogin(FixedClock.Start);
        }

        user.RegisterFailedLogin(FixedClock.Start.AddMinutes(20));

        user.FailedLoginCount.ShouldBe(1);
        user.LockoutEndsAt.ShouldBeNull();
    }

    [Fact]
    public void Successful_login_resets_the_counter()
    {
        var user = TestData.User();
        user.RegisterFailedLogin(FixedClock.Start);

        user.RegisterSuccessfulLogin();

        user.FailedLoginCount.ShouldBe(0);
        user.LockoutEndsAt.ShouldBeNull();
    }

    [Fact]
    public void Profile_update_trims_and_bounds_name_and_bio()
    {
        var user = TestData.User();

        user.UpdateProfile("  Priya Shah ", "  Reads everything.  ");
        user.DisplayName.ShouldBe("Priya Shah");
        user.Bio.ShouldBe("Reads everything.");

        Should.Throw<DomainException>(() => user.UpdateProfile("P", null)).Field.ShouldBe("displayName");
        Should.Throw<DomainException>(() => user.UpdateProfile("Priya", new string('x', User.BioMaxLength + 1))).Field.ShouldBe("bio");
    }
}
