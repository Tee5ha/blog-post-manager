using BlogManager.Application.Auth;
using BlogManager.Application.Common;
using BlogManager.Application.Posts;
using FluentValidation;

namespace BlogManager.Application.Profiles;

internal sealed class ProfileService(
    IUserRepository users,
    IPostRepository posts,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IValidator<UpdateProfileRequest> validator) : IProfileService
{
    public async Task<WriterProfileDto> GetWriterAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(id, cancellationToken) ?? throw new NotFoundException("Writer not found.");
        var published = await posts.CountPublishedByAuthorAsync(id, cancellationToken);
        return new WriterProfileDto(user.Id, user.DisplayName, user.Bio, user.CreatedAt, published);
    }

    public async Task<UserDto> UpdateMyProfileAsync(UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException();
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var user = await users.FindForUpdateAsync(userId, cancellationToken) ?? throw new UnauthorizedException();
        user.UpdateProfile(request.DisplayName!, request.Bio);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return AuthService.ToDto(user);
    }
}
