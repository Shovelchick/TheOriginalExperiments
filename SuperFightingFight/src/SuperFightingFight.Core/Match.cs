using System.Numerics;

namespace SuperFightingFight.Core;

public enum MatchPhase
{
    Intro,
    Fighting,
    RoundOver,
    Finished,
}

public sealed record MatchRules(int RoundsToWin = 2, int RoundSeconds = 99, bool Training = false);

/// <summary>
/// The deterministic fight simulation. Call <see cref="Step"/> once per 60 Hz frame with each player's buttons.
/// </summary>
public sealed partial class Match
{
    public const float HalfWidth = 760;
    public const float MaxSeparation = 980;
    private const float Gravity = 0.9f;
    private const int IntroFrames = 120;
    private const int RoundOverFrames = 210;

    private readonly List<MatchEvent> _events = [];
    private int _phaseFrame;
    private int _timerFrames;

    public Match(Character left, Character right, MatchRules? rules = null)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        Rules = rules ?? new MatchRules();
        Fighters = [new Fighter(left, 0), new Fighter(right, 1)];
        StartRound();
    }

    public MatchRules Rules { get; }
    public IReadOnlyList<Fighter> Fighters { get; }
    public List<Shot> Shots { get; } = [];
    public List<Eruption> Eruptions { get; } = [];
    public IReadOnlyList<MatchEvent> Events => _events;
    public MatchPhase Phase { get; private set; }
    public int PhaseFrame => _phaseFrame;
    public int Round { get; private set; } = 1;
    public int Frame { get; private set; }

    /// <summary>Remaining frames of the freeze that sells an impact.</summary>
    public int HitStop { get; private set; }

    /// <summary>Remaining frames of the dramatic pause when a super starts.</summary>
    public int SuperFreeze { get; private set; }

    public int SecondsLeft => (_timerFrames + 59) / 60;

    /// <summary>The winner once <see cref="Phase"/> is Finished; null for a drawn match.</summary>
    public Fighter? Winner { get; private set; }

    public Fighter Opponent(Fighter fighter) => Fighters[1 - fighter.Side];

    private void StartRound()
    {
        Fighters[0].ResetForRound(-220, 1);
        Fighters[1].ResetForRound(220, -1);
        Shots.Clear();
        Eruptions.Clear();
        Phase = MatchPhase.Intro;
        _phaseFrame = 0;
        _timerFrames = Rules.RoundSeconds * 60;
        HitStop = SuperFreeze = 0;
    }

    /// <summary>Advances the simulation by one frame.</summary>
    public void Step(Buttons left, Buttons right)
    {
        _events.Clear();
        Frame++;
        var fighting = Phase == MatchPhase.Fighting;
        Fighters[0].Input.Push(fighting ? left : Buttons.None);
        Fighters[1].Input.Push(fighting ? right : Buttons.None);

        if (SuperFreeze > 0)
        {
            SuperFreeze--;
            return;
        }

        if (HitStop > 0)
        {
            HitStop--;
            return;
        }

        _phaseFrame++;
        UpdatePhase();

        // Slow motion after a knockout.
        if (Phase == MatchPhase.RoundOver && _phaseFrame < 60 && _phaseFrame % 3 != 0)
        {
            return;
        }

        foreach (var fighter in Fighters)
        {
            Think(fighter);
        }

        foreach (var fighter in Fighters)
        {
            Move(fighter);
        }

        Separate();
        ResolveStrikes();
        UpdateShots();
        UpdateEruptions();

        foreach (var fighter in Fighters)
        {
            Upkeep(fighter);
        }

        if (Phase == MatchPhase.Fighting)
        {
            CheckRoundEnd();
        }
    }

    private void UpdatePhase()
    {
        switch (Phase)
        {
            case MatchPhase.Intro:
                if (_phaseFrame == 1)
                {
                    var final = Fighters.All(f => f.RoundsWon == Rules.RoundsToWin - 1) && Rules.RoundsToWin > 1;
                    _events.Add(new Announce(Rules.Training ? "TRAINING" : final ? "FINAL ROUND" : $"ROUND {Round}", 80));
                }
                else if (_phaseFrame == 85)
                {
                    _events.Add(new Announce("FIGHT!", 45));
                }
                else if (_phaseFrame >= IntroFrames)
                {
                    Phase = MatchPhase.Fighting;
                    _phaseFrame = 0;
                }

                break;

            case MatchPhase.Fighting:
                if (!Rules.Training && _timerFrames > 0)
                {
                    _timerFrames--;
                }

                break;

            case MatchPhase.RoundOver:
                if (_phaseFrame == 90)
                {
                    foreach (var fighter in Fighters)
                    {
                        if (fighter.Health > 0 && fighter.Position.Y == 0 && Fighters.Any(f => f != fighter && f.Health < fighter.Health))
                        {
                            fighter.Move = null;
                            fighter.SetState(FighterState.Victory);
                        }
                    }
                }

                if (_phaseFrame >= RoundOverFrames)
                {
                    FinishRound();
                }

                break;
        }
    }

    private void CheckRoundEnd()
    {
        var a = Fighters[0];
        var b = Fighters[1];
        if (Rules.Training)
        {
            foreach (var fighter in Fighters)
            {
                // Refill a moment after the last hit so combos stay readable.
                if (Frame - fighter.LastHitFrame > 90)
                {
                    fighter.Health = fighter.Character.Health;
                    fighter.Spirit = Fighter.MaxSpirit;
                    fighter.Meter = Fighter.MaxMeter;
                }
                else if (fighter.Health <= 0)
                {
                    fighter.Health = 1;
                }
            }

            return;
        }

        var knockout = a.Health <= 0 || b.Health <= 0;
        if (!knockout && _timerFrames > 0)
        {
            return;
        }

        var ratioA = a.Health / (float)a.Character.Health;
        var ratioB = b.Health / (float)b.Character.Health;
        var draw = (a.Health <= 0 && b.Health <= 0) || (!knockout && ratioA == ratioB);
        if (!draw)
        {
            var winner = ratioA > ratioB ? a : b;
            winner.RoundsWon++;
            var perfect = winner.Health == winner.Character.Health;
            _events.Add(new Announce(perfect ? "PERFECT!" : knockout ? "K.O." : "TIME UP", 100));
        }
        else
        {
            _events.Add(new Announce("DRAW", 100));
        }

        if (knockout)
        {
            foreach (var fighter in Fighters.Where(f => f.Health <= 0))
            {
                _events.Add(new KnockOut(fighter.Side));
            }
        }

        Phase = MatchPhase.RoundOver;
        _phaseFrame = 0;
    }

    private void FinishRound()
    {
        // Repeated draws must not run forever.
        if (Fighters.Any(f => f.RoundsWon >= Rules.RoundsToWin) || Round >= Rules.RoundsToWin * 2 + 1)
        {
            var a = Fighters[0].RoundsWon;
            var b = Fighters[1].RoundsWon;
            Winner = a == b ? null : Fighters[a > b ? 0 : 1];
            Phase = MatchPhase.Finished;
            _phaseFrame = 0;
            return;
        }

        Round++;
        StartRound();
    }

    private void Upkeep(Fighter f)
    {
        if (f.Invulnerable > 0)
        {
            f.Invulnerable--;
        }

        if (f.State != FighterState.ChargeSpirit)
        {
            f.Spirit = Math.Min(Fighter.MaxSpirit, f.Spirit + 0.07f);
        }

        if (f.State is not (FighterState.Hitstun or FighterState.Juggled or FighterState.Dizzy or FighterState.Thrown))
        {
            f.Stun = Math.Max(0, f.Stun - 0.25f);
            if (f.ComboHits > 0)
            {
                f.ComboHits = 0;
                f.ComboDamage = 0;
            }
        }

        if (f.ComboDisplay > 0)
        {
            f.ComboDisplay--;
        }

        if (f.TrailingHealth > f.Health && f.ComboHits == 0)
        {
            f.TrailingHealth = Math.Max(f.Health, f.TrailingHealth - 5);
        }
    }
}
