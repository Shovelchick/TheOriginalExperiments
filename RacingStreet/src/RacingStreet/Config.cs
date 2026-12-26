namespace RacingStreet;

/// <summary>Shared tuning constants for the pseudo-3D road engine and gameplay.</summary>
public static class Cfg
{
    public const int W = 1280;
    public const int H = 720;

    /// <summary>Length of one road segment in world units.</summary>
    public const float SegLen = 200f;
    /// <summary>Half the road width in world units (the road spans -1..+1 road units).</summary>
    public const float RoadWidth = 1400f;
    public const float CameraHeight = 1000f;
    public const float FovDeg = 100f;
    public const int DrawDistance = 240;
    /// <summary>Real-world meters represented by one segment.</summary>
    public const float MetersPerSegment = 4f;
    public const float Horizon = H * 0.42f;

    public const float MaxSpeed = SegLen * 38f;
    public const float Accel = MaxSpeed / 5f;
    public const float Braking = -MaxSpeed;
    public const float Decel = -MaxSpeed / 5f;
    public const float OffRoadDecel = -MaxSpeed / 2f;
    public const float OffRoadLimit = MaxSpeed / 4f;
    public const float Centrifugal = 0.3f;

    /// <summary>Car width in world units.</summary>
    public const float CarWidth = 420f;
    /// <summary>Car width in road units.</summary>
    public const float CarW = CarWidth / RoadWidth;

    public static readonly float CameraDepth = 1f / MathF.Tan(FovDeg * 0.5f * MathF.PI / 180f);
    /// <summary>Distance from camera to the player car.</summary>
    public static readonly float PlayerZ = CameraHeight * CameraDepth;

    public const int CheckpointSpacing = 450;
    public const int PadSegments = DrawDistance + 30;

    public const string Attribution = "MAP DATA (C) OPENSTREETMAP CONTRIBUTORS (ODBL)";
}
