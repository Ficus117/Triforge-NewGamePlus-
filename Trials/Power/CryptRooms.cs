using System.Text.Json;
using Triforge.Api;

namespace NewGamePlus.Power;

/// <summary>
/// The crypt's rooms as Triforge has them: fifteen parts of one large room. They were built in the GD Editor; what the mod
/// has of them is the numbers and places of their pieces (Content/power/rooms.json), which the game draws with its own.
/// </summary>
internal static class CryptRooms
{
    public const RoomId Look = (RoomId)0x7B;       // a room of Ganon's Tower
    private const RoomId Dwellers = (RoomId)0x57;   // one of the Skull Woods: the pictures of its enemies
    public const int Floor = 1, Abyss = 14;        // (patterns of the two layers' floors)

    /// <summary>Where the chests stand (tiles of 16 pixels).</summary>
    public static readonly Area[] Chests = [new(58, 62, 1, 1), new(30, 40, 1, 1), new(86, 61, 2, 2)];

    private static readonly RoomChest[] s_contents = [new(ReceiptId.Map), new(ReceiptId.Compass), new(ReceiptId.TitansMitt, IsBig: true)];

    // What the pots hide, one after the other.
    private static readonly RoomSecretKind[] s_hidden =
        [RoomSecretKind.Heart, RoomSecretKind.SmallMagic, RoomSecretKind.Arrows, RoomSecretKind.Heart, RoomSecretKind.Bomb, RoomSecretKind.BlueRupee];

    private static Area[] s_solid = [];

    /// <summary>A statue or a chest stands at a tile of the plan.</summary>
    public static bool IsTaken(double x, double y) => Array.Exists(s_solid, one => one.Contains(x, y)) || Array.Exists(Chests, one => one.Contains(x, y));

    public static void Make(Trial trial, ModContext context)
    {
        using var file = JsonDocument.Parse(File.ReadAllText(context.PathOf("Content/power/rooms.json")));
        s_solid = [.. file.RootElement.GetProperty("solid").EnumerateArray().Select(a => new Area(a[0].GetInt32(), a[1].GetInt32(), a[2].GetInt32(), a[3].GetInt32()))];
        int pots = 0;
        var parts = file.RootElement.GetProperty("rooms");
        var (look, dwellers) = (Game.World.Rooms[Look].Definition, Game.World.Rooms[Dwellers].Definition);
        for (int row = 0; row < CryptPlan.Down; row++)
        for (int column = 0; column < CryptPlan.Across; column++)
        {
            var room = new RoomDefinition { Layout = RoomLayout.OneRoom };
            room.CopyLookFrom(look);
            (room.SpriteGraphics, room.Floor1, room.Floor2) = (dwellers.SpriteGraphics, Floor, Abyss);
            (room.Tag1, room.Tag2) = (RoomTag.None, RoomTag.None);
            room.PitsHurt = true;
            Fill(room, parts[row * CryptPlan.Across + column]);
            foreach (var pot in room.Objects.SelectMany(layer => layer).Where(IsPot).ToList())
                room.Secrets.Add(new RoomSecret(pot.X, pot.Y, s_hidden[pots++ % s_hidden.Length]));
            for (int i = 0; i < Chests.Length; i++)
                if (Chests[i].X / CryptPlan.PartSize == column && Chests[i].Y / CryptPlan.PartSize == row) room.Chests.Add(s_contents[i]);
            if ((column, row) == (2, 2))
            {
                room.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.Normal));
                room.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.ExitToOverworld));
            }
            trial.Add(1 + column, 1 + row, room, -1);
        }
        Game.World.Rooms.SetBigRoom(CryptPlan.First, CryptPlan.Across, CryptPlan.Down);
        var first = Game.World.Rooms[CryptPlan.Part(2, 2)];
        trial.SetEntrance(first, 15, 26, MusicTrack.DarkWorldDungeon, Tomb.Place, Tomb.X, Tomb.Y + 2);
        for (int i = 0; i < CryptPlan.Across * CryptPlan.Down; i++) Game.World.Rooms[CryptPlan.Part(i % CryptPlan.Across, i / CryptPlan.Across)].Exit = first.Exit;
    }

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
