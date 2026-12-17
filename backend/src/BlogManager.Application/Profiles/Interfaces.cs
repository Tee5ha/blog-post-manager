using BlogManager.Application.Auth;

namespace BlogManager.Application.Profiles;

public interface IProfileService
{
    Task<WriterProfileDto> GetWriterAsync(Guid id, CancellationToken cancellationToken);

    Task<UserDto> UpdateMyProfileAsync(UpdateProfileRequest request, CancellationToken cancellationToken);
}
