using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// What the story lets Link do, now that he has everything from the start: the rainy night stays as it was, and the end
/// still asks for the pendants, the Master Sword, Agahnim's defeat and the crystals.
/// </summary>
internal sealed class Gates(Adventure adventure, ModSettings settings)
{
    private const string DarkWorldSetting = "DarkWorldOpen";
    private const ushort OnPortal = 0x10;    // (Link's tiles: a corner of him is on a warp tile)

    private GameFaults _corrected;    // the game's own ways that the mod changes now
    private bool _told;    // he stands on the portal still, and knows why nothing happens

    /// <summary>The Dark World is open as soon as Zelda is safe; else once Agahnim is beaten.</summary>
    public bool IsDarkWorldEarly
    {
        get => settings.Get(DarkWorldSetting, true);
        set => settings.Set(DarkWorldSetting, value);
    }

    private bool IsDarkWorldShut => adventure.IsPlus &&
        Game.Story.Progress < (IsDarkWorldEarly ? StoryProgress.ZeldaRescued : StoryProgress.AgahnimBeaten);

    public void SetRules()
    {
        // his sword and shield work before the uncle gives him his
        Game.Story.SetRule(StoryRule.Equipment, () => adventure.IsPlus || Game.Story.OriginalRuleHolds(StoryRule.Equipment));
        // and what he does before that is saved (in a new game the file is as it was, until then)
        Game.Story.SetRule(StoryRule.SaveOnDeath, () => adventure.IsPlus || Game.Story.OriginalRuleHolds(StoryRule.SaveOnDeath));
        Game.Story.SetRule(StoryRule.GanonsTower, () => Game.Story.OriginalRuleHolds(StoryRule.GanonsTower) &&
            (!adventure.IsPlus || Game.Story.Progress >= StoryProgress.AgahnimBeaten));
    }

    // (another mod's choice is left as it is)
    private void Correct(GameFaults fault, bool isCorrected)
    {
        var rules = Game.Rules.World;
        if (isCorrected && (rules.Corrected & fault) == 0)
        {
            rules.Corrected |= fault;
            _corrected |= fault;
        }
        else if (!isCorrected && (_corrected & fault) != 0)
        {
            rules.Corrected &= ~fault;
            _corrected &= ~fault;
        }
    }

    /// <summary>Before a frame.</summary>
    public void FrameStarting()
    {
        Correct(GameFaults.MothulaFearsGoldenSword, adventure.IsPlus);
        // Zelda is not in her cell, and the priest lies dying, once Link has the Master Sword: not before he draws it again
        Correct(GameFaults.MasterSwordEndsEscape, adventure.IsPlus && !adventure.HasDrawnMasterSword);
        ShutPortals();
    }

    // The portals to a Dark World that is shut do nothing, as after a portal has just been taken.
    private void ShutPortals()
    {
        if (!IsDarkWorldShut || Game.World.IsIndoors || Game.World.IsDarkWorld) return;
        Game.Memory.link_triggered_by_whirlpool_sprite = 1;
        bool on = (Game.Memory.tiledetect_thick_grass & OnPortal) != 0;
        if (on && !_told && Game.World.IsPlaying) TellsDarkWorldShut();
        _told = on;
    }

    /// <summary>Link would go to the Dark World and cannot yet: he is told why.</summary>
    public bool TellsDarkWorldShut()
    {
        if (!IsDarkWorldShut) return false;
        Words.Say(Game.Story.Progress < StoryProgress.ZeldaRescued
            ? "The Dark World is out of reach. Zelda needs you first!"
            : "The Dark World stays shut as long as Agahnim is in his tower.");
        return true;
    }

    /// <summary>The bird does not fly through the rainy night.</summary>
    public bool UsingFlute()
    {
        if (!adventure.IsPlus || Game.World.IsIndoors || Game.Story.Progress >= StoryProgress.ZeldaRescued) return false;
        Words.Say("No bird flies in this storm. Zelda is waiting in the castle!");
        return true;
    }
}
