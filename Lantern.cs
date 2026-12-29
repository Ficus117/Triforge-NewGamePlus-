using Triforge.Api;

namespace NewGamePlus;

/// <summary>The lamp burns green: it lights all around Link in the dark, and the torches it lights never go out again.</summary>
internal sealed class Lantern
{
    private const int FirstRadius = 64, RadiusPerLevel = 12;
    private const int Torches = 16, Lit = 0x8000, PlaceMask = 0x1FFF;    // (a torch as the game keeps it: its 8-pixel tile, twice, and whether it burns)
    private const double DarkPerFrame = 1 / 16.0;
    private const int LightInPicture = 64, Far = 1024;                   // (the lit circle's radius in its picture; the dark beyond it)
    private const float NightReach = 1.4f;                               // (the last of the light, to its radius: as in the picture)
    private const int TorchSize = 16;
    private const RoomId Ganons = 0;                                      // (his fight goes by torches that go out)

    private static readonly double[] s_darkness = [1, 0.5, 0.25, 0];      // (with so many torches lit, as the game brightens the room)

    private static readonly LightColor s_green = new(0.85f, 1.06f, 0.8f);

    private readonly record struct Torch(int Room, int X, int Y);    // (8-pixel tiles from the room's top left)

    private readonly Treasury _treasury;
    private readonly ModFileData _file;
    private readonly ModImage _light, _dark;
    private readonly OpenDungeonsLamp _openDungeons;
    private readonly PictureStyle _circle = new() { Priority = 3, InFront = true, PivotX = 0, PivotY = 0 };
    private readonly PictureStyle _around = new() { Priority = 3, InFront = true, PivotX = 0, PivotY = 0 };
    private readonly Recolor _look = new(Greener);
    private readonly HashSet<Torch> _burning = new();
    private readonly Dictionary<Torch, TileRecolor> _green = new();      // (those of the room Link is in, and of those around it)
    private readonly int[] _timers = new int[Torches];
    private int _room = -1;
    private double _shown;    // how dark it is around the light, 0 to 1: it comes and goes over some frames
    private bool _applied;

    /// <param name="light">A circle of light in the dark.</param>
    /// <param name="dark">A piece of the dark around it.</param>
    public Lantern(Treasury treasury, ModFileData file, OpenDungeonsLamp openDungeons, ModImage light, ModImage dark)
    {
        (_treasury, _file, _openDungeons, _light, _dark) = (treasury, file, openDungeons, light, dark);
        // The game's cone of light before him is no more: dark rooms are shown whole, and this lamp draws the dark around its light.
        // Nor is there one as he wakes in his bed: the game is not made for a Link who has the lamp then, and the cone would be
        // the dark in the lit room (it shows with Open Dungeons).
        Game.Rules.World.LampLights = has => has && treasury[Treasure.Lamp] == 0 && !IsInBed;
        treasury.Changed += () =>
        {
            var type = Game.Ancillas[AncillaId.LampFlame];
            if (treasury[Treasure.Lamp] > 0) type.Look ??= _look;
            else if (type.Look == _look) type.Look = null;
            if (treasury[Treasure.Lamp] > 0) (Game.World.Rooms.DarkRoomLight, _applied) = (1, true);
            else if (_applied) (Game.World.Rooms.DarkRoomLight, _applied) = (0, false);
        };
    }

    private static bool IsInBed => Game.Story.Progress == StoryProgress.Start && !Game.Story.Flags.HasFlag(StoryFlags.UncleLeftHouse);

    /// <summary>A game file is opened, or a new adventure begins: its torches.</summary>
    public void Read()
    {
        foreach (int room in _burning.Select(t => t.Room).Distinct()) FromTheStart(room, areLit: false);
        _burning.Clear();
        TintFlames(null);
        _room = -1;    // (as if he came in now)
        foreach (var at in _file.Get("Torches", new List<int[]>())) _burning.Add(new Torch(at[0], at[1], at[2]));
        foreach (int room in _burning.Select(t => t.Room).Distinct()) FromTheStart(room, areLit: true);
    }

    // The room has those the lamp has lit burning each time Link comes in, or not any more. The rest of it stays as it is, and a room
    // without them too: it may be another mod's, or not be there without that mod.
    private void FromTheStart(int number, bool areLit)
    {
        var room = Game.World.Rooms[(RoomId)number];
        var definition = room.Definition;
        bool isOther = false;
        for (int i = 0; i < definition.Torches.Count; i++)
            if (definition.Torches[i] is var torch && torch.IsLit != areLit && _burning.Contains(new Torch(number, torch.X, torch.Y)))
                (definition.Torches[i], isOther) = (torch with { IsLit = areLit }, true);
        if (isOther) room.Set(definition);
    }

    /// <summary>After each frame, the other mods' done: the light around Link, and the flames that burn without end.</summary>
    public void Update()
    {
        if (_treasury[Treasure.Lamp] is not (> 0 and var level)) return;
        int radius = FirstRadius + RadiusPerLevel * (level - 1);
        _openDungeons.MakeRound(level, Game.World.IsIndoors ? 0 : Math.Clamp(Game.Graphics.Grade.Darkness, 0, 1));
        if (Game.World.Room is not { } room)
        {
            (_room, _shown) = (-1, 0);
            Game.Graphics.Grade.LightRadius = 0;    // (the cone at night, by Living World: a light all around instead)
            Game.World.Lights.Glow(Game.Link.X + 8, Game.Link.Y + 12, radius * NightReach, s_green, 0.15f);
            return;
        }
        bool isNew = _room != (int)room;
        if (isNew) TintFlames((int)room);
        _room = (int)room;
        if (room != Ganons) KeepBurning(isNew);
        ShowDark(radius, isNew);
    }

    private void ShowDark(int radius, bool isNew)
    {
        var memory = Game.Memory;
        double dark = memory.dung_want_lights_out != 0 ? s_darkness[Math.Min((int)memory.dung_num_lit_torches, 3)] : 0;
        _shown = isNew ? dark : _shown + Math.Clamp(dark - _shown, -DarkPerFrame, DarkPerFrame);
        if (_shown <= 0) return;
        double scale = radius / (double)LightInPicture;
        int size = (int)Math.Round(_light.Width * scale);
        int left = Game.Link.X + 8 - size / 2, top = Game.Link.Y + 10 - size / 2;
        (_circle.Scale, _circle.Opacity, _around.Opacity) = (size / (double)_light.Width, _shown, _shown);
        Game.Graphics.DrawWorld(_light, 0, left, top, _circle);
        void Around(int x, int y, int width, int height)
        {
            (_around.ScaleX, _around.ScaleY) = (width / (double)_dark.Width, height / (double)_dark.Height);
            Game.Graphics.DrawWorld(_dark, 0, x, y, _around);
        }
        Around(left - Far, top - Far, size + 2 * Far, Far);
        Around(left - Far, top + size, size + 2 * Far, Far);
        Around(left - Far, top, Far, size);
        Around(left + size, top, Far, size);
    }

    // Those the lamp has lit in this frame burn without end.
    private void KeepBurning(bool isNew)
    {
        var memory = Game.Memory;
        bool isLighting = Game.Actors.OfType<Ancilla>().Any(a => a.Id == AncillaId.LampFlame);
        for (int i = 0; i < Torches; i++)
        {
            int timer = memory.Get_dung_torch_timers(i), before = isNew ? timer : _timers[i];
            _timers[i] = timer;
            if (timer == 0 || before != 0 || !isLighting) continue;
            memory.Set_dung_torch_timers(i, 0);
            _timers[i] = 0;
            int place = memory.Get_dung_object_tilemap_pos(i + memory.dung_index_of_torches_start / 2) & PlaceMask;
            var torch = new Torch(_room, place / 2 % 64, place / 2 / 64);
            if (!_burning.Add(torch)) continue;
            Tint(torch);
            _file.Set("Torches", _burning.Select(t => new[] { t.Room, t.X, t.Y }).ToList());
            FromTheStart(_room, areLit: true);
        }
    }

    // The game's own flames in green, in this room and in those beside it: they are seen as one goes to the other, and at once
    // where a mod joins them.
    private void TintFlames(int? room)
    {
        bool IsSeen(Torch torch) => room is { } here && Math.Abs(torch.Room % 16 - here % 16) <= 1 && Math.Abs(torch.Room / 16 % 16 - here / 16 % 16) <= 1;
        foreach (var torch in _green.Keys.Where(t => !IsSeen(t)).ToList())
        {
            _green[torch].Remove();
            _green.Remove(torch);
        }
        foreach (var torch in _burning.Where(t => IsSeen(t) && !_green.ContainsKey(t))) Tint(torch);
    }

    private void Tint(Torch torch) => _green[torch] = Game.World.Tiles.RecolorInRoom((RoomId)torch.Room, torch.X * 8, torch.Y * 8, TorchSize, TorchSize, Greener);

    // A fire's reds and yellows in green, as light as they are; greys stay.
    private static uint Greener(uint color)
    {
        int most = Math.Max(Recolor.Red(color), Recolor.Green(color));
        return most - Recolor.Blue(color) < 24 ? color : Recolor.Rgb(Recolor.Green(color) * 3 / 4, most, Math.Min(Recolor.Blue(color), most * 3 / 4));
    }
}
