using Triforge.Api;

namespace NewGamePlus;

/// <summary>Opening a finished game file: begin again, or go on with the finished adventure. And the mod's page in the options.</summary>
internal sealed class Crossroads(Adventure adventure, Gates gates, ModFileData file, ModSettings settings)
{
    private const string Returning = "ReturnFile";    // the game file to put its finished adventure back in, once it is opened

    private bool IsPlaying => file.File > 0;

    public void FileOpened()
    {
        if (Game.Replay.IsRewinding) return;
        if (settings.Get(Returning, 0) == file.File)
        {
            settings.Remove(Returning);
            if (adventure.HasLast) adventure.GoBack();
        }
        if (!adventure.IsFinished || Adventure.IsRandomized) return;
        string next = Adventure.NameOf(adventure.Plus + 1);
        Game.Ui.Screens.Open(new ModMenu(next, "Ganon is beaten, and Hyrule is at peace. Or is it?")
            .Text(adventure.IsPlus
                ? "Zelda is safe in the sanctuary, and Agahnim is in his tower once more. You keep everything you carry now. " +
                  "Hyrule's enemies are stronger again, and every upgrade you missed still waits for you."
                : "Wake up once more in Link's bed on that rainy night, with everything you carry now. " +
                  "Hyrule has changed: its enemies are stronger, and so are the treasures that wait for you.")
            .Button("Go on with this adventure", () => Game.Ui.CloseMenus(), "Everything stays as it is. You will be asked again the next time you open this file.")
            .Button($"Begin {next}", () => { adventure.BeginNext(); Game.Ui.CloseMenus(); },
                "Items, hearts, rupees and bottles come with you. The story, the dungeons and the chests start anew in this same file, and nothing is written before you save. " +
                "To keep the finished file beside it, copy it first with the file select's own Copy Player."));
    }

    /// <summary>The mod's page in the options.</summary>
    public ModMenu Page() => new ModMenu("New Game +", "After Ganon, everything begins again.")
        .Text(() => !IsPlaying ? "No game file is open."
            : adventure.IsPlus ? $"This file is in {adventure.Name}."
            : adventure.IsFinished ? "Ganon is beaten in this file. Open it again to begin New Game +."
            : "This file is in its first adventure. Beat Ganon to begin New Game +.")
        .Toggle("Early Dark World", () => gates.IsDarkWorldEarly, on => gates.IsDarkWorldEarly = on,
            "On: in New Game + the portals to the Dark World work as soon as Zelda is safe. Off: they wait until Agahnim is beaten, as the story has it.")
        .Toggle("Go back to the finished adventure", () => settings.Get(Returning, 0) is > 0 and var number && number == file.File,
            on => settings.Set(Returning, on ? file.File : 0),
            "The next time you open this file, it is as it was before this New Game + began. This New Game + is lost once you save there.",
            () => IsPlaying && adventure.HasLast);
}
