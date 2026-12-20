namespace Divider.Tests.Support;

/// <summary>
/// Relógio com hora fixa, para conferir as datas gravadas pelos services.
/// </summary>
public sealed class FakeTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public static readonly DateTimeOffset DefaultNow = new(2026, 3, 15, 12, 0, 0, TimeSpan.Zero);

    public FakeTimeProvider() : this(DefaultNow)
    {
    }

    public DateTimeOffset UtcNow { get; set; } = utcNow;

    public override DateTimeOffset GetUtcNow() => UtcNow;
}
