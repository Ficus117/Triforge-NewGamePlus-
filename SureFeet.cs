using Triforge.Api;

namespace NewGamePlus;

/// <summary>The upgraded boots hold Link where he stands: a blow pushes him half as far, and on ice he stops and turns sooner.</summary>
internal sealed class SureFeet(Treasury treasury)
{
    private const int LessPush = 2;
    // The game moves Link on ice as it does in water: a speed for each axis (1/256 pixel in a frame), which goes down slowly
    // once its button is let go, or the one against it held.
    private const int Grip = 24;
    private const int Up = 8, Down = 4, Left = 2, Right = 1;    // (the buttons as the game reads them)
    private const int Backwards = 0;                            // (which way the speed goes: up or left)

    /// <summary>Someone strikes Link back, or his blow glances off.</summary>
    public void PushedBack(PushBackArgs push)
    {
        if (treasury[Treasure.Boots] == 0) return;
        push.VelocityX /= LessPush;
        push.VelocityY /= LessPush;
    }

    /// <summary>After each frame.</summary>
    public void Update()
    {
        var memory = Game.Memory;
        if (treasury[Treasure.Boots] == 0 || memory.link_flag_moving == 0 || !Game.World.IsPlaying) return;
        Hold(0, Up, Down);
        Hold(1, Left, Right);
    }

    private static void Hold(int axis, int back, int ahead)
    {
        var memory = Game.Memory;
        int going = memory.swimcoll_var11[axis] == Backwards ? back : ahead;
        if ((memory.joypad1H_last & going) != 0) return;
        memory.swimcoll_var7[axis] = (ushort)Math.Max(0, memory.swimcoll_var7[axis] - Grip);
    }
}
