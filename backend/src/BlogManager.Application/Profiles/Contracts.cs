namespace BlogManager.Application.Profiles;

public sealed record UpdateProfileRequest(string? DisplayName, string? Bio);

public sealed record WriterProfileDto(Guid Id, string DisplayName, string? Bio, DateTimeOffset MemberSince, int PublishedPostCount);
