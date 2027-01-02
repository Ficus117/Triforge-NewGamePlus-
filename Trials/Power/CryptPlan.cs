using Triforge.Api;

namespace NewGamePlus.Power;

/// <summary>A rectangle of the crypt, in tiles of 16 pixels from the top left of its floor plan.</summary>
internal readonly record struct Area(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;
    public int Bottom => Y + Height;

    public bool Contains(double x, double y) => x >= X && x < Right && y >= Y && y < Bottom;

    public Area Grown(int by) => new(X - by, Y - by, Width + 2 * by, Height + 2 * by);
}

/// <summary>
/// The crypt's floor plan. All of it is one floor of rooms joined without a screen change, so that Link carries bones from
/// one end to the other. What is drawn there is in <see cref="CryptRooms"/>, built in the GD Editor after the same plan.
/// </summary>
internal static class CryptPlan
{
    public const int Across = 5, Down = 3, PartSize = 32, Tile = 16;

    public static readonly Area Stair = new(76, 83, 9, 10), Hall = new(70, 60, 20, 15), Ossuary = new(71, 36, 18, 15), KingsGrave = new(68, 7, 24, 20),
        Ward = new(45, 61, 16, 12), Bridge = new(22, 60, 17, 13), SwordTomb = new(17, 38, 18, 15),
        Mill = new(98, 59, 22, 16), Gallery = new(124, 60, 18, 14), BowTomb = new(124, 38, 18, 15),
        Catacomb = new(46, 77, 20, 14), Slabs = new(20, 77, 22, 14), HammerTomb = new(2, 76, 14, 15);

    /// <summary>The ways from room to room.</summary>
    public static readonly Area StairWay = new(79, 75, 2, 8), KingsWay = new(79, 51, 2, 9), GraveWay = new(79, 27, 2, 9),
        WestWay = new(61, 66, 9, 2), BridgeWay = new(39, 66, 6, 2), SwordWay = new(24, 53, 2, 7),
        EastWay = new(90, 66, 8, 2), GalleryWay = new(120, 66, 4, 2), BowWay = new(132, 53, 2, 7),
        DownWay = new(70, 75, 2, 6), CatacombWay = new(66, 79, 6, 2), SlabsWay = new(42, 83, 4, 2), HammerWay = new(16, 83, 4, 2);

    private static readonly Area[] s_floors =
    [
        Stair, Hall, Ossuary, KingsGrave, Ward, Bridge, SwordTomb, Mill, Gallery, BowTomb, Catacomb, Slabs, HammerTomb,
        StairWay, KingsWay, GraveWay, WestWay, BridgeWay, SwordWay, EastWay, GalleryWay, BowWay, DownWay, CatacombWay, SlabsWay, HammerWay,
    ];

    /// <summary>The holes in its floor.</summary>
    public static readonly Area Chasm = new(29, 60, 3, 13), NorthTrench = new(124, 62, 18, 2), SouthTrench = new(124, 70, 18, 2),
        MillPit = new(98, 60, 2, 2), MillEastChasm = new(111, 70, 4, 5), MillWestChasm = new(103, 70, 4, 5), SlabPit = new(24, 77, 14, 14), Grave = new(74, 8, 12, 4);

    private static readonly Area[] s_pits = [Chasm, NorthTrench, SouthTrench, MillPit, MillEastChasm, MillWestChasm, SlabPit, Grave];

    /// <summary>The solid islands over the pit of the cracked slabs.</summary>
    public static readonly Area[] Islands = [new(33, 82, 3, 3), new(27, 83, 3, 3)];

    // Walls inside a room: they part the mill.
    private static readonly Area[] s_walls = [new(108, 59, 2, 7), new(103, 68, 12, 2)];

    /// <summary>The slabs from bank to island to bank.</summary>
    public static readonly Area[] Spans = [new(36, 82, 2, 2), new(30, 83, 3, 2), new(24, 84, 3, 2)];

    /// <summary>The belt, and the hole in the wall that it runs through: bones pass there, Link does not.</summary>
    public static readonly Area Belt = new(100, 61, 12, 1), BeltHole = new(108, 61, 2, 1);

    /// <summary>One of the joined rooms.</summary>
    public static RoomId Part(int column, int row) => Trial.All.First(one => one.Pendant == Pendant.Power).At(1 + column, 1 + row);

    public static RoomId First => Part(0, 0);

    public static bool IsPart(RoomId? room) => room is { } id && Enumerable.Range(0, Across * Down).Any(i => Part(i % Across, i / Across) == id);

    /// <summary>World pixels of the plan's top left.</summary>
    public static int Left => Game.World.Rooms.WorldX(First, 0);
    public static int Top => Game.World.Rooms.WorldY(First, 0);

    /// <summary>Floor at a tile of 8 pixels of the plan.</summary>
    public static bool IsFloor(int x, int y) =>
        // the way out, down to the door that the game draws in the lowest wall
        x is >= 2 * 79 and < 2 * 81 && y is >= 184 and < 187 ||
        Array.Exists(s_floors, a => a.Contains(x / 2.0, y / 2.0)) && !Array.Exists(s_walls, a => a.Contains(x / 2.0, y / 2.0));

    /// <summary>A hole at a tile of 8 pixels of the plan.</summary>
    public static bool IsPit(int x, int y) =>
        Array.Exists(s_pits, a => a.Contains(x / 2.0, y / 2.0)) && !Array.Exists(Islands, a => a.Contains(x / 2.0, y / 2.0));
}
