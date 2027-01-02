using Triforge.Api;

namespace NewGamePlus.Power;

/// <summary>A rectangle of the crypt, in tiles of 16 pixels from the top left of its floor plan.</summary>
internal readonly record struct Area(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;
    public int Bottom => Y + Height;

    public bool Contains(double x, double y) => x >= X && x < Right && y >= Y && y < Bottom;

    public Area Grown(int by) => new(X - by, Y - by, Width + 2 * by, Height + 2 * by);

    /// <summary>A part of it, from its own top left.</summary>
    public Area Part(int x, int y, int width = 1, int height = 1) => new(X + x, Y + y, width, height);
}

/// <summary>A floor of the crypt: a rectangle of rooms on the plan, joined without a screen change.</summary>
/// <param name="Number">1 is the first under the ground.</param>
/// <param name="ShiftX">From the frame that all floors are written in to the plan, in tiles.</param>
internal sealed record Level(int Number, int ShiftX, int ShiftY, int Column, int Row, int Across, int Down)
{
    public IEnumerable<(int Column, int Row)> Parts => Enumerable.Range(0, Across * Down).Select(i => (Column + i % Across, Row + i / Across));

    public bool Has(int column, int row) => column >= Column && column < Column + Across && row >= Row && row < Row + Down;
}

/// <summary>A slanted corner of a room: the tiles of a square that its diagonal wall cuts off.</summary>
/// <param name="Corner">0 top left, 1 top right, 2 bottom left, 3 bottom right.</param>
internal readonly record struct Cut(int X, int Y, int Size, int Corner)
{
    /// <summary>What it takes of the floor, line by line, each of them as high as 1 / <paramref name="lines"/> of a tile: in such parts of a tile.</summary>
    public IEnumerable<Area> Lines(int lines)
    {
        (int all, int size) = (Size * lines, Size * lines - lines + 1);    // (the wall's own tiles are the last of them)
        for (int i = 0; i < size; i++)
            yield return new Area(X * lines + ((Corner & 1) != 0 ? all - size + i : 0), Y * lines + ((Corner & 2) != 0 ? all - 1 - i : i), size - i, 1);
    }
}

/// <summary>
/// The crypt's floor plan: five floors, side by side on one grid of rooms. All floors are written in the same frame here, so
/// that what lies under something has the same numbers: a hole drops Link to the same place one floor below. What is drawn
/// there is in <see cref="CryptRooms"/>, built in the GD Editor after the same plan.
/// </summary>
internal static class CryptPlan
{
    public const int PartSize = 32, Tile = 16;
    private const int Across = 12, Down = 6;

    public static readonly Level[] Levels =
    [
        new(1, 96, -32, 4, 0, 3, 2), new(2, 256, -32, 8, 0, 4, 2), new(3, 0, 96, 0, 4, 5, 2), new(4, 192, 96, 6, 4, 5, 2), new(5, 0, 0, 0, 0, 3, 3),
    ];

    private static readonly List<Area> s_floors = [], s_pits = [];

    /// <summary>All rooms and ways, of every floor; and all holes in them.</summary>
    public static IReadOnlyList<Area> Floors => s_floors;
    public static IReadOnlyList<Area> Pits => s_pits;

    // B1: the way in, the hall of pillars, the guards, the fallen floor, the dark vigil
    public static readonly Area Entrance = Floor(1, 76, 83, 9, 10), Hall = Floor(1, 70, 60, 20, 15), Guardroom = Floor(1, 45, 61, 16, 12), Collapse = Floor(1, 46, 77, 20, 14),
        Vigil = Floor(1, 98, 60, 16, 14), Steps1 = Floor(1, 74, 37, 12, 9),
        EntranceWay = Floor(1, 79, 75, 2, 8), GuardWay = Floor(1, 61, 66, 9, 2), CollapseWay = Floor(1, 52, 73, 2, 4), VigilWay = Floor(1, 90, 66, 8, 2), StepsWay1 = Floor(1, 79, 46, 2, 14),
        CollapsePit = Pit(1, 50, 81, 9, 6);

    // B2: the Swordsman's floor, the cell under the fallen floor and the fairies behind its wall
    public static readonly Area Steps2 = Floor(2, 72, 44, 16, 10), Ward = Floor(2, 45, 61, 16, 12), Bridge = Floor(2, 22, 60, 17, 13), SwordTomb = Floor(2, 17, 38, 18, 15),
        SwordCrypt = Floor(2, 47, 41, 12, 11), Cell = Floor(2, 46, 78, 14, 11), FairyRoom = Floor(2, 30, 79, 9, 9), StepsDown2 = Floor(2, 94, 37, 10, 9),
        WardWay = Floor(2, 61, 66, 17, 2), WardWayUp = Floor(2, 76, 54, 2, 12), SwordCryptWay = Floor(2, 52, 52, 2, 9), BridgeWay = Floor(2, 39, 66, 6, 2), SwordWay = Floor(2, 24, 53, 2, 7),
        CellWay = Floor(2, 52, 73, 2, 5), FairyWay = Floor(2, 39, 83, 7, 2), LockWay2 = Floor(2, 88, 44, 6, 2),
        Chasm = Pit(2, 28, 60, 3, 13);

    // B3: the Archer's floor, and the big chest under the chasm
    public static readonly Area Steps3 = Floor(3, 88, 44, 16, 10), BowCrypt = Floor(3, 108, 41, 12, 11), Mill = Floor(3, 98, 59, 22, 16), Gallery = Floor(3, 128, 60, 18, 14),
        BowTomb = Floor(3, 128, 38, 18, 15), Barracks = Floor(3, 56, 59, 20, 15), Treasury = Floor(3, 22, 60, 17, 13), StepsDown3 = Floor(3, 68, 37, 12, 9),
        BowCryptWay = Floor(3, 104, 47, 4, 2), MillWayDown = Floor(3, 90, 54, 2, 12), MillWay = Floor(3, 90, 66, 8, 2), GalleryWay = Floor(3, 120, 66, 8, 2), BowWay = Floor(3, 136, 53, 2, 7),
        BarracksWay = Floor(3, 76, 66, 14, 2), TreasuryWay = Floor(3, 39, 66, 17, 2), LockWay3 = Floor(3, 80, 44, 8, 2),
        NorthTrench = Pit(3, 128, 62, 18, 2), SouthTrench = Pit(3, 128, 70, 18, 2), MillPit = Pit(3, 98, 60, 2, 2), MillEastChasm = Pit(3, 111, 70, 4, 5), MillWestChasm = Pit(3, 103, 70, 4, 5);

    // B4: the Hammerer's floor, and the dark maze under the mill
    public static readonly Area Steps4 = Floor(4, 66, 44, 20, 10), Maze = Floor(4, 98, 58, 50, 18), Catacomb = Floor(4, 46, 77, 20, 14), HammerCrypt = Floor(4, 48, 60, 14, 11),
        Slabs = Floor(4, 20, 77, 22, 14), HammerTomb = Floor(4, 2, 76, 14, 15), StepsDown4 = Floor(4, 46, 37, 12, 9),
        MazeWay = Floor(4, 86, 47, 38, 2), MazeWayDown = Floor(4, 122, 49, 2, 9), MazeExit = Floor(4, 72, 74, 26, 2), ShortWay = Floor(4, 70, 54, 2, 27), CatacombWay = Floor(4, 66, 79, 4, 2),
        HammerCryptWay = Floor(4, 54, 71, 2, 6), SlabsWay = Floor(4, 42, 83, 4, 2), HammerWay = Floor(4, 16, 83, 4, 2), StepsWay4 = Floor(4, 58, 44, 8, 2),
        SlabPit = Pit(4, 24, 77, 14, 14);

    // B5: the king's floor, and the bone pit under the slabs
    public static readonly Area Steps5 = Floor(5, 46, 44, 14, 10), Ossuary = Floor(5, 71, 36, 18, 15), KingsGrave = Floor(5, 68, 7, 24, 20), BonePit = Floor(5, 22, 75, 18, 17),
        KingsWay = Floor(5, 60, 47, 11, 2), GraveWay = Floor(5, 79, 27, 2, 9), PitWay = Floor(5, 40, 83, 13, 2), PitWayUp = Floor(5, 51, 54, 2, 29),
        Grave = Pit(5, 74, 8, 12, 4);

    // the niches with a small chest in the walls of B1, B2 and B5
    public static readonly Area VigilNiche = Floor(1, 114, 67, 3, 3), BridgeNiche = Floor(2, 19, 64, 3, 4), PitNiche = Floor(5, 19, 81, 3, 4), OssuaryNiche = Floor(5, 89, 41, 3, 4);

    /// <summary>The solid islands over the pit of the cracked slabs.</summary>
    public static readonly Area[] Islands = [SlabPit.Part(9, 5, 3, 3), SlabPit.Part(3, 6, 3, 3)];

    /// <summary>The slabs from bank to island to bank.</summary>
    public static readonly Area[] Spans = [SlabPit.Part(12, 5, 2, 2), SlabPit.Part(6, 6, 3, 2), SlabPit.Part(0, 7, 3, 2)];

    /// <summary>The belt, and the hole in the wall that it runs through: bones pass there, Link does not.</summary>
    public static readonly Area Belt = Mill.Part(2, 2, 12, 1), BeltHole = Mill.Part(10, 2, 2, 1);

    private static Area On(int level, int x, int y, int width, int height) => new(x + Levels[level - 1].ShiftX, y + Levels[level - 1].ShiftY, width, height);

    private static Area Floor(int level, int x, int y, int width, int height)
    {
        s_floors.Add(On(level, x, y, width, height));
        return s_floors[^1];
    }

    private static Area Pit(int level, int x, int y, int width, int height)
    {
        s_pits.Add(On(level, x, y, width, height));
        return s_pits[^1];
    }

    // ---- its rooms

    /// <summary>One of the rooms of its grid.</summary>
    public static RoomId Part(int column, int row) => Trial.All.First(one => one.Pendant == Pendant.Power).At(1 + column, 1 + row);

    /// <summary>The floor that a room is of; null: none of the crypt.</summary>
    public static Level LevelOf(RoomId? room)
    {
        if (room is not { } id) return null;
        int column = ((int)id & 15) - 1, row = ((int)id >> 4 & 15) - 1;
        return column >= 0 && row >= 0 && Part(column, row) == id ? LevelAt(column * PartSize, row * PartSize) : null;
    }

    /// <summary>The floor at a tile of the plan.</summary>
    public static Level LevelAt(double x, double y) => Array.Find(Levels, one => one.Has((int)Math.Floor(x / PartSize), (int)Math.Floor(y / PartSize)));

    public static bool IsPart(RoomId? room) => LevelOf(room) != null;

    /// <summary>The room under a room, or over it: the same place of the next floor. Null: there is none.</summary>
    public static (int Column, int Row)? Beside(Level level, int column, int row, int to)
    {
        var other = Array.Find(Levels, one => one.Number == to);
        if (other == null) return null;
        (column, row) = (column + (other.ShiftX - level.ShiftX) / PartSize, row + (other.ShiftY - level.ShiftY) / PartSize);
        return other.Has(column, row) ? (column, row) : null;
    }

    /// <summary>World pixels of the plan's top left.</summary>
    public static int Left => Game.World.Rooms.WorldX(Part(0, 0), 0);
    public static int Top => Game.World.Rooms.WorldY(Part(0, 0), 0);

    // ---- what is at a tile of 8 pixels

    private enum Ground : byte { Wall, Floor, Pit }

    private static readonly Ground[,] s_ground = new Ground[2 * Across * PartSize, 2 * Down * PartSize];

    /// <summary>The slanted corners.</summary>
    public static IReadOnlyList<Cut> Cuts { get; private set; } = [];

    /// <summary>Reads the plan, with the walls that stand inside its rooms and the slanted ones in their corners.</summary>
    public static void Lay(IEnumerable<Area> walls, IReadOnlyList<Cut> cuts)
    {
        Cuts = cuts;
        foreach (var floor in s_floors) Fill(floor, Ground.Floor);
        foreach (var pit in s_pits) Fill(pit, Ground.Pit);
        foreach (var island in Islands) Fill(island, Ground.Floor);
        foreach (var wall in walls) Fill(wall, Ground.Wall);
        foreach (var line in cuts.SelectMany(cut => cut.Lines(2)))
            for (int x = line.X; x < line.Right; x++) s_ground[x, line.Y] = Ground.Wall;
        // the way out, down to the door that the game draws in the lowest wall
        Fill(new Area(EntranceWay.X, Entrance.Bottom - 1, 2, 2), Ground.Floor);
        for (int x = 0; x < 4; x++) s_ground[2 * EntranceWay.X + x, 2 * Entrance.Bottom + 1] = Ground.Wall;
    }

    private static void Fill(Area area, Ground with)
    {
        for (int y = 2 * area.Y; y < 2 * area.Bottom; y++)
        for (int x = 2 * area.X; x < 2 * area.Right; x++) s_ground[x, y] = with;
    }

    private static Ground At(int x, int y) => x < 0 || y < 0 || x >= s_ground.GetLength(0) || y >= s_ground.GetLength(1) ? Ground.Wall : s_ground[x, y];

    /// <summary>Floor at a tile of 8 pixels of the plan, or a hole in it.</summary>
    public static bool IsFloor(int x, int y) => At(x, y) != Ground.Wall;

    /// <summary>A hole at a tile of 8 pixels of the plan.</summary>
    public static bool IsPit(int x, int y) => At(x, y) == Ground.Pit;
}
