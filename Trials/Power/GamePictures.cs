using Triforge.Api;

namespace NewGamePlus.Power;

/// <summary>
/// The original game's own objects that the crypt uses: its doors, floor switch, blocks, belt, keys and the like. They are
/// made from the player's own game data as they are first needed; the mod holds no copy of them.
/// </summary>
internal sealed class GamePictures
{
    private const RoomId Look = CryptRooms.Look;
    private const int DoorLong = 32, DoorDeep = 24, Tile = 16;
    private const int DoorFrames = 4;

    private ModImage _switch, _block, _sunkBlock, _crystal, _belt, _slab, _spikes, _keys, _gravestone, _crackedWall;
    private readonly Dictionary<(RoomDoorType, Facing), ModImage> _doors = [];

    /// <summary>A door of Ganon's Tower in a wall on that side, from open (nothing of it) to shut.</summary>
    public ModImage Door(RoomDoorType type, Facing side)
    {
        if (_doors.TryGetValue((type, side), out var made)) return made;
        // the game has them in the north and in the west wall; the other two are the same ones turned over
        bool isAcross = side is Facing.Up or Facing.Down;
        // (the west wall has no picture of the big key's door: the crypt has none there)
        var room = Empty();
        room.Doors[1].Add(new RoomDoor(isAcross ? Facing.Up : Facing.Left, 1, type));
        var drawing = Game.Graphics.RoomDrawing(room);
        var shut = isAcross ? drawing.Picture(30, 4, DoorLong / 8, DoorDeep / 8) : drawing.Picture(2, 31, DoorDeep / 8, DoorLong / 8);
        shut = Turned(shut, side == Facing.Right, side == Facing.Down);
        var frames = new ModImage[DoorFrames];
        for (int i = 0; i < DoorFrames; i++)
        {
            int shown = DoorDeep * i / (DoorFrames - 1);    // it comes out of the wall it stands in
            var (x, y) = (side == Facing.Right ? DoorDeep - shown : 0, side == Facing.Down ? DoorDeep - shown : 0);
            frames[i] = isAcross
                ? ModImage.Compose(shut.Width, shut.Height, (shut, 0, y, shut.Width, shown, 0, y, false, false))
                : ModImage.Compose(shut.Width, shut.Height, (shut, x, 0, shown, shut.Height, x, 0, false, false));
        }
        return _doors[(type, side)] = ModImage.Strip(frames);
    }

    /// <summary>A wall that a bomb opens, in the west wall.</summary>
    public ModImage CrackedWall
    {
        get
        {
            if (_crackedWall != null) return _crackedWall;
            var room = Empty();
            room.Doors[1].Add(new RoomDoor(Facing.Left, 1, RoomDoorType.Bombable));
            var crack = Game.Graphics.RoomDrawing(room).Picture(2, 31, DoorDeep / 8, DoorLong / 8);
            var wall = Game.Graphics.Object(Look, (RoomObjectId)0x61, 0, 3).Image;
            return _crackedWall = ModImage.Compose(DoorLong, DoorLong, (wall, 0, 0, DoorLong, DoorLong, 0, 0, false, false), (crack, 0, 0, DoorDeep, DoorLong, DoorLong - DoorDeep, 0, false, false));
        }
    }

    /// <summary>The switch in the floor that the game hides under pots: up, and held down.</summary>
    public ModImage Switch => _switch ??= Pressed(Tiles(0xD0B, 0xD1B, 0x4D0B, 0x4D1B));

    /// <summary>The block the Hookshot holds on to.</summary>
    public ModImage Block => _block ??= Game.Graphics.Object(Look, (RoomSingleObject)0x34).Image;

    /// <summary>A block sunk into the floor.</summary>
    public ModImage SunkBlock => _sunkBlock ??= Tiles(0x90D, 0x91D, 0x490D, 0x491D);

    /// <summary>The crystal switch: red, blue.</summary>
    public ModImage Crystal
    {
        get
        {
            if (_crystal != null) return _crystal;
            var red = Game.Sprites[SpriteId.CrystalSwitch].Pictures.Frame(0).Image;
            return _crystal = ModImage.Strip(red, red.Recolor(c => c & 0xFF00FF00 | (c & 0xFF) << 16 | c >> 16 & 0xFF));
        }
    }

    /// <summary>The conveyor belt to the east, then to the west, each in the steps of its movement.</summary>
    public ModImage Belt
    {
        get
        {
            if (_belt != null) return _belt;
            var frames = new List<ModImage>();
            var belt = Game.Graphics.RoomPicture(Look, 28, 20, 2, 2);    // (a piece of the belts in that very room)
            foreach (bool isBack in new[] { false, true })
            {
                var tile = Turned(belt, isBack, false);
                for (int i = 0; i < Tile; i += 2)
                    frames.Add(i == 0 ? tile : ModImage.Compose(Tile, Tile, (tile, 0, 0, Tile - i, Tile, i, 0, false, false), (tile, Tile - i, 0, i, Tile, 0, 0, false, false)));
            }
            return _belt = ModImage.Strip([.. frames]);
        }
    }

    /// <summary>A cracked floor: the four parts of its 32 by 32 pixels.</summary>
    public ModImage Slab
    {
        get
        {
            if (_slab != null) return _slab;
            var room = Empty();
            room.Floor1 = CryptRooms.Floor;
            var floor = Game.Graphics.RoomDrawing(room).Picture(28, 28, 4, 4);
            var cracks = Game.Graphics.Object(Look, RoomSpecialObject.BombFloor).Image;
            var whole = ModImage.Compose(2 * Tile, 2 * Tile, (floor, 0, 0, 2 * Tile, 2 * Tile, 0, 0, false, false), (cracks, 0, 0, 2 * Tile, 2 * Tile, 0, 0, false, false));
            return _slab = ModImage.Strip(whole.Crop(0, 0, Tile, Tile), whole.Crop(Tile, 0, Tile, Tile), whole.Crop(0, Tile, Tile, Tile), whole.Crop(Tile, Tile, Tile, Tile));
        }
    }

    /// <summary>The block of spikes that slides to and fro.</summary>
    public ModImage Spikes => _spikes ??= Game.Sprites[SpriteId.SpikeBlock].Pictures.Frame(0).Image;

    /// <summary>The small key, the big key.</summary>
    public ModImage Keys => _keys ??= ModImage.Strip(Square(Game.Items.ReceiptIcon(ReceiptId.SmallKey, true)), Square(Game.Items.ReceiptIcon(ReceiptId.BigKey, true)));

    /// <summary>A gravestone of the cemetery in the Light World, without the grass at its corners.</summary>
    public ModImage Gravestone
    {
        get
        {
            if (_gravestone != null) return _gravestone;
            var stone = Game.Graphics.AreaPicture((AreaId)0x14, 11, 20, 2, 2);
            return _gravestone = stone.Recolor(c => (c >> 8 & 0xFF) > Math.Max(c & 0xFF, c >> 16 & 0xFF) + 8 ? 0 : c);
        }
    }

    private static RoomDefinition Empty()
    {
        var room = new RoomDefinition { Layout = RoomLayout.OneRoom };
        room.CopyLookFrom(Game.World.Rooms[Look].Definition);
        return room;
    }

    // Four tiles of 8 by 8 as the console writes them: the left two, the right two.
    private static ModImage Tiles(ushort a, ushort b, ushort c, ushort d)
    {
        var drawing = Game.Graphics.RoomDrawing(Empty());
        var pixels = new uint[Tile * Tile];
        drawing.DrawTile(a, pixels, 0, Tile);
        drawing.DrawTile(b, pixels, 8 * Tile, Tile);
        drawing.DrawTile(c, pixels, 8, Tile);
        drawing.DrawTile(d, pixels, 8 * Tile + 8, Tile);
        return new ModImage(Tile, Tile, pixels);
    }

    // the same, darker, for while it is held down
    private static ModImage Pressed(ModImage up) => ModImage.Strip(up, up.Recolor(c => c & 0xFF000000 | (c >> 1 & 0x7F7F7F) + (c >> 3 & 0x1F1F1F)));

    private static ModImage Square(ModImage icon) => ModImage.Compose(Tile, Tile, (icon, 0, 0, icon.Width, icon.Height, (Tile - icon.Width) / 2, (Tile - icon.Height) / 2, false, false));

    private static ModImage Turned(ModImage picture, bool x, bool y) =>
        x || y ? ModImage.Compose(picture.Width, picture.Height, (picture, 0, 0, picture.Width, picture.Height, 0, 0, x, y)) : picture;
}
