namespace Footballs.Config;

/// <summary>
/// Every dimension of the combined pitch, in yards. X runs goal to goal, Z touchline to touchline, Y is up.
/// The field texture, the rules and the AI all read from here, so change the layout in this file only.
/// </summary>
internal static class FieldLayout
{
    // 120 x 70 yards is both a full American field length and a legal soccer pitch.
    public const float HalfLength = 60f;
    public const float HalfWidth = 35f;

    // American football markings.
    public const float GoalLineX = 50f;
    public const float HashZ = 6.2f;
    public const float NumbersZ = 23f;

    // Soccer markings.
    public const float CenterCircleRadius = 10f;
    public const float PenaltyDepth = 18f;
    public const float PenaltyHalfWidth = 22f;
    public const float GoalAreaDepth = 6f;
    public const float GoalAreaHalfWidth = 10f;
    public const float PenaltySpotDistance = 12f;
    public const float CornerRadius = 2f;

    // Scoring frames. Both ends share a mouth width so each attack has a comparable target.
    public const float GoalHalfWidth = 4f;
    public const float NetHeight = 2.8f;
    public const float NetDepth = 2.8f;
    public const float CrossbarHeight = 3.0f;
    public const float UprightTop = 10f;

    /// <summary>The American team defends the uprights at -X and attacks +X.</summary>
    public const float UprightsX = -HalfLength;

    /// <summary>The soccer team defends the net at +X and attacks -X.</summary>
    public const float NetX = HalfLength;
}
