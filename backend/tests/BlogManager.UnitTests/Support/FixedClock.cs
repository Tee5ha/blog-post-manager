using BlogManager.Application.Common;

namespace BlogManager.UnitTests.Support;

internal sealed class FixedClock : IClock
{
    public static readonly DateTimeOffset Start = new(2026, 6, 1, 9, 0, 0, TimeSpan.Zero);

    public DateTimeOffset UtcNow { get; private set; } = Start;

    public void Advance(TimeSpan by) => UtcNow = UtcNow.Add(by);
}
