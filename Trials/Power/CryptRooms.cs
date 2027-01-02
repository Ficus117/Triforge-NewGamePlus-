using System.Text.Json;
using Triforge.Api;

namespace NewGamePlus.Power;

/// <summary>
/// The crypt's rooms as Triforge has them: the parts of five large rooms, one for each floor. They were built in the GD Editor; what the mod
/// has of them is the numbers and places of their pieces (Content/power/rooms.json), which the game draws with its own.
/// </summary>
internal static class CryptRooms
{
    public const RoomId Look = (RoomId)0x7B;       // a room of Ganon's Tower
    private const RoomId Dwellers = (RoomId)0x57;   // one of the Skull Woods: the pictures of its enemies
    public const int Floor = 1, Abyss = 14;        // (patterns of the two layers' floors)

    /// <summary>A chest: where it stands (tiles of 16 pixels), what is in it, and its number among those of its room.</summary>
    internal sealed record Chest(Area Area, ReceiptId Item, int Number)
    {
        public bool IsOpen => Game.World.Rooms[CryptPlan.Part(Area.X / CryptPlan.PartSize, Area.Y / CryptPlan.PartSize)].IsChestOpened(Number);
    }

    public static IReadOnlyList<Chest> Chests { get; private set; } = [];

    // What the pots hide, one after the other.
    private static readonly RoomSecretKind[] s_hidden =
        [RoomSecretKind.Heart, RoomSecretKind.SmallMagic, RoomSecretKind.Arrows, RoomSecretKind.Heart, RoomSecretKind.Bomb, RoomSecretKind.BlueRupee];

    private static Area[] s_solid = [];

    /// <summary>The braziers that can be lit, and whether they burn from the start.</summary>
    public static (Area Area, bool IsLit)[] Braziers { get; private set; } = [];

    /// <summary>A statue or a chest stands at a tile of the plan.</summary>
    public static bool IsTaken(double x, double y) => Array.Exists(s_solid, one => one.Contains(x, y)) || Chests.Any(one => one.Area.Contains(x, y));

    public static void Make(Trial trial, ModContext context)
    {
        using var file = JsonDocument.Parse(File.ReadAllText(context.PathOf("Content/power/rooms.json")));
        var all = file.RootElement;
        s_solid = Areas(all.GetProperty("solid"));
        CryptPlan.Lay(Areas(all.GetProperty("walls")), [.. Areas(all.GetProperty("cuts")).Select(one => new Cut(one.X, one.Y, one.Width, one.Height))]);
        var chests = new List<Chest>();
        foreach (var one in all.GetProperty("chests").EnumerateArray())
        {
            var area = new Area(one[0].GetInt32(), one[1].GetInt32(), one[2].GetInt32(), one[2].GetInt32());
            chests.Add(new(area, Enum.Parse<ReceiptId>(one[3].GetString()), chests.Count(other => IsSamePart(other.Area, area))));
        }
        Chests = chests;
        Braziers = [.. all.GetProperty("torches").EnumerateArray().Select(t => (new Area(t[0].GetInt32(), t[1].GetInt32(), 1, 1), t[2].GetInt32() != 0))];
        var stairs = all.GetProperty("stairs").EnumerateArray().Select(s => (X: s[0].GetInt32(), Y: s[1].GetInt32(), To: s[2].GetInt32())).ToList();
        s_solid = [.. s_solid, .. stairs.Select(s => new Area(s.X, s.Y, 2, 2))];
        int pots = 0;
        var parts = all.GetProperty("rooms");
        var (look, dwellers) = (Game.World.Rooms[Look].Definition, Game.World.Rooms[Dwellers].Definition);
        foreach (var level in CryptPlan.Levels)
        {
            foreach (var (column, row) in level.Parts)
            {
                bool isHere(Area area) => area.X / CryptPlan.PartSize == column && area.Y / CryptPlan.PartSize == row;
                var room = new RoomDefinition { Layout = RoomLayout.OneRoom };
                room.CopyLookFrom(look);
                (room.SpriteGraphics, room.Floor1, room.Floor2) = (dwellers.SpriteGraphics, Floor, Abyss);
                (room.Tag1, room.Tag2) = (RoomTag.None, RoomTag.None);
                Fill(room, parts.GetProperty($"{column},{row}"));
                foreach (var pot in room.Objects.SelectMany(layer => layer).Where(IsPot).ToList())
                    room.Secrets.Add(new RoomSecret(pot.X, pot.Y, s_hidden[pots++ % s_hidden.Length]));
                foreach (var (area, isLit) in Braziers)
                    if (isHere(area)) room.Torches.Add(new RoomTorch(2 * (area.X % CryptPlan.PartSize), 2 * (area.Y % CryptPlan.PartSize), isLit));
                foreach (var chest in Chests)
                    if (isHere(chest.Area)) room.Chests.Add(new RoomChest(chest.Item, IsBig: chest.Area.Width > 1));
                // the holes lead to the room below, if there is one: the same place of it
                var below = CryptPlan.Beside(level, column, row, level.Number + 1);
                room.PitsHurt = below == null;
                if (below is { } under) room.HoleDestination = CryptPlan.Part(under.Column, under.Row);
                foreach (var stair in stairs)
                    if (isHere(new Area(stair.X, stair.Y, 2, 2)) && CryptPlan.Beside(level, column, row, stair.To) is { } to)
                        for (int i = 0; i < 4; i++) room.SetStairDestination(i, CryptPlan.Part(to.Column, to.Row));
                if (isHere(CryptPlan.Entrance))
                {
                    room.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.Normal));
                    room.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.ExitToOverworld));
                }
                trial.Add(1 + column, 1 + row, room, -level.Number);
            }
            Game.World.Rooms.SetBigRoom(CryptPlan.Part(level.Column, level.Row), level.Across, level.Down);
        }
        var (firstX, firstY) = (CryptPlan.EntranceWay.X, CryptPlan.Entrance.Bottom - 3);
        var first = Game.World.Rooms[CryptPlan.Part(firstX / CryptPlan.PartSize, firstY / CryptPlan.PartSize)];
        trial.SetEntrance(first, firstX % CryptPlan.PartSize, firstY % CryptPlan.PartSize, MusicTrack.DarkWorldDungeon, Tomb.Place, Tomb.X, Tomb.Y + 2, floor: -1);
        foreach (var (column, row) in CryptPlan.Levels.SelectMany(level => level.Parts)) Game.World.Rooms[CryptPlan.Part(column, row)].Exit = first.Exit;
    }

    private static bool IsSamePart(Area one, Area other) => one.X / CryptPlan.PartSize == other.X / CryptPlan.PartSize && one.Y / CryptPlan.PartSize == other.Y / CryptPlan.PartSize;

    private static Area[] Areas(JsonElement list) => [.. list.EnumerateArray().Select(a => new Area(a[0].GetInt32(), a[1].GetInt32(), a[2].GetInt32(), a[3].GetInt32()))];

    private static bool IsPot(RoomObject piece) => piece.SpecialId == RoomSpecialObject.Pot;

    // Each piece: its kind and number as the editor writes them ("1-C0"), its place (tiles of 8 pixels) and its size.
    private static void Fill(RoomDefinition room, JsonElement layers)
    {
        for (int layer = 0; layer < layers.GetArrayLength(); layer++)
            foreach (var piece in layers[layer].EnumerateArray())
            {
                string name = piece[0].GetString();
                int number = Convert.ToInt32(name[2..], 16), x = piece[1].GetInt32(), y = piece[2].GetInt32();
                room.Objects[layer].Add(name[0] switch
                {
                    '1' => new RoomObject((RoomObjectId)number, x, y, piece[3].GetInt32(), piece[4].GetInt32()),
                    '2' => new RoomObject((RoomSingleObject)number, x, y),
                    _ => new RoomObject((RoomSpecialObject)number, x, y),
                });
            }
    }
}
