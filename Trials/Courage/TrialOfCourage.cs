using Triforge.Api;
using Triforge.Modding;

namespace NewGamePlus;

/// <summary>
/// The Trial of Courage: islands in the sky over Death Mountain, where the wind carries Link, pushes him and moves what stands in its
/// way. The Pendant of Courage opens it. Bells in the east and in the west, the Gale Feather under the court, and the storm
/// serpent Galemaw at the top.
/// </summary>
internal sealed class TrialOfCourage
{
    private const int FallFrames = 26;
    private const string Kept = "CourageNow";
    private const int Look = 0x77;    // (the Tower of Hera: the room whose colors the game's own sprites have here)

    private readonly SkyBackdrop _sky = new();
    private readonly WindStone _stone;
    private readonly Galemaw _galemaw;
    private readonly Dictionary<RoomId, SkyRoom> _byId = new();
    private readonly ModImage _fog = Fog();
    private bool _isPainted, _isReady;
    private double _fogWide = 1;
    private int _falling;

    public TrialOfCourage(ModContext context, Adventure adventure, TrialHeart heart)
    {
        Current = this;
        Trial = new Trial(context, adventure, heart, Pendant.Courage);
        Wind = new Wind();
        context.RegisterSprite(Wind);
        Flight = new Flight(context, this);
        Feather = new GaleFeather(context, () => Here != null && Wind.ReachesLink ? (Wind.X, Wind.Y) : (0, 0));
        context.RegisterItem(Feather);
        _stone = new WindStone(Trial, adventure);
        var galemaw = _galemaw = CourageRooms.Make(this, adventure);
        Game.Ui.Hud.Add("NewGamePlus.Galemaw", "Galemaw's health", galemaw.DrawBar);
        foreach (var room in Rooms) Build(room);
        Trial.SetEntrance(Game.World.Rooms[Start.Id], 15, 24, MusicTrack.DeathMountain, WindStone.Area, WindStone.TileX, WindStone.TileY);
        Game.Events.Input.Read.Subscribe(ButtonA.InputRead, HandlerOrder.Last);
        Game.Events.World.RoomEntered.Subscribe(_ => Enter());
        Game.Events.World.RoomReady.Subscribe(_ => Ready());
        Game.Events.Game.StateLoaded.Subscribe(_ =>
        {
            if (Here is not { } room) return;
            Enter();
            _isReady = true;
            Wind.Rise();
            Recall(room, context.FileData.Get(Kept, ""));
        });
        Game.Events.Player.FallHurting.Subscribe(fall =>
        {
            if (Here != null) fall.Amount = 16;
        });
    }

    /// <summary>The one there is.</summary>
    public static TrialOfCourage Current { get; private set; }

    public Trial Trial { get; }
    public Wind Wind { get; }
    public Flight Flight { get; }
    public GaleFeather Feather { get; }
    public List<SkyRoom> Rooms { get; } = [];
    public SkyRoom Start { get; set; }

    /// <summary>The room of it Link is in.</summary>
    public SkyRoom Here => Game.World.IsIndoors && Game.World.Room is { } id ? _byId.GetValueOrDefault(id) : null;

    private void Build(SkyRoom room)
    {
        var made = room.Definition;
        int graphics = made.SpriteGraphics;
        made.CopyLookFrom(Game.World.Rooms[(RoomId)Look].Definition);
        if (graphics != 0) made.SpriteGraphics = graphics;
        (made.Tag1, made.Tag2, made.Background, made.Effect) = (RoomTag.None, RoomTag.None, RoomBackground.Off, RoomEffect.None);
        room.Id = Trial.At(room.Column, room.Row);
        made.HoleDestination = room.Id;
        Trial.Add(room.Column, room.Row, made, room.Floor);
        _byId[room.Id] = room;
    }

    /// <summary>The islands' pictures, from the game's own ground: once the game data is there.</summary>
    public void Paint()
    {
        if (_isPainted) return;
        _isPainted = true;
        var tiles = Game.World.Tiles;
        foreach (var room in Rooms)
        {
            tiles.SetPictureInRoom(room.Id, 0, 0, SkyPainter.Paint(room.Map));
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++) tiles.SetInRoom(room.Id, x, y, Ground.Of(room.Map, x, y));
        }
    }

    private void Enter()
    {
        _isReady = false;
        if (Here is not { } room) return;
        (Wind.Way, Wind.Force) = (room.Way, room.Force);
        Wind.Stops = (x, y) => Stops(room, x, y);
        Prepare(room);
    }

    /// <summary>For a saved state: what changes in a room and is nowhere in the game's own memory.</summary>
    public void Keep(ModFileData data)
    {
        string kept = Here is { } room ? string.Join("|", room.Things.Select(thing => thing.Keep()).Prepend($"{Flight.Keep()}").Prepend($"{(int)Wind.Way}")) : "";
        if (data.Get(Kept, "") != kept) data.Set(Kept, kept);
    }

    private void Recall(SkyRoom room, string kept)
    {
        var parts = kept.Split('|');
        if (parts.Length != room.Things.Count + 2) return;
        Wind.Way = (Way)int.Parse(parts[0]);
        Flight.Recall(parts[1]);
        for (int i = 0; i < room.Things.Count; i++) room.Things[i].Recall(parts[i + 2]);
    }

    private static void Prepare(SkyRoom room)
    {
        if (room.HasSolidRim)
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
                if (Ground.IsPit(x * 8, y * 8)) Ground.Set(x, y, 1, 1, TileBehavior.Solid);
        foreach (var thing in room.Things) thing.Enter();
    }

    private void Ready()
    {
        if (Here is not { } room) return;
        _isReady = true;
        Prepare(room);    // (again: the game wrote the ground of the room since)
        Wind.Rise();
        foreach (var thing in room.Things) thing.Arrive();
        room.Arrived?.Invoke();
        Flight.Arrive();
    }

    private static bool Stops(SkyRoom room, int x, int y)
    {
        (x, y) = (x & 511, y & 511);
        return room.Map.IsBoulder(x >> 4, y >> 4) || room.Things.OfType<SailBoard>().Any(board => board.Stops(x, y));
    }

    public Func<int> KeysHeld { get; set; } = () => 0;

    /// <summary>At the end of each frame.</summary>
    public void Update()
    {
        _stone.Update();
        if (_galemaw.IsFar && Here != _galemaw.Room) _galemaw.Look(false);
        if (Here is not { } room) return;
        if (Game.World.Module is not (GameModule.Dungeon or GameModule.Interface or GameModule.GameOver)) return;
        bool isPlaying = _isReady && Game.World.IsPlaying;
        if (isPlaying)
        {
            LeadTheFall(room);
            if (Trial.Dungeon.Keys != KeysHeld()) Trial.Dungeon.Keys = KeysHeld();
            room.Blowing?.Invoke();
            foreach (var thing in room.Things) thing.Update();
        }
        _sky.Draw(Wind.X, Wind.Y);
        foreach (var thing in room.Things) thing.Draw();
        Wind.Show();
        if (room.IsFoggy) ShowFog();
    }

    // The game's own way down puts him a page too high in a mod's room when he falls in the upper part of one, so the trial leads
    // him itself: into the room under this one, at the same place, out of the air. Where that is can change while he is here.
    private void LeadTheFall(SkyRoom room)
    {
        if (Game.Link.State != LinkState.FallingIntoHole || room.Definition.PitsHurt)
        {
            _falling = 0;
            return;
        }
        if (++_falling != FallFrames) return;
        if (room == Start)
        {
            Trial.Leave();
            return;
        }
        if ((room.UnderNow?.Invoke() ?? room.Under) is not { } under)
        {
            Flight.Fall(room, 15, 24);
            return;
        }
        var (x, y) = under.Catch((Game.Link.X & 511) + 8 >> 4, (Game.Link.Y & 511) + 16 >> 4);
        Flight.Fall(under, x, y);
    }

    private void ShowFog()
    {
        _fogWide += 0.02;
        const double Scale = 5;
        double wide = Scale * (1 + Math.Sin(_fogWide) * 0.03);
        Game.Graphics.DrawWorld(_fog, 0, Game.Link.X + 8 - _fog.Width / 2, Game.Link.Y + 12 - _fog.Height / 2, new PictureStyle { Scale = wide, Priority = 3, InFront = true });
    }

    private static ModImage Fog()
    {
        const int Size = 160;
        var pixels = new uint[Size * Size];
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            double far = Math.Sqrt(Math.Pow(x - Size / 2 + 0.5, 2) + Math.Pow(y - Size / 2 + 0.5, 2));
            double thick = Math.Clamp((far - 8) / 9, 0, 1) * 0.94;
            pixels[y * Size + x] = Recolor.Rgb(200, 216, 232) & 0xffffff | (uint)(Math.Round(thick * 12) / 12 * 255) << 24;
        }
        return new ModImage(Size, Size, pixels);
    }
}
