using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// A yard of sail crates: each time the wind turns they slide with it until something stops them. Link can't push them. One lost
/// to the sky brings all of them back. The board is drawn with letters, a square of two by two cells each: C a crate, o a
/// plate, # a rock, t a torch, _ the sky.
/// </summary>
internal sealed class SailBoard : SkyThing
{
    private const int Square = 32;
    private const double Faster = 0.14, Fastest = 4;
    private static readonly ModImage s_crate = DrawCrate(), s_plate = DrawPlate(false), s_plateDown = DrawPlate(true);

    private sealed class Crate
    {
        public int X, Y, StartX, StartY;    // (squares)
        public double AtX, AtY;             // (pixels from the board's corner)
        public double Falling;              // (0: it stands; else the frames since it went over the edge)
    }

    private readonly int _cellX, _cellY, _width, _height;
    private readonly string[] _board;
    private readonly List<Crate> _crates = [];
    private readonly List<(int X, int Y)> _plates = [], _torches = [];
    private double _speed;
    private int _still;    // frames since all came to rest
    private Way _last;
    private readonly string _deed;

    public SailBoard(int cellX, int cellY, string deed, params string[] board)
    {
        (_cellX, _cellY, _board, _deed) = (cellX, cellY, board, deed);
        (_width, _height) = (board[0].Length, board.Length);
        for (int y = 0; y < _height; y++)
        for (int x = 0; x < _width; x++)
            if (board[y][x] == 'C') _crates.Add(new Crate { X = x, Y = y, StartX = x, StartY = y });
            else if (board[y][x] == 'o') _plates.Add((x, y));
            else if (board[y][x] == 't') _torches.Add((x, y));
    }

    public Action Solved { get; set; }
    public bool IsSolved => Room.HasDone(_deed);
    public bool IsStill => _still > 4;
    public IEnumerable<(int X, int Y)> Torches => _torches.Select(one => (_cellX * 16 + one.X * Square, _cellY * 16 + one.Y * Square));

    /// <summary>A crate is at this place of the room, pixels: it stands in the wind's way.</summary>
    public bool Stops(int x, int y) => _crates.Any(one => one.Falling == 0 && x >= Left(one) && x < Left(one) + Square && y >= Top(one) && y < Top(one) + Square);

    /// <summary>The square before it, the side the wind comes from, has a crate at rest or a rock: no wind there.</summary>
    public bool IsCalm(int x, int y)
    {
        var way = Room.Trial.Wind.Way;
        int cx = (x - _cellX * 16) / Square - way.X(), cy = (y - _cellY * 16) / Square - way.Y();
        return cx >= 0 && cy >= 0 && cx < _width && cy < _height && (_board[cy][cx] == '#' || IsStill && _crates.Any(one => (one.X, one.Y) == (cx, cy)));
    }

    private int Left(Crate one) => _cellX * 16 + (int)one.AtX;
    private int Top(Crate one) => _cellY * 16 + (int)one.AtY;

    public override void Enter()
    {
        // once solved, the crates lie on their plates
        for (int i = 0; i < _crates.Count; i++)
            (_crates[i].X, _crates[i].Y) = IsSolved && i < _plates.Count ? _plates[i] : (_crates[i].StartX, _crates[i].StartY);
        foreach (var one in _crates) (one.AtX, one.AtY, one.Falling) = (one.X * Square, one.Y * Square, 0);
        _last = Room.Trial.Wind.Way;
        _still = 100;
        foreach (var (x, y) in _torches) Solid(x, y, true);
        foreach (var one in _crates) Solid(one.X, one.Y, true);
    }

    public override string Keep() => string.Join(";", _crates.Select(one => $"{one.X},{one.Y}"));

    public override void Recall(string kept)
    {
        var places = kept.Split(';');
        if (IsSolved || places.Length != _crates.Count) return;
        foreach (var one in _crates) Solid(one.X, one.Y, false);
        for (int i = 0; i < places.Length; i++)
        {
            var one = _crates[i];
            (one.X, one.Y) = (int.Parse(places[i].Split(',')[0]), int.Parse(places[i].Split(',')[1]));
            (one.AtX, one.AtY) = (one.X * Square, one.Y * Square);
            if (At(one.X, one.Y) == '_') one.Falling = 1;
        }
        foreach (var one in _crates) Solid(one.X, one.Y, true);
        (_last, _still) = (Room.Trial.Wind.Way, 0);
    }

    private void Solid(int x, int y, bool isSolid)
    {
        if (isSolid) Ground.Set(_cellX * 2 + x * 4, _cellY * 2 + y * 4, 4, 4, TileBehavior.Solid);
        else Ground.Restore(Room.Map, _cellX * 2 + x * 4, _cellY * 2 + y * 4, 4, 4);
    }

    private char At(int x, int y) => x < 0 || y < 0 || x >= _width || y >= _height ? '#' : _board[y][x];
    private static bool IsRock(char letter) => letter is '#' or 't';

    public override void Update()
    {
        var wind = Room.Trial.Wind;
        if (wind.Way != _last && !IsSolved)
        {
            _last = wind.Way;
            Slide(wind.Way);
        }
        bool moves = false;
        foreach (var one in _crates)
        {
            if (one.Falling > 0)
            {
                one.Falling++;
                moves = true;
                continue;
            }
            double toX = one.X * Square, toY = one.Y * Square;
            if (one.AtX == toX && one.AtY == toY) continue;
            moves = true;
            double wasX = one.AtX, wasY = one.AtY;
            (one.AtX, one.AtY) = (Toward(one.AtX, toX), Toward(one.AtY, toY));
            PushLink(one, one.AtX - wasX, one.AtY - wasY);
            if (one.AtX == toX && one.AtY == toY)
            {
                if (At(one.X, one.Y) == '_')
                {
                    one.Falling = 1;
                    Game.Sound.PlayEffect(SoundEffect.Fall);
                }
                else Game.Sound.PlayEffect(SoundEffect.Thud);
            }
        }
        if (moves)
        {
            _speed = Math.Min(Fastest, _speed + Faster);
            _still = 0;
            if (_crates.All(one => one.Falling is 0 or > 50) && _crates.Any(one => one.Falling > 50)) BringBack();
            return;
        }
        _speed = 0;
        if (_still++ == 0) Settle();
    }

    private double Toward(double at, double to) => Math.Abs(to - at) <= _speed ? to : at + Math.Sign(to - at) * _speed;

    private void Slide(Way way)
    {
        foreach (var one in _crates) Solid(one.X, one.Y, false);
        foreach (var one in _crates.OrderByDescending(one => one.X * way.X() + one.Y * way.Y()))
            while (At(one.X, one.Y) != '_' && !IsRock(At(one.X + way.X(), one.Y + way.Y())) &&
                   !_crates.Any(other => other != one && At(other.X, other.Y) != '_' && (other.X, other.Y) == (one.X + way.X(), one.Y + way.Y())))
                (one.X, one.Y) = (one.X + way.X(), one.Y + way.Y());
        _speed = 0.5;
        _still = 0;
        Game.Sound.PlayEffect(SoundEffect.HeavyPush);
    }

    private void BringBack()
    {
        foreach (var one in _crates)
        {
            if (one.Falling == 0) Solid(one.X, one.Y, false);
            (one.X, one.Y, one.Falling) = (one.StartX, one.StartY, 0);
            (one.AtX, one.AtY) = (one.X * Square, one.Y * Square);
        }
        // (they came to rest in the room's first wind: it blows again, or they would not lie still)
        Room.Trial.Wind.Way = _last = Room.Way;
        Game.Sound.PlayEffect(SoundEffect.Error);
        Settle();
    }

    private void Settle()
    {
        foreach (var one in _crates) Solid(one.X, one.Y, true);
        FreeLink();
        if (_plates.Count == 0 || IsSolved || !_plates.All(plate => _crates.Any(one => (one.X, one.Y) == plate))) return;
        Room.Do(_deed);
        Game.Sound.PlayEffect(SoundEffect.Secret);
        Solved?.Invoke();
    }

    // A crate that slides into Link takes him along.
    private void PushLink(Crate one, double dx, double dy)
    {
        var (x, y) = ((Game.Link.X & 511), (Game.Link.Y & 511) + 8);
        if (Game.Link.Z > 8 || x + 16 <= Left(one) || x >= Left(one) + Square || y + 16 <= Top(one) || y >= Top(one) + Square) return;
        Room.Trial.Wind.Carry(dx, dy);
    }

    private void FreeLink()
    {
        foreach (var one in _crates)
        {
            int x = Game.Link.X & 511, y = (Game.Link.Y & 511) + 8;
            if (x + 14 <= Left(one) || x + 2 >= Left(one) + Square || y + 14 <= Top(one) || y >= Top(one) + Square) continue;
            // out at the nearest side that has ground
            (int X, int Y)[] outs = [(Left(one) - 16 - x, 0), (Left(one) + Square - x, 0), (0, Top(one) - 16 - y), (0, Top(one) + Square - y)];
            foreach (var way in outs.OrderBy(way => Math.Abs(way.X) + Math.Abs(way.Y)))
                if ((Game.Link.X & 256) == (Game.Link.X + way.X & 256) && (Game.Link.Y & 256) == (Game.Link.Y + way.Y & 256) &&    // (the game counts the quarters of a room he walks into)
                    Game.Link.CanStandAt(Game.Link.X + way.X, Game.Link.Y + way.Y))
                {
                    (Game.Link.X, Game.Link.Y) = (Game.Link.X + way.X, Game.Link.Y + way.Y);
                    return;
                }
        }
    }

    public override void Draw()
    {
        foreach (var (x, y) in _plates)
            Room.Lay(_crates.Any(one => IsStill && (one.X, one.Y) == (x, y)) ? s_plateDown : s_plate, _cellX * 16 + x * Square, _cellY * 16 + y * Square);
        foreach (var one in _crates)
        {
            if (one.Falling > 40) continue;
            if (one.Falling == 0)
            {
                Room.Stand(s_crate, Left(one) - 1, Top(one) + Square);
                continue;
            }
            double size = 1 - one.Falling / 44;
            Game.Graphics.DrawWorld(s_crate, 0, Room.WorldX(Left(one) - 1), Room.WorldY(Top(one) - 10 + (int)one.Falling / 2), new PictureStyle { Scale = size, Priority = 1, FootY = -64 });
        }
    }

    private static ModImage DrawCrate()
    {
        uint wood = Recolor.Rgb(152, 104, 56), light = Recolor.Rgb(200, 152, 88), deep = Recolor.Rgb(104, 64, 40), sail = Recolor.Rgb(240, 232, 208), shade = Recolor.Rgb(200, 184, 152), red = Recolor.Rgb(200, 56, 56);
        var pen = new Pen(34, 46).Box(2, 20, 30, 24, wood).Box(2, 20, 30, 2, light);
        for (int i = 0; i < 3; i++) pen.Box(2, 27 + i * 6, 30, 1, deep);
        pen.Box(2, 20, 3, 24, light).Box(29, 20, 3, 24, deep).Line(5, 22, 28, 42, 2, light);
        pen.Box(16, 2, 2, 20, deep).Shape(sail, (18, 3), (31, 8), (31, 15), (18, 19)).Shape(shade, (18, 15), (31, 12), (31, 15), (18, 19)).Shape(sail, (15, 5), (5, 9), (5, 15), (15, 18)).Box(22, 7, 4, 8, red);
        return pen.Outline().Done();
    }

    private static ModImage DrawPlate(bool isDown)
    {
        uint stone = Recolor.Rgb(144, 152, 184), light = Recolor.Rgb(208, 216, 240), deep = Recolor.Rgb(80, 88, 120);
        var pen = new Pen(32, 32).Box(3, 3, 26, 26, deep).Box(4, 4, 24, 24, isDown ? deep : stone);
        if (!isDown) pen.Box(4, 4, 24, 2, light).Box(4, 4, 2, 24, light);
        return pen.Round(16, 16, 8, 8, isDown ? stone : deep).Round(16, 16, 6, 6, isDown ? light : stone).Shape(deep, (16, 10), (20, 20), (16, 17), (12, 20)).Done();
    }
}

/// <summary>Torches that burn only out of the wind. All of them burning is the deed.</summary>
internal sealed class WindTorches(SailBoard board, string deed) : SkyThing
{
    private const int Flicker = 45;
    private static readonly ModImage s_stand = DrawStand();
    private static readonly ModImage[] s_flames = [.. Enumerable.Range(0, 4).Select(DrawFlame)];

    private readonly Dictionary<(int X, int Y), (bool Burns, int InWind)> _torches = new();
    private int _time;

    public Action Solved { get; set; }

    public override void Enter()
    {
        _torches.Clear();
        foreach (var place in board.Torches) _torches[place] = (Room.HasDone(deed), 0);
    }

    public override void Update()
    {
        _time++;
        if (Room.HasDone(deed)) return;
        foreach (var (place, state) in _torches.ToList())
        {
            var (x, y) = place;
            bool isStruck = Room.Blows(x, y - 6, 32, 38, BlowKind.AnyFire).Any();
            bool isCalm = board.IsCalm(x, y);
            if (isStruck && !state.Burns)
            {
                Game.Sound.PlayEffect(isCalm ? SoundEffect.Flame : SoundEffect.Poof);
                _torches[place] = (true, 0);
            }
            else if (state.Burns && !isCalm)
            {
                _torches[place] = (state.InWind < Flicker, state.InWind + 1);
                if (state.InWind == Flicker) Game.Sound.PlayEffect(SoundEffect.Poof);
            }
            else if (state.Burns) _torches[place] = (true, 0);
        }
        if (!_torches.Values.All(one => one is { Burns: true, InWind: 0 })) return;
        Room.Do(deed);
        Game.Sound.PlayEffect(SoundEffect.Secret);
        Solved?.Invoke();
    }

    public override void Draw()
    {
        foreach (var ((x, y), state) in _torches)
        {
            Room.Stand(s_stand, x + 4, y + 30);
            if (!state.Burns || state.InWind > 0 && _time % 4 < 2) continue;
            Game.Graphics.DrawWorldStanding(s_flames[_time / 6 % 4], 0, Room.WorldX(x + 8), Room.WorldY(y - 14), Room.WorldY(y + 31));
        }
    }

    private static ModImage DrawStand()
    {
        uint stone = Recolor.Rgb(136, 128, 144), light = Recolor.Rgb(192, 184, 200), deep = Recolor.Rgb(80, 72, 96), coal = Recolor.Rgb(56, 32, 40);
        return new Pen(24, 30).Box(7, 12, 10, 14, stone).Box(7, 12, 2, 14, light).Box(15, 12, 2, 14, deep).Box(4, 24, 16, 4, stone).Box(4, 24, 16, 1, light)
            .Round(12, 9, 10, 6, stone).Round(12, 8, 9, 5, light).Round(12, 8, 8, 4, coal).Outline().Done();
    }

    private static ModImage DrawFlame(int frame)
    {
        double lean = frame is 1 ? 1.5 : frame is 3 ? -1.5 : 0, tall = frame % 2 == 0 ? 2 : 4;
        return new Pen(16, 24).Shape(Recolor.Rgb(224, 72, 24), (2, 18), (8 + lean, tall - 2), (14, 18), (11, 23), (5, 23))
            .Shape(Recolor.Rgb(248, 152, 40), (4, 18), (8 + lean, tall + 4), (12, 18), (10, 22), (6, 22))
            .Shape(Recolor.Rgb(248, 240, 152), (6, 19), (8 + lean / 2, tall + 10), (10, 19), (9, 22), (7, 22)).Done();
    }
}
