using BlogManager.Application.Posts;
using BlogManager.Domain.Posts;
using BlogManager.Domain.Users;
using BlogManager.Infrastructure.Auth;
using Microsoft.AspNetCore.Authorization;

namespace BlogManager.Api.Auth;

internal sealed class PostOwnerRequirement : IAuthorizationRequirement;

internal sealed class PostOwnerHandler : AuthorizationHandler<PostOwnerRequirement, Post>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PostOwnerRequirement requirement, Post resource)
    {
        var isAdmin = context.User.IsInRole(nameof(UserRole.Admin));
        var isAuthor = Guid.TryParse(context.User.FindFirst(AuthClaims.Subject)?.Value, out var userId) && resource.IsAuthoredBy(userId);

        if (isAdmin || isAuthor)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

internal sealed class PostAuthorization(IAuthorizationService authorizationService, IHttpContextAccessor accessor) : IPostAuthorization
{
    public async Task<bool> CanManageAsync(Post post)
    {
        var user = accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        var result = await authorizationService.AuthorizeAsync(user, post, AuthPolicies.PostOwner);
        return result.Succeeded;
    }
}
