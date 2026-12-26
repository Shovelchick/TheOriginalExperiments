// 261205_code
// 261205_documentation

using Microsoft.Xna.Framework;

namespace ShovelchickGames.Startup;

/// <summary>What the studio ident shows and when. Sizes and positions are canvas pixels.</summary>
/// <param name="WordmarkText">The studio name.</param>
/// <param name="WordmarkFont">The font settings file for the studio name.</param>
/// <param name="WordmarkSize">The text size of the studio name.</param>
/// <param name="WordmarkOffset">How far below the ground the name sits.</param>
/// <param name="InkColor">The silhouette's colour.</param>
/// <param name="BackgroundColor">The canvas colour.</param>
/// <param name="CanvasWidth">The canvas width.</param>
/// <param name="CanvasHeight">The canvas height.</param>
/// <param name="Ground">The height of the ground.</param>
/// <param name="Center">The horizontal position where the figure comes to rest.</param>
/// <param name="Timeline">When each part happens.</param>
/// <param name="Performer">How the walking figure moves.</param>
/// <param name="Outline">The body's shape, from the top down.</param>
internal sealed record ShovelchickIntroSettings(
    string WordmarkText,
    string WordmarkFont,
    float WordmarkSize,
    float WordmarkOffset,
    Color InkColor,
    Color BackgroundColor,
    int CanvasWidth,
    int CanvasHeight,
    float Ground,
    float Center,
    ShovelchickTimeline Timeline,
    ShovelchickPerformer Performer,
    ShovelchickOutlinePoint[] Outline);

/// <summary>When each part of the ident finishes, in seconds from its start.</summary>
/// <param name="WalkEnd">The walk.</param>
/// <param name="TurnEnd">The turn to the front.</param>
/// <param name="LiftEnd">Raising the shovel.</param>
/// <param name="Impact">The strike on the ground.</param>
/// <param name="Recovery">The length of the recovery after the strike, rather than a finishing time.</param>
/// <param name="End">The whole ident.</param>
internal sealed record ShovelchickTimeline(
    float WalkEnd, float TurnEnd, float LiftEnd, float Impact, float Recovery, float End);

/// <summary>Left and right edges of the body at one height of the side profile, with the matching front width.</summary>
/// <param name="Y">The height, measured down from the top of the profile.</param>
/// <param name="Left">The left edge in the side view.</param>
/// <param name="Right">The right edge in the side view.</param>
/// <param name="FrontWidth">Half the width in the front view.</param>
internal sealed record ShovelchickOutlinePoint(float Y, float Left, float Right, float FrontWidth);

/// <summary>Distances and times that shape the figure's walk and its shovel. Sizes and positions are canvas pixels.</summary>
/// <param name="Start">Where the figure starts, left of the canvas.</param>
/// <param name="BrakingSeconds">How long before the walk ends the figure slows to a stop.</param>
/// <param name="ToeRollStart">How far through a step, as a part of 1, the foot starts rolling onto its toe.</param>
/// <param name="GripDistance">How far from the tip of the shovel the figure holds it.</param>
internal sealed record ShovelchickPerformer(float Start, float BrakingSeconds, float ToeRollStart, float GripDistance);
