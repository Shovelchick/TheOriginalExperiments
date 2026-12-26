namespace CardGame.Core;

/// <summary>
/// Deterministic, UI-independent rules engine. All randomness flows from the seed; all input is a <see cref="GameAction"/>.
/// </summary>
public sealed partial class Game
{
    public const int MaxTurns = 120;
    public const int OpeningHand = 5;
    public const int MulliganHand = 4;

    public CardDatabase Db { get; }
    public Player[] Players { get; }
    public int ActiveIndex { get; private set; }
    public int TurnNumber { get; private set; }
    public Phase Phase { get; private set; } = Phase.Mulligan;
    public int WinnerIndex { get; private set; } = -1;
    public bool IsDraw { get; private set; }
    public string EndReason { get; private set; } = "";
    public int FirstPlayer { get; private set; }
    public ulong Seed { get; }
    public List<LogEntry> Log { get; } = [];
    public event Action<LogEntry>? Logged;

    internal Rng Rng { get; }
    private readonly Dictionary<int, Card> _cards = [];
    private int _nextCardId = 1;
    private int _mulliganIdx;

    public Player Active => Players[ActiveIndex];
    public Player Other => Players[1 - ActiveIndex];
    public Player Defender => Other;

    /// <summary>Whose input the engine is waiting for.</summary>
    public Player Current => Phase switch
    {
        Phase.Mulligan => Players[_mulliganIdx],
        Phase.Reaction or Phase.Block => Defender,
        _ => Active,
    };

    public bool IsOver => Phase == Phase.GameOver;

    public Game(CardDatabase db, IReadOnlyList<string> deck0, IReadOnlyList<string> deck1, ulong seed, string name0 = "You", string name1 = "Opponent")
    {
        Db = db;
        Seed = seed;
        Rng = new Rng(seed);
        Players = [new Player(0, name0), new Player(1, name1)];
        Populate(Players[0], deck0);
        Populate(Players[1], deck1);
        Rng.Shuffle(Players[0].Deck);
        Rng.Shuffle(Players[1].Deck);
        FirstPlayer = Rng.Next(2);
        foreach (var p in Players) DrawRaw(p, OpeningHand);
        _mulliganIdx = FirstPlayer;
        Phase = Phase.Mulligan;
        AddLog(-1, "Game start. " + Players[FirstPlayer].Name + " goes first.");
    }

    private void Populate(Player p, IReadOnlyList<string> ids)
    {
        foreach (var id in ids)
        {
            var c = NewCard(Db.Get(id), p);
            c.Zone = Zone.Deck;
            p.Deck.Add(c);
        }
    }

    internal Card NewCard(CardDef def, Player owner)
    {
        var c = new Card(_nextCardId++, def, owner);
        _cards[c.Id] = c;
        return c;
    }

    public Card? FindCard(int id) => _cards.TryGetValue(id, out var c) ? c : null;

    public Player OpponentOf(Player p) => Players[1 - p.Index];

    internal string Verb(Player p, string verb) => p.Name == "You" ? verb : (verb.EndsWith("s") ? verb + "es" : verb + "s");

    public void AddLog(int player, string text)
    {
        var e = new LogEntry(TurnNumber, player, text);
        Log.Add(e);
        Logged?.Invoke(e);
    }

    // ---------------------------------------------------------------- drawing

    private void DrawRaw(Player p, int n)
    {
        for (int i = 0; i < n && p.Deck.Count > 0; i++)
        {
            var c = p.Deck[^1];
            p.Deck.RemoveAt(p.Deck.Count - 1);
            c.Zone = Zone.Hand;
            p.Hand.Add(c);
        }
    }

    internal void DrawCards(Player p, int n)
    {
        for (int i = 0; i < n && !IsOver; i++)
        {
            if (p.Deck.Count == 0)
            {
                AddLog(p.Index, $"{p.Name} has no cards left to draw!");
                EndGame(1 - p.Index, "decked");
                return;
            }
            var c = p.Deck[^1];
            p.Deck.RemoveAt(p.Deck.Count - 1);
            if (p.Hand.Count >= Player.MaxHand)
            {
                c.Zone = Zone.Graveyard; p.Graveyard.Add(c);
                AddLog(p.Index, $"{p.Name}'s hand is full; {c.Name} is discarded.");
            }
            else
            {
                c.Zone = Zone.Hand; p.Hand.Add(c);
            }
        }
    }

    // ---------------------------------------------------------------- game end

    internal void EndGame(int winner, string reason)
    {
        if (IsOver) return;
        Phase = Phase.GameOver;
        WinnerIndex = winner;
        IsDraw = winner < 0;
        EndReason = reason;
        AddLog(winner, winner < 0 ? $"The game is a draw ({reason})." : $"{Players[winner].Name} wins ({reason}).");
    }

    private void CheckHeroes()
    {
        if (IsOver) return;
        bool d0 = Players[0].Life <= 0, d1 = Players[1].Life <= 0;
        if (d0 && d1) EndGame(-1, "both heroes fell");
        else if (d0) EndGame(1, "life reached 0");
        else if (d1) EndGame(0, "life reached 0");
    }

    // ---------------------------------------------------------------- turn structure

    private void BeginGame()
    {
        ActiveIndex = FirstPlayer;
        TurnNumber = 0;
        BeginTurn();
    }

    private void BeginTurn()
    {
        TurnNumber++;
        if (TurnNumber > MaxTurns)
        {
            int l0 = Players[0].Life, l1 = Players[1].Life;
            EndGame(l0 == l1 ? -1 : (l0 > l1 ? 0 : 1), "turn limit");
            return;
        }
        var p = Active;
        p.AttachedThisTurn = false;
        p.CombatDone = false;
        foreach (var perm in p.Permanents)
        {
            perm.ActivatedThisTurn = false;
            if (perm.Frozen) perm.Frozen = false; else perm.Exhausted = false;
        }
        foreach (var s in p.Shards) s.ShardSpent = false;
        int locked = Math.Min(p.OverloadNext, p.Shards.Count);
        for (int i = 0; i < locked; i++) p.Shards[i].ShardSpent = true;
        p.OverloadNext = 0;
        p.TempShards = 0;

        AddLog(p.Index, $"— Turn {TurnNumber}: {p.Name} —");
        if (TurnNumber > 1) DrawCards(p, 1);
        if (IsOver) return;
        Phase = Phase.Main;
        Emit(Trigger.StartTurn, null, p);
        ResolveAll();
    }

    private ActionResult DoEndTurn()
    {
        if (Phase != Phase.Main) return ActionResult.Fail("Not in main phase");
        Emit(Trigger.EndTurn, null, Active);
        ResolveAll();
        if (IsOver) return ActionResult.Success;
        foreach (var pl in Players)
        {
            foreach (var c in pl.Creatures)
            {
                c.Damage = 0; c.TurnAtk = 0; c.TurnHp = 0; c.TurnKw = Keyword.None; c.RegrowUsed = false; c.DeathTouched = false; c.BarrierUsed = false;
            }
        }
        Active.TempShards = 0;
        ActiveIndex = 1 - ActiveIndex;
        BeginTurn();
        return ActionResult.Success;
    }

    // ---------------------------------------------------------------- action dispatch

    public ActionResult Apply(GameAction action)
    {
        if (IsOver) return ActionResult.Fail("Game is over");
        var r = action switch
        {
            MulliganAction a => DoMulligan(a),
            AttachShardAction a => DoAttach(a),
            PlayCardAction a => DoPlay(a),
            ActivateAction a => DoActivate(a),
            DeclareAttackersAction a => DoDeclareAttackers(a),
            CastReactionAction a => DoReaction(a),
            PassReactionAction => DoPassReaction(),
            DeclareBlocksAction a => DoDeclareBlocks(a),
            EndTurnAction => DoEndTurn(),
            _ => ActionResult.Fail("Unknown action"),
        };
        return r;
    }

    private ActionResult DoMulligan(MulliganAction a)
    {
        if (Phase != Phase.Mulligan) return ActionResult.Fail("Not in mulligan phase");
        var p = Players[_mulliganIdx];
        if (a.Redraw && !p.MulliganUsed)
        {
            p.MulliganUsed = true;
            foreach (var c in p.Hand) { c.Zone = Zone.Deck; p.Deck.Add(c); }
            p.Hand.Clear();
            Rng.Shuffle(p.Deck);
            DrawRaw(p, MulliganHand);
            AddLog(p.Index, $"{p.Name} takes a mulligan.");
        }
        else AddLog(p.Index, $"{p.Name} {Verb(p, "keep")}.");
        if (_mulliganIdx == FirstPlayer) _mulliganIdx = 1 - FirstPlayer;
        else BeginGame();
        return ActionResult.Success;
    }

    // ---------------------------------------------------------------- resources

    public int Attunement(Card c) => c.Def.Faction == Faction.Unbound ? 0 : (c.Def.Cost + 2) / 3;

    public bool IsAttuned(Player p, Card c)
    {
        int need = Attunement(c);
        return need == 0 || p.Shards.Count(s => s.Def.Faction == c.Def.Faction) >= need;
    }

    public bool CanAfford(Player p, Card c) => IsAttuned(p, c) && p.ReadyShards >= CostOf(p, c);

    internal void Pay(Player p, int n)
    {
        int t = Math.Min(p.TempShards, n);
        p.TempShards -= t; n -= t;
        foreach (var s in p.Shards)
        {
            if (n == 0) break;
            if (!s.ShardSpent) { s.ShardSpent = true; n--; }
        }
    }

    private ActionResult DoAttach(AttachShardAction a)
    {
        if (Phase != Phase.Main) return ActionResult.Fail("Not in main phase");
        var p = Active;
        if (p.AttachedThisTurn) return ActionResult.Fail("Already attached a shard this turn");
        if (p.Shards.Count >= Player.MaxShards) return ActionResult.Fail("Shard limit reached");
        var c = p.Hand.FirstOrDefault(x => x.Id == a.CardId);
        if (c is null) return ActionResult.Fail("Card not in hand");
        p.Hand.Remove(c);
        c.Zone = Zone.Shard;
        c.ShardSpent = false;
        p.Shards.Add(c);
        p.AttachedThisTurn = true;
        AddLog(p.Index, $"{p.Name} {Verb(p, "attach")} a card as a {c.Def.Faction.Title()} shard.");
        Emit(Trigger.Resonate, null, p);
        ResolveAll();
        return ActionResult.Success;
    }
}
