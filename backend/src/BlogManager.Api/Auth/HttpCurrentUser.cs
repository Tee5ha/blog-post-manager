using BlogManager.Application.Common;
using BlogManager.Domain.Users;
using BlogManager.Infrastructure.Auth;

namespace BlogManager.Api.Auth;

internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid? UserId =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirst(AuthClaims.Subject)?.Value, out var id) ? id : null;

    public bool IsAdmin => accessor.HttpContext?.User.IsInRole(nameof(UserRole.Admin)) ?? false;
}
