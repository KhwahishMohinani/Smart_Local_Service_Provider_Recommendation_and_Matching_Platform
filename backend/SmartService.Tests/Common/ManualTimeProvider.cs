namespace SmartService.Tests.Common;

/// <summary>
/// Follows the real clock until a test pins it, then only moves when the test advances it.
/// </summary>
public sealed class ManualTimeProvider : TimeProvider
{
    private DateTimeOffset? _pinnedUtcNow;

    public override DateTimeOffset GetUtcNow() => _pinnedUtcNow ?? base.GetUtcNow();

    public void Set(DateTimeOffset utcNow) => _pinnedUtcNow = utcNow;

    public void Advance(TimeSpan duration) => _pinnedUtcNow = GetUtcNow() + duration;
}
