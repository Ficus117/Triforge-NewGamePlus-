using Triforge.Api;

namespace NewGamePlus;

/// <summary>A soldier's legs and weapon as the squad moves him: the game's own code would have him march on the spot.</summary>
internal static class Gait
{
    // The game's pictures of a sword or spear soldier, by the way he faces (right, left, down, up): four steps, and his weapon out.
    private static readonly byte[,] s_steps = { { 11, 12, 13, 12 }, { 4, 5, 6, 5 }, { 0, 1, 2, 3 }, { 7, 8, 9, 10 } };
    private static readonly byte[] s_thrust = [13, 6, 3, 10];
    private static readonly (int X, int Y)[] s_weapon = [(22, 13), (-6, 13), (1, 25), (16, -9)];    // (its tip, from his place)
    private const int StepTime = 8;

    public static void Show(Sprite soldier, bool moves, bool thrusts)
    {
        int slot = soldier.Slot, way = Game.Memory.sprite_D[slot] & 3;
        var memory = Game.Memory;
        if (moves) memory.sprite_subtype2[slot]++;
        if (soldier.GameType == SpriteId.GreenKnifeSoldier) return;    // (drawn from that count alone)
        memory.sprite_graphics[slot] = thrusts ? s_thrust[way] : s_steps[way, moves ? memory.sprite_subtype2[slot] / StepTime % 4 : 0];
    }

    /// <summary>Where the end of his weapon is.</summary>
    public static (int X, int Y) WeaponOf(Sprite soldier)
    {
        var (x, y) = s_weapon[Game.Memory.sprite_D[soldier.Slot] & 3];
        double size = soldier.ActiveScale;    // (around his feet)
        return (soldier.X + 8 + (int)((x - 8) * size), soldier.Y + 16 + (int)((y - 16) * size));
    }
}
