using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The Magic Mirror takes Link to the Dark World too, from everywhere outdoors. That can be on heights no way of the
/// game's leads to, and some of them go on to the edge of the world: there it stops him, for the game knows nothing beyond.
/// </summary>
internal sealed class MirrorBothWays(Treasury treasury, Gates gates)
{
    // Where Link is stopped: far enough from where the game would look for the next area (4 pixels from the top, 6 from the
    // left, 28 and 24 from the other two), and nearer to the edge than any way of the game's comes.
    private const int Left = 18, Right = 0xFD8, Top = 16, Bottom = 0xFD0;
    private const int EndOfLostWoods = 0x400;                       // (the Master Sword's grove is north of them)

    private const byte CrossingWorlds = 35, LinkCrosses = 20;       // (the game's step outdoors, and what Link does in it)
    private const int Kiki = 10;                                    // (who follows Link: he won't go there, and says so)

    /// <summary>The mirror held up in the Light World, where the game has it do nothing (the grove, Zora's waterfall and the place under the bridge have no Dark World).</summary>
    public bool Using()
    {
        var memory = Game.Memory;
        if (treasury[Treasure.Mirror] == 0 || memory.follower_indicator == Kiki || Game.World.Module != GameModule.Overworld || Game.World.IsDarkWorld ||
            Game.World.ModWorld != null || memory.is_standing_in_doorway != 0) return false;
        if (gates.TellsDarkWorldShut()) return true;
        // as the game does from the Dark World
        memory.last_light_vs_dark_world = 0;
        memory.submodule_index = CrossingWorlds;
        memory.subsubmodule_index = 0;
        memory.link_need_for_pullforrupees_sprite = 0;
        memory.link_triggered_by_whirlpool_sprite = 1;
        (memory.link_actual_vel_x, memory.link_actual_vel_y) = (0, 0);
        memory.link_player_handler_state = LinkCrosses;
        return true;
    }

    /// <summary>Link does not walk off the world.</summary>
    public void FrameStarting()
    {
        if (treasury[Treasure.Mirror] == 0 || Game.World.Module != GameModule.Overworld || !Game.World.IsPlaying || Game.World.ModWorld != null) return;
        var link = Game.Link;
        if (link.X < Left) link.X = Left;
        if (link.X > Right) link.X = Right;
        if (link.Y < Top && link.X >= EndOfLostWoods) link.Y = Top;
        if (link.Y > Bottom) link.Y = Bottom;
    }
}
