using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>Something in a room that Link uses with A, 16 x 16: a lever, a chest, a bell.</summary>
internal sealed record Thing(int X, int Y, Action Use);

/// <summary>
/// A room of the trial: its picture, what each tile of 8 pixels does, its ways and its things. All of it may change while
/// Link is there: the game reads what a tile does from its memory each time he moves, so it is written there at once.
/// </summary>
internal abstract class TrialRoom
{
    public const int Tile = 8, Side = 16, Foot = 24;
    protected const int LinkWidth = 16, LinkFeet = 24, LinkMiddle = 16;    // (from Link's top to his soles and to the middle of his feet)
    private const int TilesAcross = 64, LowerLevel = 0x1000;

    private readonly TileBehavior?[,] _does;    // (null: the game's or a pot's own)
    private readonly List<(TrialChest Chest, Thing Place)> _chests = [];

    protected TrialRoom(Temple temple, RoomId id, int width, int height)
    {
        (Temple, Id, Width, Height) = (temple, id, width, height);
        _does = new TileBehavior?[width / Tile, height / Tile];
        All(TileBehavior.Solid);
    }

    protected Temple Temple { get; }
    public RoomId Id { get; }
    public int Width { get; }
    public int Height { get; }
    public List<Way> Ways { get; } = [];
    protected List<Thing> Things { get; } = [];

    public bool IsHere => Game.World.IsIndoors && Game.World.Room == Id;

    protected int LinkX => Game.Link.X - Game.World.Rooms.WorldX(Id, 0);
    protected int LinkY => Game.Link.Y - Game.World.Rooms.WorldY(Id, 0);
    protected int WorldX(int x) => Game.World.Rooms.WorldX(Id, x);
    protected int WorldY(int y) => Game.World.Rooms.WorldY(Id, y);

    protected Way AddWay(int x, int y, Facing side, Lock shut = Lock.None, string deed = null)
    {
        var way = new Way(this, x, y, side, shut, deed);
        Ways.Add(way);
        return way;
    }

    /// <summary>A chest stands in it.</summary>
    public void Hold(TrialChest chest, Thing place)
    {
        _chests.Add((chest, place));
        Things.Add(place);
    }

    // ---- As the game loads it ----

    /// <summary>The game gets it: an empty room in the colors of the dam, this picture over it.</summary>
    public void Build()
    {
        var room = new RoomDefinition { Layout = RoomLayout.TwoColumns, Bounds = new RoomArea(0, 0, Width, Height) };
        // (the rooms are one screen wide: as a column of its own, a wide picture has it in the middle)
        room.CopyLookFrom(Game.World.Rooms[RoomId.Dam].Original);
        room.SpriteGraphics = Game.World.Rooms[(RoomId)0x26].Original.SpriteGraphics;    // (the Swamp Palace's enemies)
        room.Collision = RoomCollision.One;
        room.Tag1 = room.Tag2 = RoomTag.None;
        foreach (var way in Ways.Where(one => one.To != null))
        {
            var (x, y) = way.To.Inside;
            room.Portals.Add(new RoomPortal(way.Threshold, way.Side, way.To.Room.Id, x, y, way.To.Side == Facing.Up ? Facing.Down : Facing.Up));
        }
        Furnish(room);
        Game.World.Rooms[Id].Set(room);
        var picture = new Canvas(Width, Height);
        Paint(picture);
        Game.World.Tiles.SetPictureInRoom(Id, 0, 0, picture.Picture());
        Game.World.Tiles.SetPictureInRoom(Id, 0, 0, new Canvas(Width, Height).Picture(), 0, TileLayer.Upper);    // (nothing over it)
        foreach (var thing in Things) Temple.Place(this, thing);
        Placed();
    }

    /// <summary>What the game itself keeps of the room: its enemies, its message.</summary>
    protected virtual void Furnish(RoomDefinition room) { }
    protected abstract void Paint(Canvas picture);

    /// <summary>The picture is laid: what goes over it.</summary>
    protected virtual void Placed() { }

    // ---- What its tiles do ----

    protected void All(TileBehavior does) => Set(0, 0, Width, Height, does);

    /// <summary>What a part of the room does, in pixels (multiples of 8); null: what the game has there.</summary>
    protected void Set(int x, int y, int width, int height, TileBehavior? does)
    {
        for (int v = Math.Max(y, 0) / Tile; v < Math.Min(y + height, Height) / Tile; v++)
            for (int u = Math.Max(x, 0) / Tile; u < Math.Min(x + width, Width) / Tile; u++) _does[u, v] = does;
    }

    /// <summary>Works out what all tiles do as things are now, and the game goes by it.</summary>
    public void Rule()
    {
        All(TileBehavior.Solid);
        Lay();
        foreach (var way in Ways) Set(way.X, way.Y, Way.Width, Foot + (way.Side == Facing.Up ? 8 : 0), IsOpen(way) && IsReached(way) ? TileBehavior.Floor : TileBehavior.Solid);
        LayOver();
        foreach (var (_, place) in _chests.Where(one => !one.Chest.IsHidden())) Set(place.X, place.Y, 16, 16, TileBehavior.Solid);
        for (int v = 0; v < _does.GetLength(1); v++)
            for (int u = 0; u < _does.GetLength(0); u++)
                if (_does[u, v] is { } does)
                {
                    // (on both levels: Link in water counts as on the lower one)
                    Game.Memory.Set_dung_bg2_attr_table(v * TilesAcross + u, (byte)does);
                    Game.Memory.Set_dung_bg2_attr_table(LowerLevel + v * TilesAcross + u, (byte)does);
                }
    }

    /// <summary>The floor and what stands on it; all else is wall.</summary>
    protected abstract void Lay();

    /// <summary>What goes before the ways.</summary>
    protected virtual void LayOver() { }

    protected TileBehavior DoesAt(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height ? _does[x / Tile, y / Tile] ?? TileBehavior.Solid : TileBehavior.Solid;

    /// <summary>What is under the middle of Link's feet.</summary>
    protected TileBehavior UnderLink => DoesAt(LinkX + LinkWidth / 2, LinkY + LinkMiddle);

    // ---- Its ways ----

    public bool IsOpen(Way way) => way.Lock switch
    {
        Lock.None => true,
        Lock.Bars => way.IsRaised,
        _ => Temple.HasDone(way.Deed),
    };

    /// <summary>A way is where Link can get at it.</summary>
    protected virtual bool IsReached(Way way) => true;

    /// <summary>The bars of a way go up or down.</summary>
    protected void Move(Way bars, bool up)
    {
        if (bars.IsRaised == up) return;
        bars.IsRaised = up;
        Game.Sound.PlayEffect(up ? SoundEffect.DoorOpen : SoundEffect.DoorShut);
        Rule();
    }

    // Link pushes against a lock: the key, if he has it.
    private void Unlock()
    {
        foreach (var way in Ways)
        {
            if (way.Lock is not (Lock.SmallKey or Lock.BigKey) || IsOpen(way) || Game.Link.Facing != Facing.Up) continue;
            if (Math.Abs(LinkX - way.X - 8) > 10 || Math.Abs(LinkY + Tile - way.Y - LockDepth) > 3 || (Game.Memory.joypad1H_last & 8) == 0) continue;
            var dungeon = Temple.Dungeon;
            if (way.Lock == Lock.SmallKey ? dungeon.Keys == 0 : !dungeon.HasBigKey)
            {
                Temple.Hint(way.Lock == Lock.SmallKey ? "It is locked. A small\nkey opens it." : "It is locked. Only the\nbig key opens it.");
                continue;
            }
            Temple.Do(way.Deed);
            Game.Sound.PlayEffect(SoundEffect.KeyClink);
            Game.Sound.PlayEffect(SoundEffect.DoorOpen);
            Rule();
        }
    }

    /// <summary>How far down a shut way is solid.</summary>
    private const int LockDepth = 32;

    // ---- Each frame ----

    public virtual void Entered() => Rule();

    public virtual void Update()
    {
        // both levels are the same, and only on the upper one is he drawn over the floor
        Game.Memory.link_is_on_lower_level = Game.Memory.link_is_on_lower_level_mirror = 0;
        if (!Game.World.IsPlaying) return;
        if (Game.Link.State == LinkState.Swimming && UnderLink is (TileBehavior.Floor or TileBehavior.Ice)) Swimmer.Stand();
        Unlock();
    }

    public virtual void Draw()
    {
        foreach (var (chest, _) in _chests) chest.Draw();
        foreach (var way in Ways)
            if (!IsOpen(way)) Temple.Draw(Props.Shut(way.Lock), WorldX(way.X), WorldY(way.Side == Facing.Up ? way.Y : way.Y - 8));
    }

    // ---- What they are painted with ----

    /// <summary>The frame of a room: the back wall down to a line, the sides, and the wall at its foot.</summary>
    protected void PaintWalls(Canvas picture, int top, int floor)
    {
        picture.Ceiling(0, 0, Width, Height);
        picture.Bricks(Side, top, Width - 2 * Side, floor - top, Canvas.Deep, Canvas.Stone, Canvas.Pale);
        picture.Beam(Side, top - 6, Width - 2 * Side, 6);
        picture.Slabs(Side, floor, Width - 2 * Side, Height - Foot - floor);
        picture.Each(Side, floor, Width - 2 * Side, 6, (_, y, color) => Canvas.Mix(color, Canvas.Ink, .5 - (y - floor) * .08));
        picture.Post(Side - 8, top - 6, 8, Height - Foot - top + 11);
        picture.Post(Width - Side, top - 6, 8, Height - Foot - top + 11);
        picture.Beam(Side - 8, Height - Foot, Width - 2 * Side + 16, 5);
    }

    protected static void PaintWay(Canvas picture, Way way)
    {
        if (way.Side == Facing.Up)
        {
            picture.Fill(way.X, way.Y, Way.Width, 32, Canvas.Ink);
            picture.Each(way.X, way.Y + 14, Way.Width, 18, (u, v, _) => Canvas.Mix(Canvas.Ink, Canvas.FloorDark, (v - way.Y - 14) / 22.0));
            picture.Post(way.X - 4, way.Y - 2, 6, 34);
            picture.Post(way.X + Way.Width - 2, way.Y - 2, 6, 34);
            picture.Beam(way.X - 6, way.Y - 6, Way.Width + 12, 6);
            return;
        }
        picture.Slabs(way.X, way.Y, Way.Width, 16);
        picture.Each(way.X, way.Y, Way.Width, Foot, (_, v, color) => Canvas.Mix(color == 0 ? Canvas.Ink : color, Canvas.Ink, Math.Min(1, (v - way.Y) / 18.0)));
        picture.Post(way.X - 8, way.Y, 8, Foot);
        picture.Post(way.X + Way.Width, way.Y, 8, Foot);
    }
}
