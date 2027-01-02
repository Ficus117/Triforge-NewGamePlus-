using Triforge.Api;

namespace NewGamePlus.Power;

/// <summary>A thing of the crypt that stays at its place: a gate, a switch in the floor, a coffin.</summary>
internal abstract class Fixture(Area area)
{
    protected const int Tile = CryptPlan.Tile;

    public Area Area { get; } = area;
    public Level Level { get; } = CryptPlan.LevelAt(area.X, area.Y);
    public int Left => CryptPlan.Left + Area.X * Tile;
    public int Top => CryptPlan.Top + Area.Y * Tile;

    /// <summary>Nothing walks or flies through it now.</summary>
    public virtual bool IsSolid => false;

    /// <summary>Link has come into the crypt, or a saved state was loaded.</summary>
    public virtual void Begin() => Settle();
    public virtual void Update() { }
    public virtual void Draw() { }

    protected bool IsOnScreen => Game.World.IsOnScreen(Left - 2 * Tile, Top - 4 * Tile, (Area.Width + 4) * Tile, (Area.Height + 6) * Tile);

    /// <summary>What its floor does to Link, as it is now.</summary>
    protected virtual void Settle() { }

    protected void Behave(Area area, TileBehavior behavior)
    {
        if (Game.World.BigRoom is not { } big) return;
        for (int y = 2 * area.Y; y < 2 * area.Bottom; y++)
        for (int x = 2 * area.X; x < 2 * area.Right; x++)
            big[CryptPlan.Part(x / 64, y / 64)]?.SetTileBehavior(x % 64, y % 64, behavior);
    }

    /// <summary>The middle of a sprite's body is over it.</summary>
    public bool IsUnder(Sprite s) => Area.Contains((s.X + 8 - CryptPlan.Left) / (double)Tile, (s.Y + 10 - CryptPlan.Top) / (double)Tile);

    protected bool IsUnderLink => Area.Contains((Game.Link.X + 8 - CryptPlan.Left) / (double)Tile, (Game.Link.Y + 18 - CryptPlan.Top) / (double)Tile);

    protected static readonly PictureStyle Flat = new() { FootY = -2000 };
}

/// <summary>
/// One of the game's doors in a way: shutters, or a door with a lock. Once it stays open, it does so for the rest of the
/// adventure. It is drawn as in a wall on the given side of who comes to it.
/// </summary>
internal sealed class Gate(Crypt crypt, string id, Area area, Facing side, GateLock takes = GateLock.None) : Fixture(area)
{
    private const int Frames = 4, FrameTime = 4, Shut = (Frames - 1) * FrameTime;

    private int _shift = Shut;    // (0: open)
    private bool _isOpen;

    public GateLock Takes => takes;
    public string Id => id;
    public bool IsOpen => _isOpen;
    public override bool IsSolid => !_isOpen;

    public override void Begin()
    {
        _isOpen = crypt.Has(id);
        _shift = _isOpen ? 0 : Shut;
        base.Begin();
    }

    protected override void Settle() => Behave(Area, _isOpen ? TileBehavior.Floor : TileBehavior.Solid);

    /// <summary>Opens or shuts it, if it does not stay open.</summary>
    public void Set(bool open)
    {
        if (open == _isOpen || !open && (crypt.Has(id) || IsUnderLink)) return;
        _isOpen = open;
        Settle();
        Game.Sound.PlayEffect(open ? SoundEffect.DoorOpen : SoundEffect.DoorShut);
    }

    /// <summary>Open from now on.</summary>
    public void OpenForGood()
    {
        if (crypt.Has(id)) return;
        crypt.Keep(id);
        Set(true);
    }

    public override void Update()
    {
        _shift = Math.Clamp(_shift + (_isOpen ? -1 : 1), 0, Shut);
        if (takes == GateLock.None || _isOpen || !IsPushed) return;
        if (takes == GateLock.Small)
        {
            if (crypt.Dungeon.Keys <= 0) return;
            crypt.Dungeon.Keys--;
        }
        else if (!crypt.Dungeon.HasBigKey) return;
        Game.Sound.PlayEffect(SoundEffect.KeyClink);
        OpenForGood();
    }

    // Link walks against it.
    private bool IsPushed
    {
        get
        {
            if (!Game.World.IsPlaying || Game.Link.IsCarrying || !Game.Link.IsWalking) return false;
            var (dx, dy) = Game.Link.Facing.Step();
            return Area.Contains((Game.Link.X + 8 + 12 * dx - CryptPlan.Left) / (double)Tile, (Game.Link.Y + 16 + 12 * dy - CryptPlan.Top) / (double)Tile);
        }
    }

    public override void Draw()
    {
        if (!IsOnScreen || _shift == 0) return;
        int frame = _shift / FrameTime;
        var picture = crypt.Pictures.Game.Door(takes switch { GateLock.Small => RoomDoorType.SmallKey, GateLock.Big => RoomDoorType.BigKey, _ => RoomDoorType.Shutters }, side);
        int x = Left + (Area.Width * Tile - picture.FrameWidth) / 2, y = Top + (Area.Height * Tile - picture.FrameHeight) / 2;
        Game.Graphics.DrawWorldStanding(picture, frame, x, y, Top + Area.Height * Tile - 2);
    }
}

internal enum GateLock { None, Small, Big }

/// <summary>A switch in the floor: Link's weight holds it down, or a heap of bones. Nothing else is heavy enough.</summary>
internal sealed class Plate(Crypt crypt, Area area) : Fixture(area)
{
    public bool IsDown { get; private set; }

    public override void Update()
    {
        bool isDown = IsUnderLink && Game.Link.Z <= 0 || Bones.All.Any(s => Bones.Lies(s) && IsUnder(s));
        if (isDown && !IsDown) Game.Sound.PlayEffect(SoundEffect.Switch);
        IsDown = isDown;
    }

    public override void Draw()
    {
        if (!IsOnScreen) return;
        Game.Graphics.DrawWorld(crypt.Pictures.Game.Switch, IsDown ? 1 : 0, Left + (Area.Width - 1) * Tile / 2.0, Top + (Area.Height - 1) * Tile / 2.0, Flat);
    }
}

/// <summary>A stone coffin. Bones thrown into it stay there, and its lid shuts over them.</summary>
internal class Coffin(Crypt crypt, string id, Area at, Rank? owner) : Fixture(at with { Width = 2, Height = 2 })
{
    private const int LidTime = 24;
    private int _lid;

    public string Id => id;
    public Rank? Owner => owner;
    public virtual bool IsShut => crypt.Has(id);
    public override bool IsSolid => true;

    public override void Begin()
    {
        _lid = IsShut ? LidTime : 0;
        base.Begin();
    }

    protected override void Settle() => Behave(Area, TileBehavior.Solid);

    /// <summary>It takes these bones: its owner's, or anybody's when it is nobody's.</summary>
    public virtual bool Takes(Sprite s) => !IsShut && (owner == null ? s.ModType is Skeleton : s.ModType is Captain captain && captain.Rank == owner);

    public bool IsReached(Sprite s) => new Box(Left - 6, Top - 6, 2 * Tile + 12, 2 * Tile + 12).Overlaps(new Box(s.X + 2, s.Y + 2, 12, 12));

    public virtual void Shut()
    {
        crypt.Keep(id);
        Game.Sound.PlayEffect(SoundEffect.HeavyPush);
    }

    public override void Update()
    {
        if (!IsShut || _lid >= LidTime || ++_lid < LidTime) return;
        Game.Sound.PlayEffect(SoundEffect.Crash);
        Game.Effects.Tremor();
        crypt.Laid(this);
    }

    public override void Draw()
    {
        if (!IsOnScreen) return;
        int frame = _lid == 0 ? 0 : _lid < LidTime ? 1 : 2, mark = owner is { } rank ? 1 + (int)rank : 0;
        Game.Graphics.DrawWorldStanding(crypt.Pictures.Coffin, 3 * mark + frame, Left, Top - 8, Top + 30);
    }
}

/// <summary>The game's block that the Hookshot holds on to. Some are sunk into the floor, until they come up.</summary>
internal sealed class Post(Crypt crypt, Area area, Func<bool> isFree) : Fixture(area)
{
    // what the game's blocks do: solid, and something for the Hookshot to hold
    private const TileBehavior Hold = (TileBehavior)0x27;
    private bool _isFree;

    public override bool IsSolid => _isFree;

    public override void Begin()
    {
        _isFree = isFree();
        base.Begin();
    }

    protected override void Settle() => Behave(Area, _isFree ? Hold : TileBehavior.Floor);

    public override void Update()
    {
        if (_isFree == isFree()) return;
        // (it does not come up under somebody)
        if (!_isFree && (IsNear(Game.Link.X + 8, Game.Link.Y + 16, Tile) || Bones.All.Any(s => IsNear(s.X + 8, s.Y + 10, Tile * 3 / 4)))) return;
        _isFree = !_isFree;
        Settle();
        Game.Sound.PlayEffect(_isFree ? SoundEffect.DoorOpen : SoundEffect.DoorShut);
    }

    private bool IsNear(int x, int y, int reach) => Math.Abs(x - Left - Tile / 2) < reach && Math.Abs(y - Top - Tile / 2) < reach;

    public override void Draw()
    {
        if (IsOnScreen) Game.Graphics.DrawWorld(_isFree ? crypt.Pictures.Game.Block : crypt.Pictures.Game.SunkBlock, 0, Left, Top, Flat);
    }
}

/// <summary>The game's crystal switch: every blow turns the belt around.</summary>
internal sealed class Crystal(Crypt crypt, Area area) : Fixture(area)
{
    private int _rests;

    public override bool IsSolid => true;
    protected override void Settle() => Behave(Area, TileBehavior.Solid);

    public override void Update()
    {
        if (_rests > 0) _rests--;
        var body = new Box(Left - 2, Top - 4, Tile + 4, Tile + 6);
        if (!Game.World.Blows.Any(blow => blow.Area.Overlaps(body))) return;
        if (_rests == 0)
        {
            crypt.Belt.Turn();
            Game.Sound.PlayEffect(SoundEffect.Switch);
        }
        _rests = 20;
    }

    public override void Draw()
    {
        if (IsOnScreen) Game.Graphics.DrawWorldStanding(crypt.Pictures.Game.Crystal, crypt.Belt.IsBack ? 1 : 0, Left, Top, Top + 14);
    }
}

/// <summary>A piece of wall with a crack. A bomb beside it opens it for good.</summary>
internal sealed class CrackedWall(Crypt crypt, string id, Area area) : Fixture(area)
{
    private const int Reach = 30;

    public override bool IsSolid => !crypt.Has(id);
    protected override void Settle() => Behave(Area, IsSolid ? TileBehavior.Solid : TileBehavior.Floor);

    public override void Update()
    {
        if (!IsSolid) return;
        int x = Left + Area.Width * Tile / 2, y = Top + Area.Height * Tile / 2;
        if (!Game.Actors.OfType<Ancilla>().Any(one => Game.Effects.IsExploding(one) && Math.Abs(one.X - x) < Reach + Tile && Math.Abs(one.Y - y) < Reach)) return;
        crypt.Keep(id);
        Settle();
        Game.Sound.PlayEffect(SoundEffect.Shatter);
        Game.Sound.PlayEffect(SoundEffect.Secret);
    }

    public override void Draw()
    {
        if (!IsSolid || !IsOnScreen) return;
        var picture = crypt.Pictures.Game.CrackedWall;
        Game.Graphics.DrawWorld(picture, 0, Left + Area.Width * Tile - picture.Width, Top + (Area.Height * Tile - picture.Height) / 2, Flat);
    }
}

/// <summary>One of the game's braziers that Link can light. The game knows those of the part of the floor he is in: of the others, what was seen last.</summary>
internal sealed class Brazier(Area area)
{
    public Area Area => area;
    public bool Burns { get; private set; }

    public void Forget() => Burns = false;

    public void Update()
    {
        int x = CryptPlan.Left + area.X * CryptPlan.Tile, y = CryptPlan.Top + area.Y * CryptPlan.Tile;
        if (Game.World.Rooms.Torches.FirstOrDefault(one => one.X == x && one.Y == y) is { } torch) Burns = torch.Burns;
    }
}

/// <summary>The belt of the Bone Mill. It carries what lies on it through the wall, to the switch or back to the hole.</summary>
internal sealed class Belt(Crypt crypt) : Fixture(CryptPlan.Belt)
{
    private const double Speed = 0.8;    // (pixels a frame)
    private const int Arrow = 8;

    private double _moved;
    private double _rest;

    /// <summary>It runs to the west.</summary>
    public bool IsBack { get; private set; }

    public void Turn() => IsBack = !IsBack;

    public override void Begin()
    {
        IsBack = false;
        base.Begin();
    }

    // low hole: bones only
    protected override void Settle() => Behave(CryptPlan.BeltHole, TileBehavior.Solid);

    public override void Update()
    {
        _moved += IsBack ? -Speed : Speed;
        _rest += IsBack ? -Speed : Speed;
        int step = (int)_rest;
        _rest -= step;
        if (step == 0) return;
        foreach (var s in Bones.All)
        {
            var st = Bones.Of(s);
            if (st.Mode != BonesMode.Lies || !IsUnder(s)) continue;
            s.X += step;
            crypt.Landed(s, st);
        }
        if (IsUnderLink && Game.World.IsPlaying && Game.Link.CanStandAt(Game.Link.X + step, Game.Link.Y)) Game.Link.X += step;
    }

    public override void Draw()
    {
        if (!IsOnScreen) return;
        int shift = ((int)Math.Floor(_moved) % Tile + Tile) % Tile;
        for (int i = 0; i < Area.Width; i++)
            Game.Graphics.DrawWorld(crypt.Pictures.Game.Belt, (IsBack ? Arrow : 0) + shift / 2, Left + i * Tile, Top, Flat);
        // the wall over its hole
        Game.Graphics.DrawWorldInFront(crypt.Pictures.BeltHole, 0, CryptPlan.Left + CryptPlan.BeltHole.X * Tile, CryptPlan.Top + CryptPlan.BeltHole.Y * Tile - Tile);
    }
}

/// <summary>Old slabs over the pit: they carry Link, or bones, never both. What has fallen grows back after a while.</summary>
internal sealed class Span(Crypt crypt, Area area) : Fixture(area)
{
    private const int Cracks = 22, Gone = 240;
    private int _clock;    // 0 whole; below Cracks it breaks, from there on it is gone

    public bool IsWhole => _clock < Cracks;

    public override void Begin()
    {
        _clock = 0;
        base.Begin();
    }

    protected override void Settle() => Behave(Area, IsWhole ? TileBehavior.Floor : TileBehavior.Pit);

    /// <summary>It breaks now.</summary>
    public void Break()
    {
        if (_clock != 0) return;
        _clock = 1;
        Game.Sound.PlayEffect(SoundEffect.Break);
    }

    public override void Update()
    {
        if (_clock == 0)
        {
            bool isHeavy = Game.Link.IsCarrying || Bones.All.Any(s => !(Bones.Of(s).Mode is BonesMode.Flies or BonesMode.Carried) && IsUnder(s));
            if (IsUnderLink && isHeavy && Game.Link.Z <= 0) Break();
            return;
        }
        _clock++;
        if (_clock == Cracks)
        {
            Settle();
            Game.Sound.PlayEffect(SoundEffect.Shatter);
            foreach (var s in Bones.All.Where(IsUnder).ToList()) crypt.Landed(s, Bones.Of(s));
        }
        if (_clock < Gone) return;
        _clock = 0;
        Settle();
    }

    public override void Draw()
    {
        if (!IsOnScreen || !IsWhole) return;
        int shake = _clock / 2 % 2;
        for (int y = 0; y < Area.Height; y++)
        for (int x = 0; x < Area.Width; x++)
            Game.Graphics.DrawWorld(crypt.Pictures.Game.Slab, x % 2 + 2 * (y % 2), Left + x * Tile + shake, Top + y * Tile, Flat);
    }
}
