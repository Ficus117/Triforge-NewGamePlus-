using Triforge.Api;

namespace NewGamePlus.Power;

/// <summary>The crypt's rooms as Triforge has them: fifteen parts of one large room, and what the game itself does in them (chests, pots, the way out).</summary>
internal static class CryptRooms
{
    private const RoomId Look = (RoomId)0x57;    // a room of the Skull Woods
    private const int Part = 64;                 // (tiles of 8 pixels)
    private const AreaId Cemetery = (AreaId)0x54;

    // The game draws the way out in the lowest wall of the middle part: the door, and the edge where Link leaves.
    private static readonly Area s_way = new(2 * 79 - 1, 187, 6, 5);

    /// <summary>Where the chests stand (tiles of 16 pixels).</summary>
    public static readonly Area[] Chests = [new(58, 62, 1, 1), new(30, 40, 1, 1), new(86, 61, 2, 2)];

    private static readonly (int X, int Y)[] s_pots =
    [
        (75, 90), (84, 90), (70, 73), (89, 73), (45, 61), (60, 72), (22, 61), (22, 72), (17, 52), (34, 52), (119, 60), (119, 74),
        (124, 64), (141, 69), (124, 52), (141, 52), (65, 77), (46, 90), (65, 90), (41, 90), (2, 90), (16, 76), (71, 50), (88, 50), (69, 26), (90, 26),
    ];

    public static void Make(Trial trial, ModContext context)
    {
        var look = Game.World.Rooms[Look].Definition;
        for (int row = 0; row < CryptPlan.Down; row++)
        for (int column = 0; column < CryptPlan.Across; column++)
        {
            var room = new RoomDefinition { Layout = RoomLayout.OneRoom, Floor1 = 0, Floor2 = 0 };
            room.CopyLookFrom(look);
            (room.Tag1, room.Tag2) = (RoomTag.None, RoomTag.None);
            room.PitsHurt = true;
            Fill(room, column, row);
            trial.Add(1 + column, 1 + row, room, -1);
        }
        Game.World.Rooms.SetBigRoom(CryptPlan.First, CryptPlan.Across, CryptPlan.Down);
        var first = Game.World.Rooms[CryptPlan.Part(2, 2)];
        trial.SetEntrance(first, 15, 26, MusicTrack.DarkWorldDungeon, Cemetery, 25, 15);
        for (int i = 0; i < CryptPlan.Across * CryptPlan.Down; i++) Game.World.Rooms[CryptPlan.Part(i % CryptPlan.Across, i / CryptPlan.Across)].Exit = first.Exit;
        for (int i = 0; i < CryptPlan.Across * CryptPlan.Down; i++)
            Game.World.Tiles.RecolorInRoom(CryptPlan.Part(i % CryptPlan.Across, i / CryptPlan.Across), 0, 0, 8 * Part, 8 * Part, Cold);
        Game.Events.World.RoomDrawn.Subscribe(e => Paint(e.Room));
    }

    // The woods' green floor turns to blue slate and its brown walls to grey stone; gold and red stay, which are the chests and the pots.
    private static uint Cold(uint color)
    {
        int red = (int)(color & 255), green = (int)(color >> 8 & 255), blue = (int)(color >> 16 & 255);
        int most = Math.Max(red, Math.Max(green, blue)), least = Math.Min(red, Math.Min(green, blue));
        if (most > 150 && most - least > 110 || red > 2 * green && red > 2 * blue) return color;
        double light = (3 * red + 5 * green + blue) / 9.0;
        var (r, g, b) = green >= red ? (0.66, 0.78, 1.08) : (0.86, 0.84, 1.0);
        return color & 0xff000000 | (uint)Math.Min(255, light * b) << 16 | (uint)Math.Min(255, light * g) << 8 | (uint)Math.Min(255, light * r);
    }

    private static void Fill(RoomDefinition room, int column, int row)
    {
        bool IsIn(double x, double y) => (int)x / CryptPlan.PartSize == column && (int)y / CryptPlan.PartSize == row;
        void Chest(Area place, RoomObject made, RoomChest holds)
        {
            if (!IsIn(place.X, place.Y)) return;
            room.Objects[2].Add(made);
            room.Chests.Add(holds);
        }
        int X(Area place) => 2 * (place.X % CryptPlan.PartSize);
        int Y(Area place) => 2 * (place.Y % CryptPlan.PartSize);
        Chest(Chests[0], RoomObject.Chest(X(Chests[0]), Y(Chests[0])), new RoomChest(ReceiptId.Map));
        Chest(Chests[1], RoomObject.Chest(X(Chests[1]), Y(Chests[1])), new RoomChest(ReceiptId.Compass));
        Chest(Chests[2], RoomObject.BigChest(X(Chests[2]), Y(Chests[2])), new RoomChest(ReceiptId.TitansMitt, IsBig: true));
        foreach (var (x, y) in s_pots)
            if (IsIn(x, y)) room.Objects[2].Add(RoomObject.Pot(2 * (x % CryptPlan.PartSize), 2 * (y % CryptPlan.PartSize)));
        if (!IsIn(79, 90)) return;
        room.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.Normal));
        room.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.ExitToOverworld));
    }

    // Everything but what the game itself has drawn there.
    private static void Paint(Room room)
    {
        for (int row = 0; row < CryptPlan.Down; row++)
        for (int column = 0; column < CryptPlan.Across; column++)
        {
            if (CryptPlan.Part(column, row) != room.Id) continue;
            for (int y = 0; y < Part; y++)
            for (int x = 0; x < Part; x++)
                if (!IsGames(column * Part + x, row * Part + y)) room.SetDrawnTile(x, y, CryptWalls.At(column * Part + x, row * Part + y));
        }
    }

    private static bool IsGames(int x, int y) => s_way.Contains(x, y) || Array.Exists(Chests, chest => chest.Contains(x / 2.0, y / 2.0) && y < 2 * chest.Y + (chest.Width > 1 ? 3 : 2)) ||
        Array.Exists(s_pots, pot => pot.X == x / 2 && pot.Y == y / 2);
}
