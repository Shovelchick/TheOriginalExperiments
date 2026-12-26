using Aetherfall.Client.Gfx;
using Aetherfall.Client.Ui;
using CardGame.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Aetherfall.Client.Screens;

public sealed class HowToPlayScreen : Screen
{
    private readonly Button _back;

    public HowToPlayScreen(App app) : base(app) { _back = new Button(new Rectangle(12, App.VH - 68, 134, 48), "Back"); }

    private const string Rules =
        "GOAL\nReduce the enemy hero from 20 life to 0. You also lose if you must draw from an empty deck.\n\n" +
        "YOUR TURN\n1. Untap everything and draw a card.\n2. Attach ONE card from hand face-down as a shard (right-click it, or drag it onto your shard area). Shards are your resource; each shard remembers its card's faction.\n3. Spend shards to play cards. A card costing N needs N ready shards, plus 1 shard of its own faction for each 3 cost (Unbound cards need none).\n4. Attack with ready creatures (click them, then Attack). Creatures that arrived this turn are summoning sick unless they have Swift.\n5. End the turn. Damage on creatures heals at end of turn.\n\n" +
        "COMBAT\nThe defender may cast Reactions, then assigns blockers (any number of blockers per attacker; each creature blocks once). Quick creatures strike first, Fury strikes twice, Pierce tramples, Venom destroys, Lifebond heals, Plated shrugs off 1 damage, Barrier stops the first damage each turn.\n\n" +
        "RESONATE\nNew in this sequel: abilities marked Resonate trigger every time their controller attaches a shard.\n\n" +
        "CARD TYPES\nCreature - fights. Champion - a mighty creature; you may control only one. Spell - one-shot effect. Reaction - cast when you are attacked. Relic - lasting item (up to 4). Location - lasting place (only 1).\n\n" +
        "FACTIONS\nCinderborn (burn, speed)  Tidecallers (bounce, freeze, draw)  Thornwild (ramp, giants)  Gravesong (drain, death, graveyard)  Sunforged (heal, go wide, auras)  Riftborn (swarms, resonance, stolen minds)  Unbound (neutral).\n\n" +
        "DECKS\n40 cards, at most 3 copies of a card. Opening hand 5 cards, with one mulligan (redraw 4).\n\n" +
        "CONTROLS\nLeft-click: play a card / select attacker / choose target.  Right-click: attach shard (hand), use ability (board), cancel.  Drag cards from hand to the board.  Hover any card to zoom.  Space: end turn.  F10: switch Fancy / Procedural.  M: mute.";

    public override void Update(float dt, InputState input)
    {
        Backdrop.Update(dt);
        if (_back.Update(input) || input.KeyPressed(Keys.Escape)) App.Go(new MainMenuScreen(App));
    }

    public override void Draw(Gx d)
    {
        var panel = new Rectangle(160, 14, 1280, 872);
        if (d.IsFancy)
        {
            d.Fancy.Backdrop();
            d.Fancy.Panel(panel, FancyVisual.Brass);
        }
        else
        {
            Backdrop.Paint(d, 0.8f);
            d.Panel(panel, new Color(18, 18, 32, 235), new Color(120, 100, 200), 6);
        }
        d.TextC("HOW TO PLAY", new Rectangle(160, 28, 1280, 40), Gx.Gold, 4, shadow: true);
        d.Font.DrawWrapped(d.Sb, Rules, new Rectangle(200, 80, 1200, 796), Gx.Ink, 2);
        _back.Draw(d);
    }
}
