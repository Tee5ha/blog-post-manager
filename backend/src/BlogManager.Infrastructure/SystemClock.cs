using BlogManager.Application.Common;

namespace BlogManager.Infrastructure;

internal sealed class SystemClock(TimeProvider timeProvider) : IClock
{
    public DateTimeOffset UtcNow => timeProvider.GetUtcNow();
}
