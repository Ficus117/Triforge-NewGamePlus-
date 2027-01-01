using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// An iron weathervane: it turns the room's wind a quarter with each strike, clockwise when struck on its right side, the
/// other way on its left. The one in the court turns it from east to west and back.
/// </summary>
internal sealed class Weathervane(int cellX, int cellY, bool isGreat = false) : SkyThing
{
    private const int Rest = 26, Width = 32, Height = 44;
    private static readonly ModImage[] s_pictures = [.. Enum.GetValues<Way>().Select(Draw)];

    private int _wait;

    /// <summary>The wind may turn now: nothing is still sliding.</summary>
    public Func<bool> MayTurn { get; set; } = () => true;
    public Action Turned { get; set; }

    private int X => cellX * 16;
    private int FootY => cellY * 16 + 16;

    public override void Enter() => Ground.Set(cellX * 2, cellY * 2, 2, 2, TileBehavior.Solid);

    public override void Update()
    {
        if (_wait > 0) _wait--;
        if (_wait > 0) return;
        var blow = Room.Blows(X - 6, FootY - 30, 28, 34, BlowKind.AnySword | BlowKind.AnyArrow | BlowKind.Hookshot | BlowKind.Boomerang |
            BlowKind.Hammer | BlowKind.FireRod | BlowKind.IceRod | BlowKind.Somaria | BlowKind.Thrown | BlowKind.OwnWeapon).FirstOrDefault();
        if (blow == null) return;
        _wait = Rest;
        if (!MayTurn())
        {
            Game.Sound.PlayEffect(SoundEffect.Clank);
            return;
        }
        int middle = Room.WorldX(X + 8), at = blow.Area.X + blow.Area.Width / 2;
        if (Math.Abs(at - middle) < 3) at = Game.Link.X + 8;    // (struck from below or above: the side Link stands on)
        int quarters = isGreat ? 2 : at >= middle ? 1 : -1;
        Room.Trial.Wind.Way = Room.Trial.Wind.Way.Turned(quarters);
        Game.Sound.PlayEffect(SoundEffect.Tink);
        Game.Sound.PlayEffect(SoundEffect.BigFlap);
        Turned?.Invoke();
    }

    public override void Draw()
    {
        var wind = Room.Trial.Wind;
        int shake = _wait > Rest - 10 ? _wait % 4 / 2 : 0;
        Room.Stand(s_pictures[(int)wind.Way], X - 8 + shake, FootY);
    }

    private static ModImage Draw(Way way)
    {
        uint iron = Recolor.Rgb(112, 120, 144), light = Recolor.Rgb(184, 192, 216), gold = Recolor.Rgb(248, 200, 64), deep = Recolor.Rgb(176, 112, 24);
        var pen = new Pen(Width, Height);
        pen.Box(10, 38, 12, 4, iron).Box(12, 35, 8, 3, light).Box(14, 14, 4, 22, iron).Box(14, 14, 1, 22, light);
        if (way.X() != 0)
        {
            int tip = way == Way.East ? 30 : 1, tail = way == Way.East ? 2 : 29, back = way == Way.East ? -1 : 1;
            pen.Box(4, 10, 24, 3, gold).Box(4, 12, 24, 1, deep)
                .Shape(gold, (tip, 11.5), (tip + back * 9, 5), (tip + back * 9, 18))
                .Shape(deep, (tail, 6), (tail - back * 7, 11.5), (tail, 17));
        }
        else if (way == Way.North)
            pen.Box(14, 6, 4, 16, gold).Box(17, 6, 1, 16, deep).Shape(gold, (16, 1), (8, 10), (24, 10)).Shape(deep, (10, 24), (16, 18), (22, 24));
        else
            pen.Box(14, 4, 4, 16, gold).Box(17, 4, 1, 16, deep).Shape(gold, (16, 27), (7, 16), (25, 16)).Shape(deep, (10, 2), (16, 7), (22, 2));
        return pen.Round(16, 11.5, 2.5, 2.5, light).Outline().Done();
    }
}

/// <summary>A column of rising air: Link steps into it, is lifted, and glides the wind's way until there is ground under him.</summary>
internal sealed class Updraft(int cellX, int cellY) : SkyThing
{
    private const int Size = 32, Frames = 12;
    private static readonly ModImage[] s_pictures = [.. Enumerable.Range(0, Frames).Select(Draw)];

    private int _time;
    private bool _isSpent;    // (Link came down in it: it lifts him once he has left it)

    /// <summary>It is there.</summary>
    public Func<bool> Blows { get; set; } = () => true;

    /// <summary>It carries Link up to another room, to these cells, in place of a glide.</summary>
    public Func<(SkyRoom Room, int X, int Y)> Up { get; set; }

    public bool Holds(int x, int y) => x >= cellX * 16 && x < cellX * 16 + Size && y >= cellY * 16 && y < cellY * 16 + Size + 4;

    public override void Enter() => _isSpent = true;

    public override void Update()
    {
        _time++;
        var (x, y) = SkyRoom.Link;
        if (!Holds(x, y) || !Blows())
        {
            if (Game.Link.CurrentMove == null) _isSpent = false;
            return;
        }
        if (Game.Link.CurrentMove != null) _isSpent = true;    // (over it, or coming down in it)
        if (_isSpent) return;
        if (Up != null) Room.Trial.Flight.RiseTo(Up());
        else Room.Trial.Flight.Lift(this);
        _isSpent = true;
    }

    public override void Draw()
    {
        if (!Blows()) return;
        Room.Lay(s_pictures[_time / 4 % Frames], cellX * 16, cellY * 16, 0.85);
        for (int i = 0; i < 3; i++)
        {
            int up = (_time + i * 21) % 63;
            Game.Graphics.DrawWorld(s_pictures[(_time / 3 + i * 4) % Frames], 0, Room.WorldX(cellX * 16), Room.WorldY(cellY * 16) - up,
                new PictureStyle { Opacity = 0.5 * (1 - up / 63.0), ScaleX = 0.7, ScaleY = 0.5, Priority = 3, InFront = true });
        }
    }

    private static ModImage Draw(int frame)
    {
        var pen = new Pen(Size, Size);
        for (int arm = 0; arm < 3; arm++)
        for (double along = 0; along < 1; along += 0.02)
        {
            double angle = arm * Math.PI * 2 / 3 + along * 3.4 + frame * Math.PI * 2 / 3 / Frames, far = 3 + along * 12;
            uint color = along < 0.5 ? Recolor.Rgb(248, 248, 255) : Recolor.Rgb(184, 216, 248);
            pen.Dot(16 + Math.Cos(angle) * far, 17 + Math.Sin(angle) * far * 0.72, color).Dot(16 + Math.Cos(angle) * far, 18 + Math.Sin(angle) * far * 0.72, color);
        }
        return pen.Done();
    }
}

/// <summary>A bronze bell. Rung once, for good.</summary>
internal sealed class Bell(int cellX, int cellY, string deed) : SkyThing
{
    private static readonly ModImage s_still = Draw(0), s_left = Draw(-3), s_right = Draw(3);
    private int _swing;

    public Action Rung { get; set; }

    public override void Enter() => Ground.Set(cellX * 2, cellY * 2 + 1, 4, 1, TileBehavior.Solid);

    public override void Update()
    {
        if (_swing > 0) _swing--;
        if (_swing > 0 || !Room.Blows(cellX * 16, cellY * 16 - 16, 32, 34).Any()) return;
        _swing = 90;
        Game.Sound.PlayEffect(SoundEffect.Chime);
        Game.Sound.PlayEffect(SoundEffect.Clank);
        if (Room.HasDone(deed)) return;
        Room.Do(deed);
        Rung?.Invoke();
    }

    public override void Draw() => Room.Stand(_swing == 0 ? s_still : _swing / 8 % 2 == 0 ? s_left : s_right, cellX * 16, cellY * 16 + 16);

    private static ModImage Draw(int lean)
    {
        uint wood = Recolor.Rgb(128, 80, 48), woodLight = Recolor.Rgb(176, 120, 72), bronze = Recolor.Rgb(208, 144, 48), shine = Recolor.Rgb(248, 216, 120), deep = Recolor.Rgb(144, 88, 32);
        return new Pen(32, 40).Box(2, 4, 4, 35, wood).Box(26, 4, 4, 35, wood).Box(2, 4, 1, 35, woodLight).Box(26, 4, 1, 35, woodLight).Box(1, 2, 30, 5, wood).Box(1, 2, 30, 1, woodLight)
            .Shape(bronze, (13 + lean * 0.3, 8), (19 + lean * 0.3, 8), (22 + lean, 24), (10 + lean, 24)).Shape(shine, (14 + lean * 0.3, 9), (16 + lean * 0.3, 9), (14 + lean, 23), (11.5 + lean, 23))
            .Box(8 + lean, 24, 16, 3, deep).Round(16 + lean * 1.5, 28, 2, 2, deep).Outline().Done();
    }
}

/// <summary>What bars a way: a gate with a lock, a gate that opens when something is done, or a wall of wind.</summary>
internal sealed class Gate(int cellX, int cellY, int cellsWide, int cellsHigh, GateKind kind, string deed) : SkyThing
{
    private static readonly ModImage s_bars = DrawBars(null), s_locked = DrawBars(Recolor.Rgb(184, 192, 216)), s_bigLocked = DrawBars(Recolor.Rgb(248, 200, 64));
    private static readonly ModImage[] s_wind = [.. Enumerable.Range(0, 8).Select(DrawWind)];
    private int _time, _opening;

    /// <summary>It is open: the deed is done, or what it waits for.</summary>
    public Func<bool> IsOpenNow { get; set; }

    public bool IsOpen => IsOpenNow?.Invoke() ?? Room.HasDone(deed);
    private bool _wasOpen;

    public override void Enter()
    {
        _wasOpen = IsOpen;
        _opening = 0;
        if (!_wasOpen) Shut();
    }

    /// <summary>It bars the way, now.</summary>
    public void Shut() => Ground.Set(cellX * 2, cellY * 2, cellsWide * 2, cellsHigh * 2, TileBehavior.Solid);

    public override void Update()
    {
        _time++;
        if (_opening > 0) _opening--;
        if (_wasOpen != IsOpen)
        {
            _wasOpen = IsOpen;
            if (!_wasOpen) { Shut(); return; }
            Ground.Restore(Room.Map, cellX * 2, cellY * 2, cellsWide * 2, cellsHigh * 2);
            _opening = 24;
            Game.Sound.PlayEffect(kind == GateKind.Wind ? SoundEffect.BigFlap : SoundEffect.DoorOpen);
            return;
        }
        if (_wasOpen || kind is not (GateKind.Locked or GateKind.BigLocked) || !IsTouched) return;
        var dungeon = Room.Trial.Trial.Dungeon;
        if (kind == GateKind.Locked && dungeon.Keys > 0) dungeon.Keys--;
        else if (kind == GateKind.Locked || !dungeon.HasBigKey) return;
        Game.Sound.PlayEffect(SoundEffect.KeyClink);
        Room.Do(deed);
    }

    private bool IsTouched
    {
        get
        {
            var (x, y) = SkyRoom.Link;
            y -= 8;
            return x > cellX * 16 - 14 && x < (cellX + cellsWide) * 16 + 14 && y > cellY * 16 - 14 && y < (cellY + cellsHigh) * 16 + 14 &&
                ButtonA.IsAnyHeld;
        }
    }

    public override void Draw()
    {
        if (_wasOpen && _opening == 0) return;
        for (int y = 0; y < cellsHigh; y += kind == GateKind.Wind ? 1 : 2)
        for (int x = 0; x < cellsWide; x++)
            if (kind == GateKind.Wind)
                Game.Graphics.DrawWorld(s_wind[(_time / 3 + x * 3 + y * 5) % s_wind.Length], 0, Room.WorldX((cellX + x) * 16), Room.WorldY((cellY + y) * 16) - 16,
                    new PictureStyle { Opacity = 0.8, Priority = 2, FootY = 30, Stands = true });
            else if (x % 2 == 0 || cellsWide == 1)
                Room.Stand(kind == GateKind.Locked ? s_locked : kind == GateKind.BigLocked ? s_bigLocked : s_bars, (cellX + x) * 16 - (cellsWide == 1 ? 8 : 0), (cellY + y) * 16 + 32 + (_wasOpen ? 24 - _opening : 0));
    }

    private static ModImage DrawBars(uint? latch)
    {
        uint wood = Recolor.Rgb(136, 88, 48), light = Recolor.Rgb(184, 128, 72), deep = Recolor.Rgb(88, 56, 32), iron = Recolor.Rgb(104, 112, 136);
        var pen = new Pen(32, 40);
        for (int i = 0; i < 4; i++) pen.Box(1 + i * 8, 3, 6, 35, wood).Box(1 + i * 8, 3, 1, 35, light).Box(6 + i * 8, 3, 1, 35, deep).Shape(wood, (1 + i * 8, 4), (4 + i * 8, 0), (7 + i * 8, 4));
        pen.Box(0, 10, 32, 4, iron).Box(0, 29, 32, 4, iron);
        if (latch is { } color) pen.Box(10, 15, 12, 13, color).Box(10, 15, 12, 1, Recolor.Rgb(248, 248, 248)).Round(16, 20, 2, 2, Pen.Dark).Box(15, 20, 2, 5, Pen.Dark);
        return pen.Outline().Done();
    }

    private static ModImage DrawWind(int frame)
    {
        var pen = new Pen(16, 32);
        for (int y = 0; y < 32; y++)
        {
            double at = Math.Sin(y * 0.4 + frame * Math.PI / 4) * 6 + 8;
            pen.Dot(at, y, Recolor.Rgb(248, 248, 255)).Dot(at + 1, y, Recolor.Rgb(200, 224, 248)).Dot(15 - at, y, Recolor.Rgb(168, 200, 240));
        }
        return pen.Done();
    }
}

internal enum GateKind { Bars, Locked, BigLocked, Wind }

/// <summary>A stone tablet with words on it. Link reads it with A, standing before it.</summary>
internal sealed class Tablet(int cellX, int cellY, string text) : SkyThing
{
    private static readonly ModImage s_picture = Draw(Recolor.Rgb(144, 144, 160));
    public override void Enter() => Ground.Set(cellX * 2, cellY * 2, 2, 2, TileBehavior.Solid);

    public override void Update()
    {
        var (x, y) = SkyRoom.Link;
        bool isBefore = Math.Abs(x - cellX * 16 - 8) < 14 && y - cellY * 16 is > 16 and < 42 && Game.Link.Facing == Facing.Up;
        if (isBefore) Game.Link.TellAction(LinkAction.Read);
        if (isBefore && ButtonA.IsPressed) Words.Say(text);
    }

    public override void Draw() => Room.Stand(s_picture, cellX * 16 - 2, cellY * 16 + 16);

    public static ModImage Draw(uint stone)
    {
        uint light = Recolor.Rgb(200, 200, 216), deep = Recolor.Rgb(88, 88, 112);
        var pen = new Pen(20, 26).Round(10, 9, 8, 8, stone).Box(2, 9, 16, 15, stone).Round(9, 8, 6, 6, light).Round(10.5, 9.5, 6.5, 6.5, stone);
        for (int i = 0; i < 4; i++) pen.Box(5, 9 + i * 3, 10 - i % 2 * 3, 1, deep);
        return pen.Outline().Done();
    }
}
