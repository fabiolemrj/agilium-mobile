using Agilium.Mobile.Core.Services;

namespace Agilium.Mobile.Tests.TestDoubles;

public sealed class FakeClock : IClock
{
    public FakeClock(DateTimeOffset? start = null)
    {
        UtcNow = start ?? new DateTimeOffset(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);
    }

    public DateTimeOffset UtcNow { get; set; }

    public void Advance(TimeSpan delta) => UtcNow = UtcNow.Add(delta);
}
