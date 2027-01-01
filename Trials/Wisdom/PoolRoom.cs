using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>A ledge in the back wall of a pool: Link gets onto it only from water or ice at its own height.</summary>
internal sealed class Ledge(Pool pool, int height, int x)
{
    public const int Width = 32, Depth = 32, Arch = 8;

    public Pool Pool { get; } = pool;
    public int Height { get; } = height;
    public int X { get; } = x;

    /// <summary>A chest or the like stands on it: only its front half is free.</summary>
    public bool IsFilled { get; set; }

    /// <summary>Bars before it, while this says so.</summary>
    public Func<bool> IsBarred { get; set; }
}

/// <summary>
/// A room with pools before a high back wall. Water of a height covers the wall up to there: Link swims to the wall where the
/// water ends, and a ledge at that height lies open before him. Between the pools and the wall with the door is a landing,
/// with steps down to the water wherever it is.
/// </summary>
internal abstract class PoolRoom : TrialRoom
{
    public const int Unit = 24;
    private const int AboveTop = 72, Depth = 40, Landing = 40;
    private const int Head = 8;    // (so much of Link is before what he stands at)
    private const int FramesPerUnit = 30, HopFrames = 22, HopsPast = 20;

    private readonly int _cap;
    private bool _runs, _carries;
    private double _linkY;

    protected PoolRoom(Temple temple, RoomId id, int width, int cap) : base(temple, id, width, AboveTop + cap * Unit + Depth + Landing + Foot)
    {
        _cap = cap;
        Floor = AboveTop + cap * Unit;
        Door = AddWay(width / 2 - Way.Width / 2, Height - Foot, Facing.Down);
    }

    protected List<Pool> Pools { get; } = [];
    protected List<Ledge> Ledges { get; } = [];

    /// <summary>The way at the foot of the room.</summary>
    public Way Door { get; }

    /// <summary>Where the back wall meets the floor of the pools, and where the landing begins.</summary>
    protected int Floor { get; }
    protected int South => Floor + Depth;

    protected int LineOf(double height) => Floor - (int)Math.Round(height * Unit);

    protected Ledge AddLedge(Pool pool, int height, int x)
    {
        var ledge = new Ledge(pool, height, x);
        Ledges.Add(ledge);
        return ledge;
    }

    /// <summary>A lever on a ledge. It can be used from the ledge alone.</summary>
    protected Ledge AddLever(Pool pool, int height, int x, Action pull)
    {
        var ledge = AddLedge(pool, height, x);
        Things.Add(new Thing(x + 8, LineOf(height) - Ledge.Depth - 2, () => { if (Under == ledge && !_runs) pull(); }));
        return ledge;
    }

    /// <summary>A door on a ledge.</summary>
    protected Way AddDoor(Pool pool, int height, int x, Lock shut = Lock.None, string deed = null)
    {
        AddLedge(pool, height, x);
        return AddWay(x, LineOf(height) - Ledge.Depth - Ledge.Arch, Facing.Up, shut, deed);
    }

    protected Ledge AddChest(Pool pool, int height, int x, TrialChest chest)
    {
        var ledge = AddLedge(pool, height, x);
        ledge.IsFilled = true;
        chest.PutIn(this, x + 8, LineOf(height) - Ledge.Depth, () => Under == ledge && ledge.IsBarred?.Invoke() != true);
        return ledge;
    }

    protected override void Lay()
    {
        Set(Side, South, Width - 2 * Side, Landing, TileBehavior.Floor);
        foreach (var pool in Pools)
            Set(pool.X, LineOf(pool.Surface), pool.Width, South - LineOf(pool.Surface), pool.Ice != null ? TileBehavior.Ice : pool.Level > 0 ? TileBehavior.DeepWater : TileBehavior.Floor);
        foreach (var ledge in Ledges.Where(one => one.Height >= one.Pool.Surface && one.IsBarred?.Invoke() != true))
        {
            int filled = ledge.IsFilled ? 16 : 8;
            Set(ledge.X, LineOf(ledge.Height) - Ledge.Depth + filled, Ledge.Width, Ledge.Depth - filled, TileBehavior.Floor);
        }
    }

    // A door under water is no way.
    protected override bool IsReached(Way way) =>
        Ledges.FirstOrDefault(one => one.X == way.X && LineOf(one.Height) - Ledge.Depth - Ledge.Arch == way.Y) is not { } ledge || ledge.Height >= ledge.Pool.Surface;

    protected override void LayOver()
    {
        foreach (var ledge in Ledges.Where(one => one.Height < one.Pool.Surface))
        {
            int top = Math.Max(LineOf(ledge.Pool.Surface), LineOf(ledge.Height) - Ledge.Depth - Ledge.Arch);
            Set(ledge.X, top, Ledge.Width, LineOf(ledge.Height) - top, ledge.Pool.Ice != null ? TileBehavior.Ice : TileBehavior.DeepWater);
        }
    }

    /// <summary>The ledge Link stands on, whatever the water does; null: none.</summary>
    protected Ledge Under => Ledges.FirstOrDefault(one => LinkX + LinkWidth / 2 >= one.X && LinkX + LinkWidth / 2 < one.X + Ledge.Width
        && LinkY + LinkMiddle >= LineOf(one.Height) - Ledge.Depth - Ledge.Arch && LinkY + LinkMiddle < LineOf(one.Height) && one.Height >= (int)Math.Floor(one.Pool.Shown));

    private Pool PoolUnder => LinkY + LinkMiddle >= South || Under != null ? null : Pools.FirstOrDefault(one => one.Has(LinkX + LinkWidth / 2));

    public override void Entered()
    {
        _runs = false;
        foreach (var pool in Pools) (pool.Shown, pool.ShownLevel) = (pool.Surface, pool.Level);
        base.Entered();
        Settle();
    }

    /// <summary>The water or the ice is another one now: it runs there before Link's eyes.</summary>
    protected void Flow()
    {
        if (!IsHere) return;
        var pool = PoolUnder ?? Under?.Pool;
        _carries = PoolUnder != null || Under is { } ledge && ledge.Height <= ledge.Pool.Shown && pool.Surface > pool.Shown;
        _linkY = LinkY;
        _runs = true;
        foreach (var one in Pools)
            if (one.Surface == (int)one.Shown && one.Level == (int)one.ShownLevel) continue;
            else Game.Sound.PlayEffect(one.Level > one.ShownLevel ? SoundEffect.WaterFill : SoundEffect.WaterDrain);
        _pool = pool;
    }

    private Pool _pool;    // where Link is while the water runs

    public override void Update()
    {
        if (_runs) Run();
        else
        {
            base.Update();
            if (Game.World.IsPlaying && Under is { } ledge) OnLedge(ledge);
        }
    }

    private static double Nearer(double from, double to) => to > from ? Math.Min(to, from + 1.0 / FramesPerUnit) : Math.Max(to, from - 1.0 / FramesPerUnit);

    private void Run()
    {
        Game.Memory.flag_is_link_immobilized = 1;
        double before = _pool?.Shown ?? 0;
        foreach (var pool in Pools) (pool.Shown, pool.ShownLevel) = (Nearer(pool.Shown, pool.Surface), Nearer(pool.ShownLevel, pool.Level));
        if (_carries && _pool != null)
        {
            _linkY = Math.Clamp(_linkY - (_pool.Shown - before) * Unit, LineOf(_pool.Shown) - Head, South - LinkFeet);
            Game.Link.Y = WorldY((int)Math.Round(_linkY));
        }
        if (Pools.Any(pool => pool.Shown != pool.Surface || pool.ShownLevel != pool.Level)) return;
        _runs = false;
        Game.Memory.flag_is_link_immobilized = 0;
        Rule();
        Settle();
    }

    // Link swims where there is water under him now, and stands where there is none.
    private void Settle()
    {
        bool water = PoolUnder is { Ice: null, Level: > 0 };
        if (water && Game.Link.State == LinkState.Ground) Swimmer.Float();
        else if (!water && Game.Link.State == LinkState.Swimming) Swimmer.Stand();
    }

    // He walks off a ledge that is above the water: down he goes.
    private void OnLedge(Ledge ledge)
    {
        if (ledge.Height <= ledge.Pool.Surface || LinkY + LinkFeet < LineOf(ledge.Height) - 1 || (Game.Memory.joypad1H_last & 4) == 0) return;
        int down = LineOf(ledge.Pool.Surface) - LineOf(ledge.Height) + HopsPast;
        if (Temple.Hop((double)down / HopFrames, HopFrames)) Game.Sound.PlayEffect(SoundEffect.Fall);
    }

    // What is on a ledge under water is seen through it.
    public override void Draw()
    {
        foreach (var pool in Pools)
        {
            if (pool.Ice != null)
            {
                // the water is seen through the sheet's front edge only by how dark it is
                pool.Picture.Draw(ice: true, WorldX(pool.X), WorldY(LineOf(pool.Shown)), WorldY(South), pool.ShownLevel <= 0 ? .55 : 1);
            }
            else if (pool.Shown > 0) pool.Picture.Draw(ice: false, WorldX(pool.X), WorldY(LineOf(pool.Shown)), WorldY(South), 1);
        }
        foreach (var ledge in Ledges)
            if (ledge.IsBarred?.Invoke() == true && ledge.Height >= ledge.Pool.Surface)
                Temple.Draw(Props.Shut(Lock.Bars), WorldX(ledge.X), WorldY(LineOf(ledge.Height) - Ledge.Depth - Ledge.Arch + 8));
        base.Draw();
    }

    protected override void Paint(Canvas picture)
    {
        int top = AboveTop - Ledge.Depth - Ledge.Arch - 8;
        PaintWalls(picture, top, Floor);
        // a light beam at each unit of height, so that the heights can be counted
        for (int height = 0; height <= _cap; height++)
        {
            picture.Beam(Side, LineOf(height) - 1, Width - 2 * Side, 3);
            foreach (var pool in Pools) Props.Number(picture, pool.X + 2, LineOf(height) - 9, height);
        }
        for (int i = 1; i < Pools.Count; i++)
        {
            int left = Pools[i - 1].X + Pools[i - 1].Width, width = Pools[i].X - left;
            picture.Ceiling(left, top, width, South - top - 8);
            picture.Post(left, top, 4, South - top);
            picture.Post(left + width - 4, top, 4, South - top);
            picture.Bricks(left, South - 8, width, 8, Canvas.Deep, Canvas.Stone, Canvas.Pale);
        }
        picture.Beam(Side, South - 2, Width - 2 * Side, 4);
        foreach (var pool in Pools) picture.Beam(pool.X + pool.Width / 2 - 20, South - 8, 40, 6);
        foreach (var ledge in Ledges) PaintLedge(picture, ledge);
        foreach (var way in Ways) PaintWay(picture, way);
        foreach (var ledge in Ledges) picture.Beam(ledge.X - 4, LineOf(ledge.Height) - 2, Ledge.Width + 8, 4);
    }

    private void PaintLedge(Canvas picture, Ledge ledge)
    {
        int top = LineOf(ledge.Height) - Ledge.Depth - Ledge.Arch, x = ledge.X;
        picture.Post(x - 4, top - 2, 4, Ledge.Depth + Ledge.Arch + 2);
        picture.Post(x + Ledge.Width, top - 2, 4, Ledge.Depth + Ledge.Arch + 2);
        picture.Beam(x - 6, top - 6, Ledge.Width + 12, 5);
        picture.Bricks(x, top, Ledge.Width, Ledge.Arch + 8, Canvas.Ink, Canvas.Deep, Canvas.Stone);
        picture.Slabs(x, top + Ledge.Arch + 8, Ledge.Width, Ledge.Depth - 8);
        picture.Each(x, top + Ledge.Arch + 8, Ledge.Width, 4, (_, _, color) => Canvas.Mix(color, Canvas.Ink, .45));
    }

    /// <summary>Paints a lever, and over it the basins it moves water between.</summary>
    protected void PaintLever(Canvas picture, Ledge ledge, uint from, uint into)
    {
        int top = LineOf(ledge.Height) - Ledge.Depth - Ledge.Arch;
        Props.Lever(picture, ledge.X + 8, top + 4);
        Props.Plaque(picture, ledge.X + 3, top - 13, from, into);
    }
}
