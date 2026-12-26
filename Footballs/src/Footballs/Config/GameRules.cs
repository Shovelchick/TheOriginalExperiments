namespace Footballs.Config;

/// <summary>Scoring and timing choices for how the two sports meet. Tweak freely.</summary>
internal static class GameRules
{
    public const int TouchdownPoints = 6;
    public const int ConversionPoints = 1;
    public const int FieldGoalPoints = 3;
    public const int SafetyPoints = 2;
    public const int SoccerGoalPoints = 4;
    public const int OwnGoalPoints = 3;

    public const float HalfSeconds = 240f;
    public const int DownsPerSeries = 4;
    public const float FirstDownYards = 10f;
}
