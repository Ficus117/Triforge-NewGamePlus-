using Triforge.Api;

namespace NewGamePlus;

/// <summary>The Magic Mirror takes Link to the Dark World too, wherever he stands outdoors.</summary>
internal sealed class MirrorBothWays(Treasury treasury, Gates gates)
{
    private const int MirrorInHand = 20;                            // (the game's number of the item on Y)
    private const byte CrossingWorlds = 35, LinkCrosses = 20;       // (the game's step outdoors, and what Link does in it)

    /// <summary>The mirror held up in the Light World, where the game has it do nothing.</summary>
    public void ItemUsing(ItemUsingArgs e)
    {
        var memory = Game.Memory;
        if (treasury[Treasure.Mirror] == 0 || memory.current_item_y != MirrorInHand || Game.World.IsIndoors || Game.World.IsDarkWorld ||
            Game.World.ModWorld != null || memory.is_standing_in_doorway != 0) return;
        e.Cancel = true;
        if (gates.TellsDarkWorldShut()) return;
        // as the game does from the Dark World
        memory.last_light_vs_dark_world = 0;
        memory.submodule_index = CrossingWorlds;
        memory.subsubmodule_index = 0;
        memory.link_need_for_pullforrupees_sprite = 0;
        memory.link_triggered_by_whirlpool_sprite = 1;
        (memory.link_actual_vel_x, memory.link_actual_vel_y) = (0, 0);
        memory.link_player_handler_state = LinkCrosses;
    }
}
