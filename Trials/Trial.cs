using Triforge.Api;

namespace NewGamePlus;

/// <summary>A pendant, by the game's number. In New Game + each one is the key to a trial.</summary>
internal enum Pendant { Courage = 1, Power = 2, Wisdom = 3 }

/// <summary>
/// One of the three trials: a dungeon of New Game + that the game itself doesn't have, opened by a pendant. None of them is
/// needed for Ganon. What is the same for all of them is here: the dungeon with its keys, the numbers of its rooms, the
/// pendant, the way in and out, and the heart container at the end.
/// </summary>
internal sealed class Trial
{
    // Each has a bank of 256 rooms, 16 by 16. The same in every version: the game file keeps what Link did in a room by its number.
    private const int FirstBank = 0x3B;

    private const string Won = "Won", HeartTaken = "HeartTaken";
    private const int Outdoors = 8, Closing = 15;    // (the game's modules: loading the overworld, the circle that closes)

    private readonly Adventure _adventure;
    private readonly TrialHeart _heart;
    private EntranceId? _entrance;

    /// <summary>The trials there are.</summary>
    public static readonly List<Trial> All = [];

    public Trial(ModContext context, Adventure adventure, TrialHeart heart, Pendant pendant)
    {
        (_adventure, _heart, Pendant) = (adventure, heart, pendant);
        Dungeon = context.CreateDungeon("Trial" + pendant);
        Dungeon.Name = "Trial of " + pendant;
        All.Add(this);
    }

    public Pendant Pendant { get; }

    /// <summary>Its small keys, its big key, its map and its compass.</summary>
    public ModDungeon Dungeon { get; }

    /// <summary>Link has the pendant that opens it, and this is a New Game +.</summary>
    public bool IsOpen => _adventure.IsPlus && DungeonPrize.Pendant((int)Pendant).Has;

    /// <summary>Its boss was beaten in this adventure.</summary>
    public bool IsWon => HasDone(Won);

    /// <summary>Something was done in it for good: see <see cref="Do"/>.</summary>
    public bool HasDone(string deed) => _adventure.HasDone(Pendant + "." + deed);

    /// <summary>
    /// Something is done in it for good (a bell rung, a puzzle solved): kept with the game file, and gone as the next adventure
    /// begins. Chests, keys, pots and the doors of the game's kind are kept by Triforge, and need none.
    /// </summary>
    public void Do(string deed) => _adventure.Do(Pendant + "." + deed);

    /// <summary>Link is in it.</summary>
    public bool IsHere => Game.World.IsIndoors && Dungeon.IsCurrent;

    /// <summary>
    /// The number of one of its rooms, by its place on the grid: 0 to 15 across and down. Link walks from one into the next on
    /// the grid. Not 0, 0: a new room whose number ends in 00 is not kept right by Triforge.
    /// </summary>
    public RoomId At(int column, int row) => column == 0 && row == 0
        ? throw new ArgumentException("the first room of a bank can't be used")
        : Game.World.Rooms.NewId(FirstBank + (int)Pendant, column, row);

    /// <summary>A room of it, as it is made; it is on the dungeon's map.</summary>
    public Room Add(int column, int row, RoomDefinition room, int floor = 0)
    {
        var added = Game.World.Rooms[At(column, row)];
        added.Set(room);
        Dungeon.AddRoom(added.Id, floor);
        return added;
    }

    /// <summary>
    /// The way in: the room and the tile (16 pixels) where Link comes in, and after his last heart too. And the way out of that
    /// room: the area and the tile where he stands then. The floor: 0 is the first above the ground, -1 the one under it.
    /// </summary>
    public void SetEntrance(Room room, int tileX, int tileY, MusicTrack music, AreaId area, int outTileX, int outTileY, int floor = 0)
    {
        _entrance = Game.World.Entrances.Add(room.Id, tileX, tileY, Dungeon.DungeonId, music);
        if (Game.World.Entrances[_entrance.Value] is { } way) way.Floor = floor;
        room.Exit = Game.World.Exits.Add(area, outTileX, outTileY);
    }

    /// <summary>The same entrance for a door of the overworld.</summary>
    public EntranceId Entrance => _entrance ?? throw new InvalidOperationException("no entrance yet");

    /// <summary>Takes Link in, from outdoors.</summary>
    public void Enter() => Game.World.EnterEntrance(Entrance);

    /// <summary>
    /// Takes him from one of its rooms into another, onto a tile, without a door. Triforge makes an entrance for it that is the
    /// Desert Palace's: it gets this dungeon and its music, or the keys would be lost on the way.
    /// </summary>
    public void Move(RoomId room, int tileX, int tileY)
    {
        Game.World.Rooms.Enter(room, tileX, tileY);
        var way = Game.World.Entrances[(EntranceId)Game.Memory.which_entrance];
        if (way == null) return;
        (way.Dungeon, way.Music) = (Dungeon.DungeonId, Game.World.Entrances[Entrance].Music);
    }

    /// <summary>After <see cref="Move"/>, once he is there: after his last heart he comes in where the trial begins.</summary>
    public void Settle() => Game.Memory.which_entrance = (byte)Entrance;

    /// <summary>Takes him out again, from any of its rooms, by the way out of the room he is in (or else to where he came in).</summary>
    public void Leave()
    {
        if (!IsHere || !Game.World.IsPlaying && Game.World.Module != GameModule.Dungeon) return;
        var memory = Game.Memory;
        (memory.saved_module_for_menu, memory.main_module_index, memory.submodule_index, memory.subsubmodule_index) = (Outdoors, Closing, 0, 0);
    }

    /// <summary>
    /// The boss is beaten: the trial is won, and its heart container falls where Link can take it (world pixels). With all the
    /// hearts there are, it is 300 rupees. Also for a boss's room that Link comes back to without having taken it.
    /// </summary>
    public void GiveHeart(int x, int y)
    {
        Do(Won);
        if (!HasDone(HeartTaken)) _heart.Fall(x, y, () => Do(HeartTaken));
    }

    /// <summary>The boss is beaten, but its heart container was left there.</summary>
    public bool HasHeartLeft => IsWon && !HasDone(HeartTaken);
}
