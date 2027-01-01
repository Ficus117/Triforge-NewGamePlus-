using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>The cold brazier beside a basin: a shot of ice into it freezes the surface, one of fire melts it again.</summary>
internal sealed class Brazier
{
    private const int Width = 16, Height = 14, Reach = 14;    // (a shot ends before its edge, as far off as one step of it)
    private static SpotKind s_kind;

    private readonly TrialRoom _room;
    private readonly int _x, _y;
    private readonly Func<bool> _isFrozen;

    public Brazier(ModContext context, TrialRoom room, int x, int y, Func<bool> isFrozen, Action freeze, Action melt)
    {
        (_room, _x, _y, _isFrozen) = (room, x, y, isFrozen);
        if (s_kind == null)
        {
            s_kind = context.AddSpot("WisdomBrazier", "A cold brazier");
            s_kind.Causes = SpotCause.Hit;
            s_kind.HitBy = BlowKind.AnyFire | BlowKind.AnyIce;
            s_kind.Mode = SpotMode.Repeats;
            (s_kind.Width, s_kind.Height) = (Width + 2 * Reach, Width + 2 * Reach);
            s_kind.Started = (spot, _) => ((Action<Blow>)spot.Tag)(spot.LastBlow);
        }
        s_kind.Place(room.Id, x - Reach, y - Reach).Tag = (Action<Blow>)(blow => { if (blow.Is(BlowKind.AnyIce)) freeze(); else melt(); });
    }

    public void Paint(Canvas picture) => Props.Brazier(picture, _x, _y);

    public void Draw()
    {
        if (_isFrozen()) Temple.Draw(Props.Crystals, Game.World.Rooms.WorldX(_room.Id, _x), Game.World.Rooms.WorldY(_room.Id, _y - 4));
    }
}
