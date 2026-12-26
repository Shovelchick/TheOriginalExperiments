namespace CardGame.Core;

/// <summary>Base type of everything a player (human or AI) can ask the engine to do.</summary>
public abstract record GameAction
{
    /// <summary>Marker for "no target chosen".</summary>
    public const int NoTarget = int.MinValue;
}

public sealed record MulliganAction(bool Redraw) : GameAction;
public sealed record AttachShardAction(int CardId) : GameAction;
public sealed record PlayCardAction(int CardId, int Target = GameAction.NoTarget) : GameAction;
public sealed record ActivateAction(int CardId, int AbilityIndex, int Target = GameAction.NoTarget) : GameAction;
public sealed record DeclareAttackersAction(IReadOnlyList<int> AttackerIds) : GameAction;
public sealed record CastReactionAction(int CardId, int Target = GameAction.NoTarget) : GameAction;
public sealed record PassReactionAction : GameAction;
public sealed record BlockAssignment(int BlockerId, int AttackerId);
public sealed record DeclareBlocksAction(IReadOnlyList<BlockAssignment> Blocks) : GameAction;
public sealed record EndTurnAction : GameAction;

public readonly record struct ActionResult(bool Ok, string Error)
{
    public static ActionResult Success => new(true, "");
    public static ActionResult Fail(string why) => new(false, why);
}

public sealed record LogEntry(int Turn, int Player, string Text);

/// <summary>A resolved target: either a creature/permanent or a hero.</summary>
public readonly record struct TargetRef(Card? Card, Player? Hero)
{
    public static TargetRef Of(Card c) => new(c, null);
    public static TargetRef Of(Player p) => new(null, p);
    public int Id => Card?.Id ?? Hero!.TargetId;
}
