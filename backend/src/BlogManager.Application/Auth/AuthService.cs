using BlogManager.Application.Common;
using BlogManager.Domain.Users;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace BlogManager.Application.Auth;

internal sealed partial class AuthService(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    ICurrentUser currentUser,
    IClock clock,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator,
    ILogger<AuthService> logger) : IAuthService
{
    public const string InvalidCredentialsMessage = "Invalid email or password.";
    public const string SessionExpiredMessage = "Your session has expired. Please sign in again.";

    private static string? s_timingHash;

    public async Task<AuthSession> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        await registerValidator.ValidateAndThrowAsync(request, cancellationToken);

        var email = User.NormalizeEmail(request.Email);
        if (await users.ExistsByEmailAsync(email, cancellationToken))
        {
            throw new ConflictException("An account with this email already exists.");
        }

        var user = User.Create(email, request.DisplayName!, passwordHasher.Hash(request.Password!), UserRole.User, clock.UtcNow);
        users.Add(user);
        LogRegistered(user.Id);

        return await IssueSessionAsync(user, Guid.NewGuid(), replacing: null, cancellationToken);
    }

    public async Task<AuthSession> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        await loginValidator.ValidateAndThrowAsync(request, cancellationToken);

        var now = clock.UtcNow;
        var user = await users.FindByEmailAsync(User.NormalizeEmail(request.Email), cancellationToken);
        if (user is null)
        {
            passwordHasher.Verify(s_timingHash ??= passwordHasher.Hash("timing-equaliser"), request.Password!);
            throw new UnauthorizedException(InvalidCredentialsMessage);
        }

        if (user.IsLockedOut(now))
        {
            LogLockedOutAttempt(user.Id);
            throw new UnauthorizedException(InvalidCredentialsMessage);
        }

        if (!passwordHasher.Verify(user.PasswordHash, request.Password!))
        {
            user.RegisterFailedLogin(now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            LogFailedLogin(user.Id, user.FailedLoginCount);
            throw new UnauthorizedException(InvalidCredentialsMessage);
        }

        user.RegisterSuccessfulLogin();
        return await IssueSessionAsync(user, Guid.NewGuid(), replacing: null, cancellationToken);
    }

    public async Task<AuthSession> RefreshAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            throw new UnauthorizedException(SessionExpiredMessage);
        }

        var now = clock.UtcNow;
        var stored = await refreshTokens.FindByHashAsync(tokenService.HashRefreshToken(refreshToken), cancellationToken)
            ?? throw new UnauthorizedException(SessionExpiredMessage);

        if (stored.IsRevoked)
        {
            await refreshTokens.RevokeFamilyAsync(stored.FamilyId, now, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            LogTokenReuse(stored.UserId, stored.FamilyId);
            throw new UnauthorizedException(SessionExpiredMessage);
        }

        if (!stored.IsActive(now))
        {
            throw new UnauthorizedException(SessionExpiredMessage);
        }

        var user = await users.FindByIdAsync(stored.UserId, cancellationToken)
            ?? throw new UnauthorizedException(SessionExpiredMessage);

        return await IssueSessionAsync(user, stored.FamilyId, stored, cancellationToken);
    }

    public async Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var stored = await refreshTokens.FindByHashAsync(tokenService.HashRefreshToken(refreshToken), cancellationToken);
        if (stored is null)
        {
            return;
        }

        await refreshTokens.RevokeFamilyAsync(stored.FamilyId, clock.UtcNow, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<UserDto> GetCurrentUserAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException();
        var user = await users.FindByIdAsync(userId, cancellationToken) ?? throw new UnauthorizedException();
        return ToDto(user);
    }

    internal static UserDto ToDto(User user) => new(user.Id, user.Email, user.DisplayName, user.Bio, user.Role);

    private async Task<AuthSession> IssueSessionAsync(User user, Guid familyId, RefreshToken? replacing, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var rawRefreshToken = tokenService.GenerateRefreshToken();
        var refresh = RefreshToken.Issue(user.Id, familyId, tokenService.HashRefreshToken(rawRefreshToken), now, tokenService.RefreshTokenLifetime);

        replacing?.Revoke(now, refresh.Id);
        refreshTokens.Add(refresh);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var access = tokenService.CreateAccessToken(user);
        return new AuthSession(new AuthResponse(access.Token, access.ExpiresAt, ToDto(user)), rawRefreshToken, refresh.ExpiresAt);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId} registered")]
    private partial void LogRegistered(Guid userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed login for user {UserId} ({FailedLoginCount} consecutive)")]
    private partial void LogFailedLogin(Guid userId, int failedLoginCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Login attempt for locked-out user {UserId}")]
    private partial void LogLockedOutAttempt(Guid userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Refresh token reuse detected for user {UserId}; revoked token family {FamilyId}")]
    private partial void LogTokenReuse(Guid userId, Guid familyId);
}
