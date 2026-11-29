namespace ADLib.Util;

/// <summary>
///     Ensures a minimum gap between actions of a base delay plus or minus a random variation.
/// </summary>
public class RandomisedThrottle
{
    public RandomisedThrottle(TimeSpan baseDelay, TimeSpan variation)
    {
        if (variation > baseDelay)
        {
            throw new ArgumentOutOfRangeException(nameof(variation), "Variation cannot exceed the base delay");
        }

        BaseDelay = baseDelay;
        Variation = variation;
    }

    public TimeSpan BaseDelay { get; }

    public TimeSpan Variation { get; }

    private readonly object _lock = new();

    private DateTimeOffset _lastActionTime = DateTimeOffset.MinValue;

    public async Task Throttle(CancellationToken cancellationToken)
    {
        TimeSpan sleepTime;
        lock (_lock)
        {
            var delay = GetNextDelay();
            var timeSinceLastAction = DateTimeOffset.UtcNow - _lastActionTime;
            sleepTime = timeSinceLastAction < delay ? delay - timeSinceLastAction : TimeSpan.Zero;
            _lastActionTime = DateTimeOffset.UtcNow + sleepTime;
        }

        if (sleepTime > TimeSpan.Zero)
        {
            await Task.Delay(sleepTime, cancellationToken);
        }
    }

    private TimeSpan GetNextDelay()
    {
        var offsetMilliseconds = (Random.Shared.NextDouble() * 2 - 1) * Variation.TotalMilliseconds;
        return BaseDelay + TimeSpan.FromMilliseconds(offsetMilliseconds);
    }
}
