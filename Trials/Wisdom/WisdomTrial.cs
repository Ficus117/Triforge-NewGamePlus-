using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>
/// The Trial of Wisdom: a temple of water behind the dam, opened by the Pendant of Wisdom. Three basins share one fixed amount
/// of water; levers move it, ice holds it. Eleven rooms, and Nautyrax at the end.
/// </summary>
internal sealed class WisdomTrial
{
    private const int DamTileX = 23, DamTileY = 16;    // (of its area, before the dam's door)

    private readonly ModFileData _file;
    private readonly Waters _waters;
    private readonly Temple _temple;
    private readonly DamDoor _door;
    private readonly List<TrialRoom> _rooms;
    private readonly NautyraxRoom _boss;
    private EntranceId _back, _drainEntrance;

    public WisdomTrial(ModContext context, Adventure adventure, TrialHeart heart)
    {
        _file = context.FileData;
        var trial = new Trial(context, adventure, heart, Pendant.Wisdom);
        _waters = new Waters(context.FileData, () => adventure.Plus);
        _temple = new Temple(context, trial);
        // (the game counts keys, maps and compasses only for the dungeons it knows)
        Func<bool> Gives(ReceiptId item, Action<ModDungeon> count) => () =>
        {
            if (!Game.Link.Receive(item)) return false;
            count(trial.Dungeon);
            return true;
        };

        var stair = new StairRoom(_temple, trial.At(7, 4), () => Passage.Go(_back, SoundEffect.StairsUp));
        var cisterns = new CisternRoom(_temple, trial.At(7, 3));
        var hall = new HallRoom(_temple, trial.At(7, 2), _waters, () => _drainEntrance);
        var west = new WestBasin(context, _temple, trial.At(6, 2), _waters, new TrialChest(_temple, "Map", Gives(ReceiptId.Map, dungeon => dungeon.HasMap = true)));
        var north = new NorthBasin(context, _temple, trial.At(7, 1), _waters);
        var east = new EastBasin(context, _temple, trial.At(8, 2), _waters, new TrialChest(_temple, "Compass", Gives(ReceiptId.Compass, dungeon => dungeon.HasCompass = true)));
        var ice = new IceRoom(context, _temple, trial.At(8, 1), new TrialChest(_temple, "SmallKey", Gives(ReceiptId.SmallKey, dungeon => dungeon.Keys++)));
        var guard = new GuardRoom(_temple, trial.At(6, 1), new TrialChest(_temple, "BigKey", Gives(ReceiptId.BigKey, dungeon => dungeon.HasBigKey = true)));
        var study = new StudyRoom(_temple, trial.At(9, 2), HallRoom.Pearl, GivePearl);
        var drain = new DrainRoom(_temple, trial.At(7, 5));
        var boss = _boss = new NautyraxRoom(context, _temple, trial.At(7, 6), trial, () => adventure.Hardness, () => Passage.Go(_back, SoundEffect.StairsUp));
        _rooms = [stair, cisterns, hall, west, north, east, ice, guard, study, drain, boss];

        Way.Join(stair.ToCisterns, cisterns.Door);
        Way.Join(cisterns.ToHall, hall.ToCisterns);
        Way.Join(hall.Basins[(int)Basin.West], west.Door);
        Way.Join(hall.Basins[(int)Basin.North], north.Door);
        Way.Join(hall.Basins[(int)Basin.East], east.Door);
        Way.Join(north.ToIce, ice.Door);
        Way.Join(west.ToGuard, guard.Way);
        Way.Join(east.ToStudy, study.Way);
        Way.Join(drain.ToBoss, boss.ToDrain);
        Way.Join(drain.Up, hall.Seal);
        foreach (var room in _rooms)
        {
            room.Build();
            trial.Dungeon.AddRoom(room.Id, room == drain || room == boss ? -1 : 0);
        }
        trial.Dungeon.BossRoom = boss.Id;
        trial.SetEntrance(Game.World.Rooms[stair.Id], 8, 11, MusicTrack.LightWorldDungeon, AreaId.Dam, DamTileX, DamTileY);
        _back = Game.World.Entrances.Add(RoomId.Dam, DamDoor.TileX, DamDoor.TileY, DungeonId.None, MusicTrack.Cave);
        _drainEntrance = Game.World.Entrances.Add(drain.Id, 8, 11, trial.Dungeon.DungeonId, MusicTrack.LightWorldDungeon);
        _door = new DamDoor(trial, _temple, () => adventure.IsPlus, () => trial.Entrance);
        Game.Events.Sprites.Damaging.Subscribe(boss.Struck, HandlerOrder.Last);
        Game.Events.Player.Damaging.Subscribe(boss.Strikes);
        Game.Ui.Hud.Add("NewGamePlus.Nautyrax", "Nautyrax' health", boss.DrawHud);
        Game.Events.World.RoomEntered.Subscribe(_ =>
        {
            if (Here is not { } room) return;
            // (his last heart and the mirror take him back to the way he came in by, and to the game each room's way is one)
            if ((int)trial.Entrance <= byte.MaxValue) Game.Memory.which_entrance = (byte)trial.Entrance;
            room.Entered();
        });
    }

    private static bool GivePearl()
    {
        if (!Game.Link.ReceivePicture(Props.Pearl)) return false;
        Words.Say("You found the Tide Pearl!\nFar away, a seal stirs\nin the hall.");
        return true;
    }

    /// <summary>For a saved state.</summary>
    public void Keep() => Grip.Keep(_file);

    private TrialRoom Here => _rooms.FirstOrDefault(room => room.IsHere);

    /// <summary>Another game file, a new adventure, a saved state.</summary>
    public void Forget()
    {
        _waters.Forget();
        _temple.Forget();
        Passage.Forget();
        Grip.Forget(_file);
        CountKeys();
        Here?.Entered();
    }

    // The keys go by what was done in this adventure: the next one begins without them, and the last one has them again.
    private void CountKeys()
    {
        var dungeon = _temple.Dungeon;
        bool Has(string deed) => _temple.HasDone(deed);
        int keys = Has("SmallKey") && !Has("GuardDoor") ? 1 : 0;
        if (dungeon.Keys != keys) dungeon.Keys = keys;
        if (dungeon.HasBigKey != Has("BigKey")) dungeon.HasBigKey = Has("BigKey");
        if (dungeon.HasMap != Has("Map")) dungeon.HasMap = Has("Map");
        if (dungeon.HasCompass != Has("Compass")) dungeon.HasCompass = Has("Compass");
    }

    public void Update()
    {
        WaterPicture.Beat++;
        _temple.Update();
        _door.Update();
        if (Here is { } room)
        {
            room.Update();
            room.Draw();
            _boss.DrawInk();
        }
        Passage.Update();
    }
}
