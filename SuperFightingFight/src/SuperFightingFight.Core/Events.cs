using System.Numerics;

namespace SuperFightingFight.Core;

public sealed record Hit(Vector2 Position, Strength Strength, int Facing);

public sealed record Blocked(Vector2 Position);

public sealed record Swing(Strength Strength);

public sealed record SpecialStarted(Fighter Fighter, string Name, bool Super, bool Enhanced);

public sealed record Landed(Vector2 Position, bool Hard);

public sealed record Vanished(Vector2 Position);

public sealed record Announce(string Text, int Frames);

public sealed record KnockOut(int Loser);

/// <summary>Something that happened in a frame which presentation may react to.</summary>
public union MatchEvent(Hit, Blocked, Swing, SpecialStarted, Landed, Vanished, Announce, KnockOut);
