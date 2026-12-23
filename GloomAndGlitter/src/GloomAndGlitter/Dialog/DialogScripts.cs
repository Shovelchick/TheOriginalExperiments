namespace GloomAndGlitter.Dialog;

/// <summary>One line of dialogue. <see cref="Face"/> selects a Lux portrait expression.</summary>
public sealed record DialogLine(string Speaker, string Text, string Face = "talk");

/// <summary>
/// Every conversation in the game. The villains are gothic and deadly serious.
/// Lux Valentine is neither of those things.
/// </summary>
public static class DialogScripts
{
    private static DialogLine L(string text, string face = "talk") => new("lux", text, face);
    private static DialogLine V(string who, string text) => new(who, text);

    public static readonly DialogLine[] Intro =
    [
        new("narrator", "Long ago, Count Vauclair drew a veil of eternal night over the valley. The candles still burn, but nothing has been joyful in four hundred years."),
        new("narrator", "Tonight, the great doors of the Ashen Cathedral creak open."),
        L("Okay. Okay okay okay. Who decorated in here? Because it is giving... mausoleum. And not in a chic way.", "shock"),
        L("Eternal night? Babe, I have done eternal nights. They're called Pride weekends.", "wink"),
        L("Let's go find this Count and teach him about colour theory.", "smile"),
        new("narrator", "Press Jump again in midair to double jump."),
    ];

    public static readonly DialogLine[] Ending =
    [
        new("narrator", "The veil of night tears like old lace. For the first time in four centuries, dawn spills across the valley... in every colour at once."),
        L("See? That wasn't so hard. A little light, a little glitter, a little emotional honesty.", "smile"),
        new("vauclair", "...The sun does not burn. Why does the sun not burn?"),
        L("Because I put SPF in the glitter, darling. I'm not a monster.", "wink"),
        new("vauclair", "Four hundred years alone in the dark. And you... you would have me walk in the day?"),
        L("Walk? Honey, we're going to brunch. Bring the cape. Lose the attitude. Keep the cheekbones.", "talk"),
        new("narrator", "And so the Count of Eternal Night went to his first brunch. He ordered a Bloody Mary. Nobody was surprised."),
        new("narrator", "THE END... of the gloom. Thank you for playing Gloom & Glitter!"),
    ];

    public static readonly DialogLine[] Shop =
    [
        new("hemlock", "Hmph. A customer. In MY crypt. Dressed like THAT."),
        L("Like a dream? Like a vision? Like the main character?", "wink"),
        new("hemlock", "Like a stained glass window fell on a parrot. ...What are you buying."),
    ];

    public static readonly Dictionary<string, (DialogLine[] Intro, DialogLine[] Defeat)> Bosses = new()
    {
        ["vesper"] = (
        [
            V("vesper", "For six hundred years I have watched over this bell tower. No living thing has climbed its stair."),
            L("Love the commitment. Hate the bird droppings.", "talk"),
            V("vesper", "Stone does not tire. Stone does not falter. Stone does not laugh."),
            L("Well, stone hasn't seen my death drop yet. Let's dance, gorgeous.", "wink"),
        ],
        [
            V("vesper", "Crumbling... I am... crumbling..."),
            L("Shh, shh. It's not crumbling, it's a rustic finish. Very in right now.", "smile"),
        ]),
        ["morrowgrave"] = (
        [
            V("morrowgrave", "Halt, harlequin. You tread upon consecrated ash. The relics of Saint Morrow are not for your painted hands."),
            L("Painted? These nails are hand-crafted, thank you. Who's Saint Morrow?", "talk"),
            V("morrowgrave", "The first to kneel to the Count. The first to swear the light away. I have kept his vigil for three hundred winters."),
            L("Three hundred winters in one cassock? Okay, I'm not judging, but I am a LITTLE bit judging.", "shock"),
            V("morrowgrave", "Then let the censer swing and the hymn be your requiem."),
            L("Ooh, a requiem. Is it danceable?", "wink"),
        ],
        [
            V("morrowgrave", "The light... it is warm. I had forgotten that it was warm."),
            L("It's okay to like it, babe. Nobody here is going to tell the Count.", "smile"),
            V("morrowgrave", "Take the Sigil of Saint Morrow. He leapt toward heaven once. Perhaps you will reach it."),
            new("narrator", "Lux received the Sashay Sigil."),
            L("A patron saint of the double jump? Oh, I am going to be UNBEARABLE.", "wink"),
        ]),
        ["warden"] = (
        [
            V("warden", "None shall pass the Drowned Crypt. The dead sleep here, and they will not be woken by... whatever you are."),
            L("I'm a vampire hunter, a fashion icon and a Scorpio. Any questions?", "talk"),
            V("warden", "Only one. Where shall I bury you?"),
            L("Somewhere with good lighting, please.", "smile"),
        ],
        [
            V("warden", "My lantern... gutters. Go then. The deeper dark awaits."),
            L("Rest up, big guy. Maybe try a bone broth.", "wink"),
        ]),
        ["marrow"] = (
        [
            V("marrow", "Little spark. Do you hear them? The bones in these walls. Ten thousand children of mine, and every one of them silent."),
            L("Okay, that's dark. Like, actually dark. Are you doing okay?", "shock"),
            V("marrow", "I am the Mother of the Ossuary. I gather what the world discards. I will gather you, too."),
            L("Mama, I have been discarded by better. Let's do this.", "talk"),
        ],
        [
            V("marrow", "So bright... you shine like the candles at a christening. I remember christenings."),
            V("marrow", "Take my swiftness, child. Run from this place. Run so fast that nothing can hold you."),
            new("narrator", "Lux learned the STRUT DASH! Press Dash to phase forward. You can strut through Mourning Veils."),
            L("Through walls? On a runway? Mother, you've given me everything.", "wink"),
        ]),
        ["blackfang"] = (
        [
            V("blackfang", "*a low growl rolls across the graves like distant thunder*"),
            L("Who's a big scary boy? Who's a big scary boy with SO much fur?", "smile"),
            V("blackfang", "*the hound's eyes ignite like coals*"),
            L("Okay! Not a petting situation. Noted.", "shock"),
        ],
        [
            V("blackfang", "*the great hound whimpers and lies down among the graves*"),
            L("Aw. Good boy. Such a good boy. You just needed a little walkies.", "smile"),
        ]),
        ["selenne"] = (
        [
            V("selenne", "Every night, the moon rises over Thornwood, and every night I wait for the one who will never return."),
            L("Oh no. Oh, sweetie. Was it a man?", "talk"),
            V("selenne", "I was promised to the Count of Eternal Night. He gave me the moon and then he forgot my name."),
            L("Girl. GIRL. He gave you the MOON and then ghosted you? I'm so sorry. I'm also going to have to fight you.", "shock"),
            V("selenne", "Then let the moonlight cut you, as it cut me."),
        ],
        [
            V("selenne", "You fight like someone who has been left behind before."),
            L("Everybody has, babe. The trick is you dress up and you go out anyway.", "smile"),
            V("selenne", "Take these. They were meant to shatter his door. Perhaps you will finish what I could not."),
            new("narrator", "Lux obtained the GLITTER GRENADE POUCH! Press Special to throw a Glitter Bomb and shatter cracked walls."),
            L("Weaponised glitter. This is the best night of my life.", "wink"),
        ]),
        ["hollowmere"] = (
        [
            V("hollowmere", "I was the Count's first knight and I am his last. My body was buried two centuries ago. My oath was not."),
            L("Okay, Sir Hollowmere, that's loyalty. That's also kind of a red flag.", "talk"),
            V("hollowmere", "My blade has never known defeat."),
            L("Then today's a big day for both of us. I've never lost a dance-off.", "wink"),
        ],
        [
            V("hollowmere", "My oath... is fulfilled. I can finally rest."),
            L("Go on, then. Take the helmet off. Feel the breeze. You've earned it.", "smile"),
        ]),
        ["vauclair"] = (
        [
            V("vauclair", "So. The rainbow arrives at last, and stains my floors with colour."),
            L("Count Vauclair! FINALLY. We need to talk about your drapes.", "talk"),
            V("vauclair", "For four hundred years I have kept the dark. Do you know why? Because in the dark, nobody can see that you are alone."),
            L("...Oh. Oh, honey.", "shock"),
            V("vauclair", "I do not want your pity. I want your silence. Kneel, and become part of the night."),
            L("I don't kneel, babe. I VOGUE. And by the end of this, you're gonna see the light. Literally.", "wink"),
        ],
        [
            V("vauclair", "Impossible... the night... is breaking..."),
            L("It's not breaking, darling. It's coming out. Happens to the best of us.", "smile"),
        ]),
    };

    public const string EnragedLine = "ENOUGH. Behold the true face of the night!";
}
