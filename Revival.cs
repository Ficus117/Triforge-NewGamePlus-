using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// A fairy brings Link back with seven hearts, and the game sets him down once it counts just that many. When he can have
/// more than 20, its count is a share of his hearts and is never that: he hung in the air, thrown back by the last blow,
/// until something struck him again. Here he is set down as the game does it.
/// </summary>
internal static class Revival
{
    private const int GameHealth = 160, SevenHearts = 56;
    private const int HeartsFilled = 14;    // (the step of the game's death scene in the frame it sets him down, and in no other)
    private const int GameSlots = 5;        // (the letters of "Game over", the fairy and her dust)

    /// <summary>After each frame.</summary>
    public static void Update()
    {
        var memory = Game.Memory;
        if (Game.World.Module != GameModule.GameOver || memory.submodule_index != HeartsFilled || Game.Link.MaxHealth <= GameHealth) return;
        if (memory.link_health_current == SevenHearts || memory.link_health_current == memory.link_health_capacity) return;    // (the game has done it)
        bool swims = memory.link_is_in_deep_water != 0, isBunny = !swims && memory.link_is_bunny != 0;
        if (swims) memory.link_some_direction_bits = 4;
        if (isBunny) memory.link_is_bunny_mirror = 1;
        memory.link_player_handler_state = (byte)(swims ? LinkState.Swimming : isBunny ? LinkState.PermaBunny : LinkState.Ground);
        Game.Link.StunFrames = 0;
        Game.Link.Z = 0;
        (memory.link_auxiliary_state, memory.player_unk1, memory.link_var30d, memory.some_animation_timer_steps) = (0, 0, 0, 0);
        for (int slot = 0; slot < GameSlots; slot++) memory.ancilla_type[slot] = 0;
    }
}
