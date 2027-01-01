using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>One of the three basins: a pool as wide as the room, and a brazier on its landing.</summary>
internal abstract class BasinRoom : PoolRoom
{
    private const int Across = 256, BrazierX = 40;

    private readonly Brazier _brazier;

    protected BasinRoom(ModContext context, Temple temple, RoomId id, Basin basin, Waters waters) : base(temple, id, Across, Waters.CapOf(basin))
    {
        (Basin, Waters) = (basin, waters);
        Pool = new Pool(Side, Across - 2 * Side, Waters.CapOf(basin), () => waters[basin], () => waters.IceIn(basin));
        Pools.Add(Pool);
        _brazier = new Brazier(context, this, BrazierX, South + 8, () => waters.IceIn(basin) != null, Freeze, Melt);
        waters.Changed += Flow;
    }

    protected Basin Basin { get; }
    protected Waters Waters { get; }
    protected Pool Pool { get; }

    private void Freeze()
    {
        if (Waters[Basin] == 0 && Waters.IceIn(Basin) == null) Temple.Hint("The brazier stays cold.\nThere is no water here\nto freeze.");
        else if (Waters.Freeze(Basin)) Game.Sound.PlayEffect(SoundEffect.IceRod);
    }

    private void Melt()
    {
        if (Waters.Melt(Basin)) Game.Sound.PlayEffect(SoundEffect.Flame);
    }

    /// <summary>A lever that moves water between two basins: with nothing to move, it says so.</summary>
    protected Ledge AddLever(int height, int x, Basin from, Basin into)
    {
        var ledge = AddLever(Pool, height, x, () => Pull(Waters, from, into));
        _levers.Add((ledge, from, into));
        return ledge;
    }

    private readonly List<(Ledge Ledge, Basin From, Basin Into)> _levers = [];

    public static void Pull(Waters waters, Basin from, Basin into)
    {
        Game.Sound.PlayEffect(SoundEffect.Switch);
        if (!waters.Pour(from, into)) Game.Sound.PlayEffect(SoundEffect.Clank);
    }

    protected override void Lay()
    {
        base.Lay();
        Set(BrazierX, South + 8, 16, 16, TileBehavior.Solid);
    }

    protected override void Paint(Canvas picture)
    {
        base.Paint(picture);
        _brazier.Paint(picture);
        foreach (var (ledge, from, into) in _levers) PaintLever(picture, ledge, Props.ColorOf(from), Props.ColorOf(into));
        Props.Gem(picture, Door.X - 7, Door.Y + 8, Props.ColorOf(Basin));
        Props.Gem(picture, Door.X + Way.Width + 2, Door.Y + 8, Props.ColorOf(Basin));
    }

    public override void Draw()
    {
        base.Draw();
        _brazier.Draw();
    }
}

internal sealed class WestBasin : BasinRoom
{
    public WestBasin(ModContext context, Temple temple, RoomId id, Waters waters, TrialChest map) : base(context, temple, id, Basin.West, waters)
    {
        AddLever(1, 32, Basin.East, Basin.West);
        AddLever(2, 80, Basin.West, Basin.North);
        ToGuard = AddDoor(Pool, 4, 128, Lock.SmallKey, "GuardDoor");
        AddChest(Pool, 5, 184, map);
    }

    public Way ToGuard { get; }
}

internal sealed class NorthBasin : BasinRoom
{
    public NorthBasin(ModContext context, Temple temple, RoomId id, Waters waters) : base(context, temple, id, Basin.North, waters)
    {
        AddLever(0, 48, Basin.East, Basin.North);
        ToIce = AddDoor(Pool, 2, 144);
    }

    public Way ToIce { get; }
}

internal sealed class EastBasin : BasinRoom
{
    public EastBasin(ModContext context, Temple temple, RoomId id, Waters waters, TrialChest compass) : base(context, temple, id, Basin.East, waters)
    {
        AddLever(0, 48, Basin.North, Basin.East);
        ToStudy = AddDoor(Pool, 2, 112, Lock.BigKey, "StudyDoor");
        AddChest(Pool, 4, 176, compass);
    }

    public Way ToStudy { get; }
}
