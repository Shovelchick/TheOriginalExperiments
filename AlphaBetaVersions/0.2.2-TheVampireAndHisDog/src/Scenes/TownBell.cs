// 261206_code
// 261205_documentation

namespace TheVampireAndHisDog.Scenes;

/// <summary>Schedules the temple's periodic and local-hour strikes.</summary>
internal sealed class TownBell(DateTimeOffset localNow)
{
    private const double Period = 30;
    private const double StrikeSpacing = 2.1;

    private DateTimeOffset _observedHour = StartOfHour(localNow);
    private double _periodElapsed;
    private int _remaining;
    private bool _hourly;

    /// <summary>Seconds since the latest strike, used by the swinging bell animation.</summary>
    public double StrikeAge { get; private set; } = double.PositiveInfinity;

    /// <summary>Restarts the periodic timer when the town changes time of day.</summary>
    public void ResetPeriod() => _periodElapsed = 0;

    /// <summary>Advances the clock and reports whether to play a strike.</summary>
    /// <param name="elapsed">Elapsed game time.</param>
    /// <param name="periodicEnabled">Whether Dawn or Twilight chimes are active.</param>
    /// <param name="localNow">The computer's local time.</param>
    /// <returns>Whether a strike is due on this update.</returns>
    public bool Update(TimeSpan elapsed, bool periodicEnabled, DateTimeOffset localNow)
    {
        double seconds = elapsed.TotalSeconds;
        StrikeAge += seconds;
        _periodElapsed += seconds;
        bool periodicDue = periodicEnabled && _periodElapsed >= Period;
        if (periodicDue)
            _periodElapsed %= Period;

        DateTimeOffset currentHour = StartOfHour(localNow);
        bool hourlyDue = currentHour > _observedHour && localNow.Minute == 0;
        _observedHour = currentHour;

        if (hourlyDue)
        {
            _remaining = (localNow.Hour + 11) % 12 + 1;
            _hourly = true;
            StrikeAge = double.PositiveInfinity;
        }
        else if (periodicDue && !_hourly)
        {
            _remaining = 3;
            StrikeAge = double.PositiveInfinity;
        }

        if (_remaining == 0 || StrikeAge < StrikeSpacing)
            return false;

        _remaining--;
        if (_remaining == 0)
            _hourly = false;
        StrikeAge = 0;
        return true;
    }

    /// <summary>Gets the start of the current local hour, retaining its offset.</summary>
    /// <param name="localNow">The computer's local time.</param>
    /// <returns>The start of that hour.</returns>
    private static DateTimeOffset StartOfHour(DateTimeOffset localNow) =>
        new(localNow.Year, localNow.Month, localNow.Day, localNow.Hour, 0, 0, localNow.Offset);
}
