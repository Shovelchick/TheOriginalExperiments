namespace GloomAndGlitter2.Dialog;

/// <summary>One line of dialogue. <see cref="Face"/> selects a Lux portrait expression.</summary>
public sealed record DialogLine(string Speaker, string Text, string Face = "talk");

/// <summary>
/// Every conversation in the game. The villains are deadly serious about neutral tones.
/// Lux Valentine is deadly serious about nothing.
/// </summary>
public static class DialogScripts
{
    private static DialogLine L(string text, string face = "talk") => new("lux", text, face);
    private static DialogLine V(string who, string text) => new(who, text);

    public static readonly DialogLine[] Intro =
    [
        new("narrator", "Dawn returned to the valley in every colour at once. It lasted exactly one season."),
        new("narrator", "Then the Beige Baroness arrived, with a swatch book and a terrible calm. One by one, the colours went out."),
        L("I leave for ONE brunch tour. One. And I come home to... greige?", "shock"),
        L("The Count texted me a single word. 'Taupe.' Babe. That's a cry for help.", "talk"),
        L("Fine. Sequins on. Ribbon out. Let's go get our colour back.", "wink"),
        new("narrator", "Jump again in midair to double jump. Keep hitting without getting hurt to build your combo."),
    ];

    public static readonly DialogLine[] Ending =
    [
        new("narrator", "The Baroness's swatch book bursts open, and four hundred stolen colours come flooding home."),
        V("baroness", "...It is so loud. Why is it so loud? Why does it feel so... nice?"),
        L("That's called joy, hon. It's a lot the first time.", "smile"),
        V("baroness", "I only wanted everything to match. Nothing can hurt you if nothing stands out."),
        L("Oh, sweetie. I stood out my whole life. It hurt sometimes. Still the best thing I ever did.", "talk"),
        V("baroness", "Could I... try a colour? A small one?"),
        L("We're starting you on coral. Then we're going to brunch.", "wink"),
        new("narrator", "The Count saved them both a seat. The Baroness wore coral. Everybody cried, including the gargoyles."),
        new("narrator", "THE END. Thank you for playing Gloom & Glitter II."),
    ];

    public const string EnragedLine = "ENOUGH. You will be NEUTRAL. You will be TASTEFUL. You will MATCH.";

    public static readonly DialogLine[] Shop =
    [
        V("hemlock", "Hmph. You again. Do you know what you did to my crypt last time? There is still glitter in the soup."),
        L("Love you too, Hemlock. Heard business is slow.", "wink"),
        V("hemlock", "All anyone wants now is oatmeal cardigans. I would rather sell to YOU. ...What are you buying."),
    ];

    public static readonly Dictionary<string, (DialogLine[] Intro, DialogLine[] Defeat)> Bosses = new()
    {
        ["swatch"] = (
        [
            V("swatch", "HALT. I am Sir Swatch. I have catalogued fifty shades of beige, and you are none of them."),
            L("Fifty? Name three.", "talk"),
            V("swatch", "Sand. Biscuit. ...Sand again."),
            L("Oh, this is going to be so quick.", "wink"),
        ],
        [
            V("swatch", "Ecru... I see the light... it is ecru..."),
            L("Rest now, king of the paint aisle.", "smile"),
        ]),
        ["eggshell"] = (
        [
            V("eggshell", "Sister. Brother. Whatever you are. Have you considered... toning it down?"),
            L("Constantly. I considered it and said no.", "wink"),
            V("eggshell", "Then I shall sermon you. For three hours. About linen."),
        ],
        [
            V("eggshell", "My sermon... my beautiful beige sermon..."),
            L("Is that a Strut Sigil in your vestments? Reverend. You've been holding out.", "shock"),
            new("narrator", "Press Dash to Strut through Mourning Veils. One in the Foyer leads to the Necropolis."),
        ]),
        ["bouncer"] = (
        [
            V("bouncer", "Name."),
            L("Lux Valentine. Plus glitter.", "smile"),
            V("bouncer", "Not on the list. The list is beige people only."),
            L("Then I'm about to commit a very fashionable act of trespassing.", "wink"),
        ],
        [
            V("bouncer", "...Go on in. Enjoy your night."),
            L("See? Was that so hard? Hydrate, big guy.", "smile"),
        ]),
        ["dirge"] = (
        [
            V("dirge", "This next one goes out to everyone who has ever cried in a coat closet."),
            L("Girl, that's all of us. Play something with a beat.", "talk"),
            V("dirge", "I ONLY. PLAY. BALLADS."),
        ],
        [
            V("dirge", "Was that... a four-on-the-floor? In my booth?"),
            L("You're welcome. I'm borrowing the bomb and the mic.", "wink"),
            new("narrator", "Press Bomb to crack weakened walls. The Foyer has one waiting."),
        ]),
        ["chrome"] = (
        [
            V("chrome", "GRRRRRRR."),
            L("Who's a shiny boy? Who's a reflective little nightmare?", "smile"),
            V("chrome", "GRRRR... (tail thumps once) ...GRRRRRR."),
        ],
        [
            V("chrome", "Awoo."),
            L("Good boy. Go lie down on something sparkly.", "smile"),
        ]),
        ["tidepool"] = (
        [
            V("tidepool", "The party ended, child. The water rose. I have been stacking chairs for a hundred years."),
            L("Nobody told you that you could stop?", "talk"),
            V("tidepool", "Stop? And let someone dance on my FLOOR?"),
            L("Honey, I'm going to dance THROUGH it.", "wink"),
        ],
        [
            V("tidepool", "You may have it... the last dance move... the Death Drop..."),
            L("I'm gonna cry. I'm gonna cry and then I'm gonna drop.", "shock"),
            new("narrator", "Hold Down and press Attack in midair to Death Drop. The Foyer's cracked dance floor is calling."),
        ]),
        ["critic"] = (
        [
            V("critic", "I have seen your work. Derivative. Loud. Two stars."),
            L("Two whole stars? From you? I'm framing that.", "wink"),
            V("critic", "Draw your weapon, amateur."),
        ],
        [
            V("critic", "Fine... three stars... 'surprisingly moving'..."),
            L("Put it on the poster.", "smile"),
        ]),
        ["beigelux"] = (
        [
            V("beigelux", "Hi. I'm you, if you had listened. Sensible shoes. A job in accounts. Nobody stares."),
            L("...Do they see you, though?", "shock"),
            V("beigelux", "Nobody stares."),
            L("That's not what I asked, babe. Come here. Let me fix you.", "talk"),
        ],
        [
            V("beigelux", "I kept my head down so long... I forgot what colour I was."),
            L("All of them. You were always all of them.", "smile"),
        ]),
        ["chancellor"] = (
        [
            V("chancellor", "By order of the Ministry of Good Taste, your sequins are hereby impounded."),
            L("You can pry them off my cold, fabulous body.", "talk"),
            V("chancellor", "That was rather the plan."),
        ],
        [
            V("chancellor", "Appalling... I rather liked... the last bit..."),
            L("Everyone does. Now where's your boss?", "wink"),
        ]),
        ["baroness"] = (
        [
            V("baroness", "Lux Valentine. Sit. Have some plain yoghurt. Let us discuss your volume."),
            L("My volume is the only thing in this room with any.", "talk"),
            V("baroness", "Colour is an argument. Beige is peace. I will give this valley peace."),
            L("That's not peace, that's a waiting room. Curtain's up, Baroness.", "wink"),
        ],
        [
            V("baroness", "My swatches... all my swatches..."),
            L("Shh. Let it happen. Let it happen in magenta.", "smile"),
        ]),
    };
}
