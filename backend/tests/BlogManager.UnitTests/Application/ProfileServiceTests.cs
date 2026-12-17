using BlogManager.Application.Auth;
using BlogManager.Application.Common;
using BlogManager.Application.Posts;
using BlogManager.Application.Profiles;
using BlogManager.UnitTests.Support;
using FluentValidation;
using NSubstitute;

namespace BlogManager.UnitTests.Application;

public sealed class ProfileServiceTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IPostRepository _posts = Substitute.For<IPostRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly ProfileService _service;

    public ProfileServiceTests()
    {
        _service = new ProfileService(_users, _posts, _unitOfWork, _currentUser, new UpdateProfileRequestValidator());
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Writer_profile_shows_public_details_and_published_count()
    {
        var user = TestData.User();
        user.UpdateProfile("Test Reader", "Writes about ledgers.");
        _users.FindByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        _posts.CountPublishedByAuthorAsync(user.Id, Arg.Any<CancellationToken>()).Returns(4);

        var profile = await _service.GetWriterAsync(user.Id, Ct);

        profile.ShouldBe(new WriterProfileDto(user.Id, "Test Reader", "Writes about ledgers.", FixedClock.Start, 4));
    }

    [Fact]
    public async Task Unknown_writer_is_not_found()
    {
        await Should.ThrowAsync<NotFoundException>(() => _service.GetWriterAsync(Guid.NewGuid(), Ct));
    }

    [Fact]
    public async Task Updating_a_profile_changes_name_and_bio()
    {
        var user = TestData.User();
        _currentUser.UserId.Returns(user.Id);
        _users.FindForUpdateAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        var updated = await _service.UpdateMyProfileAsync(new UpdateProfileRequest("  New Name ", "  A short bio. "), Ct);

        updated.DisplayName.ShouldBe("New Name");
        updated.Bio.ShouldBe("A short bio.");
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Blank_bio_is_cleared()
    {
        var user = TestData.User();
        user.UpdateProfile("Test Reader", "Old bio");
        _currentUser.UserId.Returns(user.Id);
        _users.FindForUpdateAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        (await _service.UpdateMyProfileAsync(new UpdateProfileRequest("Test Reader", "   "), Ct)).Bio.ShouldBeNull();
    }

    [Fact]
    public async Task Profile_update_is_validated_and_requires_sign_in()
    {
        _currentUser.UserId.Returns(Guid.NewGuid());
        var ex = await Should.ThrowAsync<ValidationException>(() =>
            _service.UpdateMyProfileAsync(new UpdateProfileRequest("A", new string('x', 301)), Ct));
        ex.Errors.Select(e => e.PropertyName).ShouldBe(["DisplayName", "Bio"], ignoreOrder: true);

        _currentUser.UserId.Returns((Guid?)null);
        await Should.ThrowAsync<UnauthorizedException>(() => _service.UpdateMyProfileAsync(new UpdateProfileRequest("Name", null), Ct));
    }
}
