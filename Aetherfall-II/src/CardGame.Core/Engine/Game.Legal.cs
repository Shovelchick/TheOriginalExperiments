namespace CardGame.Core;

public sealed partial class Game
{
    /// <summary>
    /// Enumerates the actions the current decider may take. Attack and block declarations are sampled
    /// (single creatures, "all in", and "no action") because the full space is exponential.
    /// </summary>
    public List<GameAction> LegalActions()
    {
        var acts = new List<GameAction>();
        switch (Phase)
        {
            case Phase.GameOver: break;
            case Phase.Mulligan:
                acts.Add(new MulliganAction(false));
                if (!Current.MulliganUsed) acts.Add(new MulliganAction(true));
                break;
            case Phase.Main:
                var p = Active;
                acts.Add(new EndTurnAction());
                if (!p.AttachedThisTurn && p.Shards.Count < Player.MaxShards)
                    foreach (var c in p.Hand) acts.Add(new AttachShardAction(c.Id));
                foreach (var c in p.Hand.ToList())
                {
                    if (WhyNotPlayable(p, c) is not null) continue;
                    var spec = c.Def.PlayTarget;
                    var targets = spec == TargetSpec.None ? [] : LegalTargets(spec, p, c);
                    if (targets.Count == 0) acts.Add(new PlayCardAction(c.Id));
                    else foreach (var t in targets) acts.Add(new PlayCardAction(c.Id, t.Id));
                }
                foreach (var perm in p.Permanents.ToList())
                    for (int i = 0; i < perm.Def.Abilities.Count; i++)
                    {
                        if (WhyNotActivatable(p, perm, i) is not null) continue;
                        var spec = perm.Def.Abilities[i].ChosenTarget;
                        if (spec == TargetSpec.None) { acts.Add(new ActivateAction(perm.Id, i)); continue; }
                        foreach (var t in LegalTargets(spec, p, perm)) acts.Add(new ActivateAction(perm.Id, i, t.Id));
                    }
                var atk = PossibleAttackers();
                foreach (var a in atk) acts.Add(new DeclareAttackersAction([a.Id]));
                if (atk.Count > 1) acts.Add(new DeclareAttackersAction(atk.Select(a => a.Id).ToList()));
                break;
            case Phase.Reaction:
                acts.Add(new PassReactionAction());
                var d = Defender;
                foreach (var c in d.Hand.Where(c => c.Def.Type == CardType.Reaction && ReactionBlock(d, c) is null))
                {
                    var targets = c.Def.PlayTarget == TargetSpec.None ? [] : LegalTargets(c.Def.PlayTarget, d, c);
                    if (targets.Count == 0) acts.Add(new CastReactionAction(c.Id));
                    else foreach (var t in targets) acts.Add(new CastReactionAction(c.Id, t.Id));
                }
                break;
            case Phase.Block:
                acts.Add(new DeclareBlocksAction([]));
                foreach (var att in Attackers)
                    foreach (var b in PossibleBlockers(att))
                        acts.Add(new DeclareBlocksAction([new BlockAssignment(b.Id, att.Id)]));
                break;
        }
        return acts;
    }
}
