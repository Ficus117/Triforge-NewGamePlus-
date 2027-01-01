using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>A way the game has no door for: the picture goes dark, and Link comes in through an entrance.</summary>
internal static class Passage
{
    private const int Dark = 0x80, Brightest = 15;

    private static EntranceId? s_to;
    private static int s_light;

    public static bool IsOn => s_to != null;

    public static void Go(EntranceId to, SoundEffect sound)
    {
        if (IsOn || !Game.World.IsPlaying) return;
        (s_to, s_light) = (to, Brightest);
        Game.Sound.PlayEffect(sound);
    }

    public static void Forget() => s_to = null;

    public static void Update()
    {
        if (s_to is not { } to) return;
        if (!Game.World.IsPlaying && s_light == Brightest)
        {
            s_to = null;    // (a text, a menu: he goes again when he is still there)
            return;
        }
        Grip.Link();
        if (s_light > 0) Game.Memory.INIDISP_copy = (byte)--s_light;
        if (s_light > 0) return;
        Game.Memory.INIDISP_copy = Dark;
        Grip.LetGo();
        s_to = null;
        Game.Memory.death_var5 = 1;    // (the game is to keep where he came into the dam from: it would take this room for the land outside)
        Game.World.EnterEntrance(to);
    }
}
