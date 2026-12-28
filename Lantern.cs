using Triforge.Api;

namespace NewGamePlus;

/// <summary>The lamp burns green: it lights all around Link in the dark, and the torches it lights never go out again.</summary>
internal sealed class Lantern
{
    private const int FirstRadius = 64, RadiusPerLevel = 12;
    private const int Torches = 16, Lit = 0x8000, PlaceMask = 0x1FFF;    // (a torch as the game keeps it: its 8-pixel tile, twice, and whether it burns)
    private const int FlameFrames = 8;
    private const double DarkPerFrame = 1 / 16.0;
    private const int LightInPicture = 64, Far = 1024;                   // (the lit circle's radius in its picture; the dark beyond it)
    private const RoomId Ganons = 0;                                      // (his fight goes by torches that go out)

    private static readonly double[] s_darkness = [1, 0.5, 0.25, 0];      // (with so many torches lit, as the game brightens the room)

    private static readonly LightColor s_green = new(0.55f, 1.15f, 0.6f);

    private readonly record struct Torch(int Room, int X, int Y);    // (8-pixel tiles from the room's top left)

    private readonly Treasury _treasury;
    private readonly ModFileData _file;
    private readonly ModImage _flame, _light, _dark;
    private readonly PictureStyle _circle = new() { Priority = 3, InFront = true, PivotX = 0, PivotY = 0 };
    private readonly PictureStyle _around = new() { Priority = 3, InFront = true, PivotX = 0, PivotY = 0 };
    private readonly Recolor _look = new(Greener);
    private readonly HashSet<Torch> _burning = new();
    private readonly int[] _timers = new int[Torches];
    private int _room = -1;
    private double _shown;    // how dark it is around the light, 0 to 1: it comes and goes over some frames
    private bool _applied;

    /// <param name="light">A circle of light in the dark.</param>
    /// <param name="dark">A piece of the dark around it.</param>
    public Lantern(Treasury treasury, ModFileData file, ModImage flame, ModImage light, ModImage dark)
    {
        (_treasury, _file, _flame, _light, _dark) = (treasury, file, flame, light, dark);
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
        foreach (int room in _burning.Select(t => t.Room).Distinct()) Game.World.Rooms[(RoomId)room].Reset();
        _burning.Clear();
        foreach (var at in _file.Get("Torches", new List<int[]>())) _burning.Add(new Torch(at[0], at[1], at[2]));
        foreach (int room in _burning.Select(t => t.Room).Distinct()) LightFromTheStart(room);
    }

    // The room has them lit each time Link comes in.
    private void LightFromTheStart(int room) => Game.World.Rooms[(RoomId)room].Change(definition =>
    {
        for (int i = 0; i < definition.Torches.Count; i++)
            if (definition.Torches[i] is var torch && _burning.Contains(new Torch(room, torch.X, torch.Y)))
                definition.Torches[i] = torch with { IsLit = true };
    });

    public void Update()
    {
        if (_treasury[Treasure.Lamp] is not (> 0 and var level)) return;
        int radius = FirstRadius + RadiusPerLevel * (level - 1);
        if (Game.World.Room is not { } room)
        {
            (_room, _shown) = (-1, 0);
            Game.World.Lights.Glow(Game.Link.X + 8, Game.Link.Y + 8, radius, s_green, 0.15f);    // (at night)
            return;
        }
        bool isNew = _room != (int)room;
        _room = (int)room;
        if (room != Ganons) KeepBurning(isNew);
        ShowFlames();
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
            if (!_burning.Add(new Torch(_room, place / 2 % 64, place / 2 / 64))) continue;
            _file.Set("Torches", _burning.Select(t => new[] { t.Room, t.X, t.Y }).ToList());
            LightFromTheStart(_room);
        }
    }

    private void ShowFlames()
    {
        var room = Game.World.Rooms[(RoomId)_room];
        int frame = Game.World.FrameCounter / FlameFrames % _flame.FrameCount;
        foreach (var torch in _burning.Where(t => t.Room == _room))
        {
            int x = room.WorldX(torch.X * 8), y = room.WorldY(torch.Y * 8);
            Game.Graphics.DrawWorld(_flame, frame, x, y - 3);
        }
    }

    // A fire's reds and yellows in green, as light as they are.
    private static uint Greener(uint color) => Recolor.Rgb(Recolor.Green(color) * 3 / 4, Math.Max(Recolor.Red(color), Recolor.Green(color)), Recolor.Blue(color));
}
