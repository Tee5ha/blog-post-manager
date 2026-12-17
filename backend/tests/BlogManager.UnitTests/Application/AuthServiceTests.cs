using BlogManager.Application.Auth;
using BlogManager.Application.Common;
using BlogManager.Domain.Users;
using BlogManager.UnitTests.Support;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace BlogManager.UnitTests.Application;

public sealed class AuthServiceTests
{
    private const string Password = "Correct-Horse-7battery";

    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IRefreshTokenRepository _refreshTokens = Substitute.For<IRefreshTokenRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly FixedClock _clock = new();
    private readonly AuthService _service;
    private readonly List<RefreshToken> _addedTokens = [];

    public AuthServiceTests()
    {
        _hasher.Hash(Arg.Any<string>()).Returns(call => $"hashed:{call.Arg<string>()}");
        _hasher.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(call => call.ArgAt<string>(0) == $"hashed:{call.ArgAt<string>(1)}");

        var counter = 0;
        _tokens.GenerateRefreshToken().Returns(_ => $"raw-{++counter}");
        _tokens.HashRefreshToken(Arg.Any<string>()).Returns(call => $"sha:{call.Arg<string>()}");
        _tokens.RefreshTokenLifetime.Returns(TimeSpan.FromDays(7));
        _tokens.CreateAccessToken(Arg.Any<User>()).Returns(new AccessToken("jwt", FixedClock.Start.AddMinutes(15)));
        _refreshTokens.When(r => r.Add(Arg.Any<RefreshToken>())).Do(call => _addedTokens.Add(call.Arg<RefreshToken>()));

        _service = new AuthService(
            _users,
            _refreshTokens,
            _unitOfWork,
            _hasher,
            _tokens,
            _currentUser,
            _clock,
            new RegisterRequestValidator(),
            new LoginRequestValidator(),
            NullLogger<AuthService>.Instance);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private User ArrangeUser(string email = "reader@example.com")
    {
        var user = User.Create(email, "Reader", $"hashed:{Password}", UserRole.User, FixedClock.Start);
        _users.FindByEmailAsync(email, Arg.Any<CancellationToken>()).Returns(user);
        return user;
    }

    [Fact]
    public async Task Register_creates_a_user_with_a_hashed_password_and_signs_them_in()
    {
        User? added = null;
        _users.When(u => u.Add(Arg.Any<User>())).Do(call => added = call.Arg<User>());

        var session = await _service.RegisterAsync(new RegisterRequest(" New@Example.com ", Password, "New Person"), Ct);

        added.ShouldNotBeNull();
        added.Email.ShouldBe("new@example.com");
        added.PasswordHash.ShouldBe($"hashed:{Password}");
        added.Role.ShouldBe(UserRole.User);
        session.Response.AccessToken.ShouldBe("jwt");
        session.RefreshToken.ShouldBe("raw-1");
        _addedTokens.Single().TokenHash.ShouldBe("sha:raw-1");
        session.RefreshTokenExpiresAt.ShouldBe(FixedClock.Start.AddDays(7));
    }

    [Fact]
    public async Task Register_with_an_existing_email_conflicts()
    {
        _users.ExistsByEmailAsync("taken@example.com", Arg.Any<CancellationToken>()).Returns(true);

        await Should.ThrowAsync<ConflictException>(() => _service.RegisterAsync(new RegisterRequest("taken@example.com", Password, "Someone"), Ct));
    }

    [Fact]
    public async Task Register_validates_password_length()
    {
        var ex = await Should.ThrowAsync<ValidationException>(() => _service.RegisterAsync(new RegisterRequest("a@example.com", "short", "Someone"), Ct));

        ex.Errors.ShouldContain(e => e.PropertyName == "Password");
    }

    [Fact]
    public async Task Login_with_unknown_email_gives_the_generic_message()
    {
        var ex = await Should.ThrowAsync<UnauthorizedException>(() => _service.LoginAsync(new LoginRequest("nobody@example.com", Password), Ct));

        ex.Message.ShouldBe(AuthService.InvalidCredentialsMessage);
        _hasher.Received().Verify(Arg.Any<string>(), Password);
    }

    [Fact]
    public async Task Login_with_wrong_password_counts_the_failure_and_gives_the_generic_message()
    {
        var user = ArrangeUser();

        var ex = await Should.ThrowAsync<UnauthorizedException>(() => _service.LoginAsync(new LoginRequest(user.Email, "wrong-password"), Ct));

        ex.Message.ShouldBe(AuthService.InvalidCredentialsMessage);
        user.FailedLoginCount.ShouldBe(1);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Fifth_failure_locks_the_account_even_for_the_right_password()
    {
        var user = ArrangeUser();
        for (var i = 0; i < User.MaxFailedLogins; i++)
        {
            await Should.ThrowAsync<UnauthorizedException>(() => _service.LoginAsync(new LoginRequest(user.Email, "wrong-password"), Ct));
        }

        var ex = await Should.ThrowAsync<UnauthorizedException>(() => _service.LoginAsync(new LoginRequest(user.Email, Password), Ct));

        ex.Message.ShouldBe(AuthService.InvalidCredentialsMessage);
        user.IsLockedOut(_clock.UtcNow).ShouldBeTrue();
    }

    [Fact]
    public async Task Login_works_again_after_the_lockout_expires()
    {
        var user = ArrangeUser();
        for (var i = 0; i < User.MaxFailedLogins; i++)
        {
            user.RegisterFailedLogin(_clock.UtcNow);
        }

        _clock.Advance(User.LockoutDuration);
        var session = await _service.LoginAsync(new LoginRequest(user.Email, Password), Ct);

        session.Response.User.Email.ShouldBe(user.Email);
        user.FailedLoginCount.ShouldBe(0);
    }

    [Fact]
    public async Task Refresh_rotates_the_token_within_the_same_family()
    {
        var user = TestData.User();
        var familyId = Guid.NewGuid();
        var existing = ArrangeStoredToken(user, familyId, "raw-old");

        var session = await _service.RefreshAsync("raw-old", Ct);

        var issued = _addedTokens.Single();
        issued.FamilyId.ShouldBe(familyId);
        existing.IsRevoked.ShouldBeTrue();
        existing.ReplacedById.ShouldBe(issued.Id);
        session.RefreshToken.ShouldBe("raw-1");
    }

    [Fact]
    public async Task Reusing_a_revoked_token_revokes_the_whole_family()
    {
        var familyId = Guid.NewGuid();
        var reused = ArrangeStoredToken(TestData.User(), familyId, "raw-old");
        reused.Revoke(_clock.UtcNow, Guid.NewGuid());

        await Should.ThrowAsync<UnauthorizedException>(() => _service.RefreshAsync("raw-old", Ct));

        await _refreshTokens.Received(1).RevokeFamilyAsync(familyId, _clock.UtcNow, Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        _addedTokens.ShouldBeEmpty();
    }

    [Fact]
    public async Task Expired_refresh_tokens_are_rejected()
    {
        ArrangeStoredToken(TestData.User(), Guid.NewGuid(), "raw-old");
        _clock.Advance(TimeSpan.FromDays(8));

        await Should.ThrowAsync<UnauthorizedException>(() => _service.RefreshAsync("raw-old", Ct));
        _addedTokens.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("unknown")]
    public async Task Missing_or_unknown_refresh_tokens_are_rejected(string? token)
    {
        await Should.ThrowAsync<UnauthorizedException>(() => _service.RefreshAsync(token, Ct));
    }

    [Fact]
    public async Task Logout_revokes_the_token_family()
    {
        var familyId = Guid.NewGuid();
        ArrangeStoredToken(TestData.User(), familyId, "raw-old");

        await _service.LogoutAsync("raw-old", Ct);

        await _refreshTokens.Received(1).RevokeFamilyAsync(familyId, _clock.UtcNow, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("unknown")]
    public async Task Logout_without_a_known_token_does_nothing(string? token)
    {
        await _service.LogoutAsync(token, Ct);

        await _refreshTokens.DidNotReceive().RevokeFamilyAsync(Arg.Any<Guid>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Current_user_requires_sign_in()
    {
        await Should.ThrowAsync<UnauthorizedException>(() => _service.GetCurrentUserAsync(Ct));
    }

    [Fact]
    public async Task Current_user_is_loaded_by_id()
    {
        var user = TestData.User(UserRole.Admin);
        _currentUser.UserId.Returns(user.Id);
        _users.FindByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        var dto = await _service.GetCurrentUserAsync(Ct);

        dto.ShouldBe(new UserDto(user.Id, user.Email, user.DisplayName, null, UserRole.Admin));
    }

    private RefreshToken ArrangeStoredToken(User user, Guid familyId, string raw)
    {
        var token = RefreshToken.Issue(user.Id, familyId, $"sha:{raw}", _clock.UtcNow, TimeSpan.FromDays(7));
        _users.FindByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        _refreshTokens.FindByHashAsync($"sha:{raw}", Arg.Any<CancellationToken>()).Returns(token);
        return token;
    }
}
