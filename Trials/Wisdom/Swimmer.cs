using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>
/// Link in water that comes to him, or leaves him. The game only lets him into the water and out of it at its edge, so what it
/// sets there is set here (as Player.PlayerHandler_00_Ground and Link_ResetStateAfterDamagingPit do).
/// </summary>
internal static class Swimmer
{
    public static void Float()
    {
        var memory = Game.Memory;
        StopMoving();
        memory.link_is_in_deep_water = 1;
        memory.link_some_direction_bits = memory.link_direction_last;
        memory.link_state_bits = 0;
        memory.link_picking_throw_state = 0;
        memory.link_grabbing_wall = 0;
        memory.link_speed_setting = 0;
        memory.link_player_handler_state = (byte)LinkState.Swimming;
    }

    public static void Stand()
    {
        var memory = Game.Memory;
        StopMoving();
        memory.link_is_in_deep_water = 0;
        memory.link_direction_last = memory.link_some_direction_bits;
        memory.link_disable_sprite_damage = 0;
        memory.link_player_handler_state = (byte)LinkState.Ground;
    }

    private static void StopMoving()
    {
        var memory = Game.Memory;
        memory.swimming_countdown = 0;
        memory.link_swim_hard_stroke = 0;
        memory.link_maybe_swim_faster = 0;
        for (int i = 0; i < 2; i++) memory.swimcoll_var7[i] = memory.swimcoll_var9[i] = memory.swimcoll_var5[i] = 0;
    }
}
