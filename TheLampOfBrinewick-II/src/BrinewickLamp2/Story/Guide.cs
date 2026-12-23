using BrinewickLamp2.Engine;

namespace BrinewickLamp2.Story;

/// <summary>Hints, the journal and the "are you ready for tonight?" check, all derived from story flags.</summary>
public static class Guide
{
    /// <summary>Describes the first thing Wren still lacks for the night's work, or null when she has everything.</summary>
    public static string? MissingForNight(World w)
    {
        if (!w.Flag("dinghy_ready")) return "Bram's dinghy still needs a pair of oars (Mrs Dibble) and a bung (Maud).";
        if (!w.Has("prism")) return "The Old Light needs a prism. The cave at the cove has crates of Crake's glass at low water; take a lit lantern.";
        if (!w.Has("clapper")) return "The bell needs its clapper. Mrs Dibble will hand it over once you show her proof against Crake.";
        if (!w.Has("rope")) return "You'll want strong rope to hang and ring the bell. There's mooring rope on the pier.";
        if (!w.Has("bucket") && !w.Has("bucket_full")) return "A bucket will put out the false lamp. There's one in the tool shed on the hill.";
        if (!w.Has("card")) return "You can't signal a ship without the code. Old Marrow on Seal Rocks was a signalman.";
        if (!w.Has("sleepy")) return "Jory Mulch guards the door of the Old Light. A hot supper with something extra in it would settle him: Maud's chowder, and her cough cure.";
        return null;
    }

    /// <summary>A nudge toward the next step.</summary>
    public static string Hint(World w)
    {
        if (w.Phase == 2) return NightHint(w);
        if (!w.Flag("got_spyglass")) return "Tamsin left her old spyglass on its stand in the lamp room. Take it, and look through the window.";
        if (!w.Flag("saw_point")) return "Use the spyglass on the window in the lamp room, or on the distant point from the hill.";
        if (w.Phase == 0)
        {
            if (!w.Flag("crake_met")) return "Go down to the harbor and talk to people: Bram, Pip, and the man in the black coat.";
            if (!w.Flag("got_roomkey"))
                return w.Has("hook") ? "Pip's kite is snagged on the tavern sign. Use the boat hook on the kite." : "Pip's kite is stuck up on the tavern sign. There's a long boat hook leaning against the chandlery wall.";
            if (!w.Flag("crake_room_open")) return "Pip's key opens Room 2. Use it on the stairs in the Drowned Bell.";
            if (!w.Flag("blotter_taken") || !w.Flag("mirror_taken")) return "In Crake's room: take the blotter from the desk and the shaving mirror.";
            return "Blotting paper reads backwards. Click the mirror in your inventory, then the blotter.";
        }
        // afternoon, low tide
        if (!w.Flag("dibble_shown")) return "Take the blotter to Mrs Dibble at the chandlery. She's waited twenty years for proof about her husband's bell.";
        if (!w.Flag("prism_got"))
        {
            if (!w.Flag("shed_open") && !w.Has("lantern") && !w.Has("lantern_full") && !w.Has("lantern_lit"))
                return w.Flag("goat_moved") ? "Open the shed on the hill: there's a storm lantern in it." : "On the hill, Biscuit the goat sleeps across the shed door. Rhubarb from the garden would move her.";
            if (w.Has("lantern")) return "Fill the lantern from the oil cask in the keeper's room (use the lantern on the cask).";
            if (w.Has("lantern_full")) return "Light the full lantern with Tamsin's tinderbox: click one in your inventory, then the other.";
            return "The cove cave is open at low tide. With a lit lantern, find the crate of glass and pry it open with the boat hook.";
        }
        if (!w.Flag("dinghy_ready"))
        {
            if (!w.Flag("dinghy_trouble")) return "Ask Bram about borrowing his dinghy.";
            return "Bram's dinghy needs oars (from Mrs Dibble) and a bung (ask Maud for a cork). Use each on the dinghy.";
        }
        if (!w.Flag("seal_fed") && !w.Flag("morse_learned"))
            return w.Has("fish") ? "Row to Seal Rocks and give the seal a sardine." : "Old Marrow on Seal Rocks can teach you to signal. A seal guards the landing: Bram has sardines for the right customer.";
        if (!w.Flag("morse_learned")) return "Talk to Old Marrow about teaching you to signal.";
        var missing = MissingForNight(w);
        if (missing is not null) return missing;
        return "You've everything. Tell Tamsin you're ready to go tonight.";
    }

    private static string NightHint(World w)
    {
        if (w.Flag("finale_done")) return "It's over. Take a breath.";
        if (w.Room.Id is "harbor") return "Use Bram's dinghy, then row to Gannet Point.";
        if (w.Room.Id is "chart") return "Row to Gannet Point. Not to the reef, not to the rocks.";
        if (!w.Flag("jory_asleep")) return "Give Jory the doctored chowder. Then open the door.";
        if (!w.Flag("oil_taken")) return "In the Old Light's ground floor, take a flask of oil from the barrel.";
        if (!w.Flag("false_out")) return w.Has("bucket_full") ? "Up in the lantern room, use the bucket of seawater on the false lamp." : "Fill the bucket from the sea outside, then put out the false lamp with it.";
        if (!w.Flag("wick_taken")) return "Take the wick from the false lamp.";
        if (!w.Flag("prism_set")) return "Use the prism on the empty lens frame.";
        if (!w.Flag("lamp2_oiled")) return "Use the oil on the old lamp.";
        if (!w.Flag("lamp2_wicked")) return "Use the wick on the old lamp.";
        if (!w.Flag("lamp2_lit")) return "Use the tinderbox on the old lamp.";
        if (!w.Flag("bell_clapper")) return "Use the clapper on the great bell.";
        if (!w.Flag("bell_rope")) return "Use the rope on the great bell.";
        if (!w.Flag("bell_rung")) return "Use the bell, to ring it.";
        return "Pull the shutter lever and flash Marrow's signal: long, short, long.";
    }

    /// <summary>The journal: tasks of the current act, ticked off as they're done.</summary>
    public static string[] Journal(World w)
    {
        var tasks = new List<(bool Done, string Text)>();
        string title;
        switch (w.Phase)
        {
            case 0:
                title = "ACT I: A FALSE LIGHT. Someone set a false light off Gannet Point and the Gannet struck the reef. Find who.";
                tasks.Add((w.Flag("saw_point"), "Look at Gannet Point through the spyglass"));
                tasks.Add((w.Flag("crake_met"), "Talk to Mr Crake at the harbor"));
                tasks.Add((w.Flag("kite_free"), "Help Pip with her kite"));
                tasks.Add((w.Flag("crake_room_open"), "Get into Crake's room above the tavern"));
                tasks.Add((w.Flag("blotter_taken"), "Take the blotter from his desk"));
                tasks.Add((w.Flag("ledger_read"), "Read it backwards, with a mirror"));
                break;
            case 1:
                title = "ACT II: LOW WATER. Crake is a wrecker. Gather what you need to put out his light and light the old one.";
                tasks.Add((w.Flag("dibble_shown"), "Show Mrs Dibble the blotter (oars, clapper)"));
                tasks.Add((w.Flag("prism_got"), "Get the lens prism from the cave"));
                tasks.Add((w.Flag("dinghy_ready"), "Make Bram's dinghy seaworthy (oars, bung)"));
                tasks.Add((w.Flag("morse_learned"), "Learn the signal from Old Marrow"));
                tasks.Add((w.Has("rope") || w.Flag("bell_rope"), "Get the mooring rope"));
                tasks.Add((w.Has("bucket") || w.Has("bucket_full") || w.Flag("false_out"), "Fetch a bucket from the shed"));
                tasks.Add((w.Has("sleepy") || w.Flag("jory_asleep"), "Make a supper to settle Jory"));
                tasks.Add((Guide.MissingForNight(w) is null, "Tell Tamsin you're ready"));
                break;
            default:
                title = "ACT III: THE WRECKER'S TIDE. The Mary Alder is coming. Light the Old Light before she reaches the reef.";
                tasks.Add((w.Flag("jory_asleep"), "Get past Jory"));
                tasks.Add((w.Flag("oil_taken"), "Take lamp oil from the barrel"));
                tasks.Add((w.Flag("false_out"), "Put out the false lamp"));
                tasks.Add((w.Flag("prism_set"), "Fit the prism"));
                tasks.Add((w.Flag("lamp2_lit"), "Oil, wick and light the old lamp"));
                tasks.Add((w.Flag("bell_rung"), "Hang and ring the bell"));
                tasks.Add((w.Flag("morse_done"), "Signal the Mary Alder"));
                break;
        }
        var lines = new List<string> { $"JOURNAL (score {w.Score} of {World.MaxScore}). {title}" };
        var chunk = new List<string>();
        foreach (var (done, text) in tasks)
        {
            chunk.Add((done ? "[x] " : "[ ] ") + text);
            if (chunk.Count == 4) { lines.Add(string.Join("\n", chunk)); chunk.Clear(); }
        }
        if (chunk.Count > 0) lines.Add(string.Join("\n", chunk));
        return [.. lines];
    }
}
