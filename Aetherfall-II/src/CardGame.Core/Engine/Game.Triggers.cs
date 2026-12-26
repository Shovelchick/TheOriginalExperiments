namespace CardGame.Core;

public sealed partial class Game
{
    private sealed record Pending(Card Source, AbilityDef Ability, Card? Subject, Player Controller, int Target);

    private readonly Queue<Pending> _queue = new();
    private bool _resolving;

    // ---------------------------------------------------------------- emitting

    private static IEnumerable<AbilityDef> Triggered(Card c, Trigger t) =>
        c.Def.Abilities.Where(a => a.Kind == AbilityKind.Triggered && a.Trigger == t);

    private void Enqueue(Card source, AbilityDef ab, Card? subject, int target = GameAction.NoTarget) =>
        _queue.Enqueue(new Pending(source, ab, subject, source.Controller, target));

    /// <summary>Queue triggers for an event. Active player's permanents are queued first (APNAP).</summary>
    internal void Emit(Trigger t, Card? subject, Player? actor, int target = GameAction.NoTarget)
    {
        switch (t)
        {
            case Trigger.OnPlay or Trigger.OnDeath or Trigger.OnAttack or Trigger.OnDamaged or Trigger.OnBlock or Trigger.OnHit:
                if (subject is null) return;
                foreach (var ab in Triggered(subject, t)) Enqueue(subject, ab, subject, t == Trigger.OnPlay ? target : GameAction.NoTarget);
                break;
            case Trigger.StartTurn or Trigger.EndTurn or Trigger.Resonate:
                foreach (var perm in actor!.Permanents.ToList())
                    foreach (var ab in Triggered(perm, t)) Enqueue(perm, ab, null);
                break;
            case Trigger.AllyEnters or Trigger.AllyDies:
                foreach (var pl in OrderedPlayers())
                    foreach (var perm in pl.Permanents.ToList())
                    {
                        if (perm.Controller != subject!.Controller || perm == subject) continue;
                        foreach (var ab in Triggered(perm, t)) Enqueue(perm, ab, subject);
                    }
                break;
            case Trigger.EnemyDies:
                foreach (var pl in OrderedPlayers())
                    foreach (var perm in pl.Permanents.ToList())
                    {
                        if (perm.Controller == subject!.Controller) continue;
                        foreach (var ab in Triggered(perm, t)) Enqueue(perm, ab, subject);
                    }
                break;
            case Trigger.OnCast:
                foreach (var perm in actor!.Permanents.ToList())
                    foreach (var ab in Triggered(perm, t)) Enqueue(perm, ab, subject);
                break;
        }
    }

    private IEnumerable<Player> OrderedPlayers() => [Players[ActiveIndex], Players[1 - ActiveIndex]];

    // ---------------------------------------------------------------- resolution loop

    /// <summary>Resolve the trigger queue and state-based checks until the game is stable.</summary>
    internal void ResolveAll()
    {
        if (_resolving) return;
        _resolving = true;
        try
        {
            int guard = 0;
            while (!IsOver)
            {
                CheckState();
                if (IsOver || _queue.Count == 0) break;
                if (++guard > 5000) { AddLog(-1, "Trigger loop aborted."); _queue.Clear(); break; }
                Resolve(_queue.Dequeue());
            }
        }
        finally { _resolving = false; }
    }

    private static bool InPlay(Card c) => c.Zone is Zone.Battlefield or Zone.Relics or Zone.Location;

    private void Resolve(Pending p)
    {
        var ab = p.Ability;
        if (ab.Trigger is not (Trigger.OnPlay or Trigger.OnDeath) && !InPlay(p.Source)) return;
        if (!CheckCondition(ab.Condition, p.Source, p.Subject)) return;

        var ctx = new EffectContext(this, p.Source, p.Controller, p.Subject, ab);
        var spec = ab.ChosenTarget;
        if (spec != TargetSpec.None)
        {
            var legal = LegalTargets(spec, p.Controller, p.Source);
            TargetRef? chosen = null;
            if (p.Target != GameAction.NoTarget)
            {
                var t = legal.FirstOrDefault(x => x.Id == p.Target);
                if (t.Card is not null || t.Hero is not null) chosen = t;
            }
            else if (legal.Count > 0)
            {
                chosen = TargetPicker.Choose(this, p.Controller, p.Source, ab, legal);
            }
            if (chosen is null)
            {
                // Chosen target missing or illegal: only untargeted effects still happen.
                foreach (var e in ab.Effects.Where(e => !e.IsChosenTarget)) Run(ctx, e);
                return;
            }
            ctx.Chosen = chosen;
        }
        foreach (var e in ab.Effects)
        {
            if (IsOver) return;
            Run(ctx, e);
        }
    }

    private static void Run(EffectContext ctx, EffectDef e) => EffectRegistry.Execute(ctx, e);

    // ---------------------------------------------------------------- state-based checks

    internal void CheckState()
    {
        bool again;
        int guard = 0;
        do
        {
            again = false;
            if (++guard > 200) break;
            foreach (var pl in OrderedPlayers())
            {
                foreach (var c in pl.Creatures.ToList())
                {
                    if (c.Zone != Zone.Battlefield) continue;
                    int hp = EffHealth(c);
                    if (hp <= 0 || c.Damage >= hp || (c.DeathTouched && c.Damage > 0))
                    {
                        Destroy(c, sacrifice: hp <= 0);
                        again = true;
                    }
                }
            }
            CheckHeroes();
        } while (again && !IsOver);
    }
}
