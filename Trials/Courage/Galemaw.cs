using System.Globalization;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace NewGamePlus;

/// <summary>
/// The storm serpent over the last island. First it breathes: out, and the wind drives Link off; in, and he is drawn to its
/// mouth, and so is a bomb. Then it lies across the island with its crest on the far side and calls lightning on the near one: a
/// leap of the Gale Feather leads over it. At last it only circles, and Link must ride it to its crest. Only the crest is
/// hurt, and no opening takes more than an eighth of its health.
/// </summary>
internal sealed class Galemaw(Adventure adventure) : SkyThing
{
    public const string Beaten = "Beaten";

    private const int MiddleX = 256, MiddleY = 272, WideX = 133, WideY = 117;    // (the island)
    private const int Strikes = 64, Openings = 8, TwoHearts = 16, OneHeart = 8;
    private const int Seconds = 180, FramesPerSecond = 60, Angrier = 30, MostRage = 3;
    private const int Breath = 180, Stunned = 240, Warning = 50, Coiled = 260, Charging = 150;
    private const int RingX = 180, RingY = 162, RideTime = 300, FirstBolt = 40, BoltEvery = 95, Glow = 60;
    private const double Swim = 3, CoilSpeed = 4, RideSpeed = 0.9, BoltSpeed = 3, BallSpeed = 2.1, Ahead = 0.3;
    private const int NoHurt = 16, Dying = 200;
    private const int MouthReach = 40, BiteReach = 30;

    private enum Doing { Waiting, Coming, BreathingOut, BreathingIn, Down, Leaving, Warning, Crossing, Coiled, Circling, Dying }

    private sealed class Ball { public double X, Y, SpeedX, SpeedY; public int Left = 150; }

    private static readonly ModImage s_ball = new Pen(16, 16).Round(8, 8, 7, 7, Recolor.Rgb(64, 120, 232)).Round(8, 8, 5, 5, Recolor.Rgb(152, 208, 255)).Round(7, 7, 2.5, 2.5, Recolor.Rgb(255, 255, 255)).Done();
    private static readonly ModImage s_line = new Pen(16, 32).Box(0, 0, 16, 32, Recolor.Rgb(248, 216, 64)).Done(), s_flash = new Pen(16, 16).Box(0, 0, 16, 16, Recolor.Rgb(255, 248, 176)).Done();
    private static readonly ModImage s_strike = DrawStrike();

    private readonly Serpent _body = new();
    private readonly List<Ball> _balls = [];
    private readonly List<(double Along, int Side)> _bolts = [];
    private Doing _doing;
    private int _time, _frames, _clock, _rage, _noHurt, _ride, _glow, _nextBolt;
    private double _health, _taken, _angle;
    private Way _side;
    private int _far;    // the half of the island its head lies on, -1 the upper
    private (double Along, double Across)? _rider;
    private bool _isFloor;
    private readonly Random _random = new();

    private double Full => Strikes * (4 + adventure.Hardness) / 5.0;
    private double Faster => 1 + 0.2 * _rage;
    private int TimeLimit => (Seconds - 10 * (adventure.Hardness - 1)) * FramesPerSecond;

    /// <summary>It is fought now: the way back is shut.</summary>
    public bool IsOn => _doing is not Doing.Waiting && !Room.HasDone(Beaten);

    /// <summary>The camera is farther away for the fight. It comes back at its end, or when Link is no longer there.</summary>
    public bool IsFar { get; private set; }

    public void Look(bool isFar)
    {
        IsFar = isFar;
        Game.Camera.ZoomTo(isFar ? 0.75 : 1, 60);
    }

    /// <summary>For the tests.</summary>
    public string State => $"{_doing} {_time} health {_health:0.#}/{Full:0.#} rage {_rage} rider {_rider} head {_body.X:0},{_body.Y:0}";

    public override void Enter()
    {
        (_doing, _time, _clock, _rage, _ride, _glow, _taken, _health, _rider, _isFloor, _isNear) = (Doing.Waiting, 0, 0, 0, 0, 0, 0, Full, null, false, false);
        _balls.Clear();
        _bolts.Clear();
        _body.Half = 20;
        _body.Put(-300, 100, 0);
    }

    // A saved state has what is left of him and the time he has been fought: he comes back from afar with both.
    public override string Keep() => IsOn ? FormattableString.Invariant($"{_health};{_clock}") : "";

    public override void Recall(string kept)
    {
        if (kept.Split(';') is not [var health, var clock]) return;
        (_health, _clock, _side) = (double.Parse(health, CultureInfo.InvariantCulture), int.Parse(clock, CultureInfo.InvariantCulture), Way.North);
        Look(true);
        Become(Doing.Coming);
    }

    public override void Arrive()
    {
        if (Room.Trial.Trial.HasHeartLeft) GiveHeart();
    }

    private void GiveHeart() => Room.Trial.Trial.GiveHeart(Room.WorldX(MiddleX - 8), Room.WorldY(MiddleY - 24));

    public override void Update()
    {
        _frames++;
        if (Room.HasDone(Beaten)) return;
        if (_noHurt > 0) _noHurt--;
        _time++;
        var (x, y) = SkyRoom.Link;
        if (_doing == Doing.Waiting)
        {
            if (y > MiddleY + 90) return;
            Game.Sound.PlayMusic(MusicTrack.Boss);
            Look(true);
            _side = Way.North;
            Become(Doing.Coming);
            Game.Sound.PlayEffect(SoundEffect.Thunder);
            return;
        }
        Age();
        FlyBalls(x, y);
        KeepBombs();
        switch (_doing)
        {
            case Doing.Coming: Come(); break;
            case Doing.BreathingOut: BreatheOut(x, y); break;
            case Doing.BreathingIn: BreatheIn(x, y); break;
            case Doing.Down: LieDown(); break;
            case Doing.Leaving: Leave(); break;
            case Doing.Warning: Warn(); break;
            case Doing.Crossing: Cross(x, y); break;
            case Doing.Coiled: Coil(x, y); break;
            case Doing.Circling: Circle(x, y); break;
            case Doing.Dying: Die(); break;
        }
    }

    private void Become(Doing what) => (_doing, _time) = (what, 0);

    private void Age()
    {
        if (_doing == Doing.Dying) return;
        _clock++;
        int rage = _clock < TimeLimit ? 0 : Math.Min(MostRage, 1 + (_clock - TimeLimit) / (Angrier * FramesPerSecond));
        if (rage <= _rage) return;
        _rage = rage;
        Game.Sound.PlayEffect(SoundEffect.Quake);
    }

    private void Blow(Way way, double force) => (Room.Trial.Wind.Way, Room.Trial.Wind.Force) = (way, force);

    // ---- breath

    private (double X, double Y) Beside(double far) =>
        (MiddleX + _side.X() * (WideX + far), MiddleY + _side.Y() * (WideY + far));

    private bool _isNear;

    private void Come()
    {
        Blow(_side.Turned(2), Wind.Air);
        var (farX, farY) = Beside(190);
        var (x, y) = Beside(34);
        if (!_isNear) _isNear = _body.SwimTo(farX, farY, Swim * 1.5 * Faster, 0.07);
        else if (_body.SwimTo(x, y, Swim * Faster, 0.12))
        {
            _isNear = false;
            Become(Doing.BreathingOut);
            Game.Sound.PlayEffect(SoundEffect.BigFlap);
        }
    }

    private (double X, double Y) Mouth => (_body.X + Math.Cos(_body.Heading) * 26, _body.Y + Math.Sin(_body.Heading) * 26);

    private void BreatheOut(int x, int y)
    {
        _body.Heading = Math.Atan2(-_side.Y(), -_side.X()) + Math.Sin(_time * 0.05) * 0.12;
        Blow(_side.Turned(2), _time < 30 ? Wind.Breeze : Wind.Storm * 0.9);
        if (_time % (int)(44 / Faster) == 20)
        {
            var (mx, my) = Mouth;
            double way = Math.Atan2(y - 8 - my, x - mx) + (_random.NextDouble() - 0.5) * 0.5;
            _balls.Add(new Ball { X = mx, Y = my, SpeedX = Math.Cos(way) * BallSpeed * Faster, SpeedY = Math.Sin(way) * BallSpeed * Faster });
            Game.Sound.PlayEffect(SoundEffect.FireRod);
        }
        if (_time < Breath) return;
        Become(Doing.BreathingIn);
        Game.Sound.PlayEffect(SoundEffect.Whirlpool);
    }

    private void BreatheIn(int x, int y)
    {
        Blow(_side, _time < 30 ? Wind.Breeze : Wind.Storm * 0.9);
        var (mx, my) = Mouth;
        bool isFed = _time > 20 && Room.Blows((int)mx - 20, (int)my - 20, 40, 40, BlowKind.Bomb).Any();
        foreach (var bomb in Game.Actors.OfType<Ancilla>().Where(one => one.Id == AncillaId.Bomb).ToList())
        {
            double far = Math.Sqrt(Math.Pow((bomb.X & 511) + 8 - mx, 2) + Math.Pow((bomb.Y & 511) + 8 - my, 2));
            if (far > MouthReach) continue;
            bomb.Remove();
            isFed = true;
        }
        if (isFed)
        {
            Blow(_side, 0);
            Game.Sound.PlayEffect(SoundEffect.Explosion);
            _taken = 0;
            Become(Doing.Down);
            return;
        }
        if (Math.Abs(x - mx) < BiteReach && Math.Abs(y - 8 - my) < BiteReach && Game.Link.CurrentMove == null)
        {
            EndCharms();
            Hurt(TwoHearts);
            Room.Trial.Flight.Throw(MiddleX, MiddleY + 10);
        }
        if (_time < Breath) return;
        ChooseSide();
        Become(Doing.Leaving);
    }

    private void ChooseSide()
    {
        Way[] ways = [Way.North, Way.East, Way.West];
        ways = [.. ways.Where(way => way != _side)];
        _side = ways[_random.Next(ways.Length)];
    }

    // The bomb went off inside it: its head falls on the island.
    private void LieDown()
    {
        if (_time <= 24)
        {
            double way = Math.Atan2(-_side.Y(), -_side.X());
            _body.MoveTo(_body.X + Math.Cos(way) * 3.2, _body.Y + Math.Sin(way) * 3.2);
            if (_time == 24) Game.Sound.PlayEffect(SoundEffect.Quake);
            return;
        }
        StrikeCrest();
        if (_doing != Doing.Down || _time < Stunned && _taken < Full / Openings) return;
        ChooseSide();
        Become(Doing.Leaving);
    }

    // Away from the island, and then what its health makes it do.
    private void Leave()
    {
        Blow(Room.Trial.Wind.Way, 0);
        double outX = _body.X + (_body.X - MiddleX) * 2, outY = _body.Y < MiddleY ? -140 : 640;
        if (Math.Abs(_body.X - MiddleX) < 40) outX = _body.X + 200;
        _body.SwimTo(outX, outY, Swim * 1.3 * Faster, 0.09);
        bool isGone = _body.X is < -30 or > 540 || _body.Y is < 20 or > 530;
        if (!isGone && _time < 200) return;
        if (_health > Full * 2 / 3) Become(Doing.Coming);
        else if (_health > Full / 3) Become(Doing.Warning);
        else
        {
            _body.Half = 24;
            Become(Doing.Circling);
        }
    }

    // ---- coiled on the island

    private bool _comesFromEast;

    private void Warn()
    {
        if (_time == 1)
        {
            _comesFromEast = _random.Next(2) == 0;
            _body.Put(_comesFromEast ? 620 : -110, MiddleY, _comesFromEast ? Math.PI : 0);
            Game.Sound.PlayEffect(SoundEffect.Thunder);
        }
        if (_time < (int)(Warning / Faster)) return;
        _far = 0;
        Become(Doing.Crossing);
    }

    private void Cross(int x, int y)
    {
        int ahead = _comesFromEast ? -1 : 1;
        const int Turn = 34;
        double turnX = MiddleX + ahead * 100;
        if (_far == 0)
        {
            _body.MoveTo(_body.X + ahead * CoilSpeed * Faster, MiddleY);
            if (_body.X * ahead >= turnX * ahead)
            {
                _far = y < MiddleY ? 1 : -1;
                _angle = 0;
            }
        }
        else if (_angle < Math.PI)
        {
            _angle = Math.Min(Math.PI, _angle + CoilSpeed * Faster / Turn);
            _body.MoveTo(turnX + ahead * Math.Sin(_angle) * Turn, MiddleY + _far * Turn * (1 - Math.Cos(_angle)));
        }
        else
        {
            _body.MoveTo(_body.X - ahead * CoilSpeed * Faster, MiddleY + _far * Turn * 2);
            if (_body.X * ahead <= (MiddleX - ahead * 10) * ahead)
            {
                _taken = 0;
                Become(Doing.Coiled);
                Game.Sound.PlayEffect(SoundEffect.Quake);
            }
        }
        TouchBody(x, y);
    }

    private void Coil(int x, int y)
    {
        TouchBody(x, y);
        StrikeCrest();
        if (_doing != Doing.Coiled) return;
        int charging = (int)(Charging / Faster);
        if (_time == charging)
        {
            Game.Sound.PlayEffect(SoundEffect.Thunder);
            bool isStruck = (y - MiddleY) * _far < 0 && y > MiddleY - WideY - 8 && y < MiddleY + WideY + 16;
            if (isStruck) Hurt(TwoHearts);
        }
        if (_time < Coiled && _taken < Full / Openings) return;
        Become(Doing.Leaving);
    }

    // Lying there it stings whoever touches it; over it is the way.
    private void TouchBody(int x, int y)
    {
        if (Game.Link.CurrentMove != null || Game.Link.Z > 6) return;
        if (_body.Under(x, y - 4, -2) is not { } at) return;
        if (_doing == Doing.Coiled && at.Along < 34) return;    // (its head lies still)
        EndCharms();
        Hurt(OneHeart);
        double side = at.Across >= 0 ? 1 : -1;
        var (px, py) = _body.Place(at.Along, side * (_body.Half + 12));
        Room.Trial.Wind.Carry(Math.Clamp(px - x, -3, 3), Math.Clamp(py - (y - 4), -3, 3));
    }

    // ---- the ride

    private void Circle(int x, int y)
    {
        var before = _rider;
        // it swims after a place a little ahead of it on its ring
        double at0 = Math.Atan2((_body.Y - MiddleY) / RingY, (_body.X - MiddleX) / RingX);
        double out0 = Math.Sqrt(Math.Pow((_body.X - MiddleX) / RingX, 2) + Math.Pow((_body.Y - MiddleY) / RingY, 2));
        double speed = out0 > 1.25 ? Swim : RideSpeed * (_rider == null ? 1.3 : 1) * (1 + 0.1 * _rage);
        _body.SwimTo(MiddleX + Math.Cos(at0 + Ahead) * RingX * 1.02, MiddleY + Math.Sin(at0 + Ahead) * RingY * 1.02, speed, speed * 0.02);
        bool isOnIsland = IsIsland(x, y);
        // where he stood on its back goes on with it
        if (before is { } stood && !isOnIsland && Game.Link.Z < 2)
        {
            var (tx, ty) = _body.Place(stood.Along, stood.Across);
            Room.Trial.Wind.Carry(tx - _stoodX, ty - _stoodY);
        }
        var under = isOnIsland ? null : _body.Under(x, y - 4, 2);
        SetFloor(under != null);
        bool isInAir = Game.Link.CurrentMove != null || Game.Link.Z > 2;
        if (under is { } at)
        {
            _rider = at;
            (_stoodX, _stoodY) = _body.Place(at.Along, at.Across);
        }
        else _rider = null;
        if (under == null || isInAir && _ride == 0)
        {
            if (under == null && !isInAir) EndRide();
            if (_rider == null && _ride == 0 && _time % (int)(150 / Faster) == 75) Spit(x, y);
            return;
        }
        Ride(at: _rider.Value, isInAir);
    }

    private double _stoodX, _stoodY;

    private void Ride((double Along, double Across) at, bool isInAir)
    {
        if (_ride++ == 0)
        {
            (_taken, _nextBolt) = (0, FirstBolt);
            Game.Sound.PlayEffect(SoundEffect.Land);
        }
        if (_ride == _nextBolt) _glow = at.Across < 0 ? -1 : 1;
        if (_glow != 0 && _ride == _nextBolt + Glow)
        {
            _bolts.Add((0, _glow));
            _glow = 0;
            _nextBolt += (int)(BoltEvery / Faster);
            Game.Sound.PlayEffect(SoundEffect.Thunder);
        }
        for (int i = _bolts.Count - 1; i >= 0; i--)
        {
            var (along, side) = _bolts[i];
            _bolts[i] = (along + BoltSpeed, side);
            if (!isInAir && Math.Abs(along - at.Along) < 9 && at.Across * side > 1) Hurt(TwoHearts);
            if (along > Serpent.Length) _bolts.RemoveAt(i);
        }
        double was = _taken;
        StrikeCrest();
        if (_doing != Doing.Circling) return;
        if (_taken > was) _lastStrike = _ride;
        if (_ride - _lastStrike < RideTime && _taken < Full / Openings) return;
        Game.Sound.PlayEffect(SoundEffect.BigFlap);
        EndRide();
        Room.Trial.Flight.Throw(MiddleX, MiddleY + 10);
    }

    private int _lastStrike;

    private void EndRide()
    {
        (_ride, _glow, _lastStrike) = (0, 0, 0);
        _bolts.Clear();
    }

    private static bool IsIsland(int x, int y) => CourageMaps.Eye.IsLand(x >> 4, y - 4 >> 4);

    // Over its back the sky holds him: he walks and strikes there as on any floor.
    private void SetFloor(bool isFloor)
    {
        if (_isFloor == isFloor) return;
        _isFloor = isFloor;
        if (isFloor) Ground.Set(0, 0, 64, 64, TileBehavior.Floor);
        else Ground.Restore(CourageMaps.Eye, 0, 0, 64, 64);
    }

    private void Spit(int x, int y)
    {
        double way = Math.Atan2(y - 8 - _body.Y, x - _body.X);
        _balls.Add(new Ball { X = _body.X, Y = _body.Y, SpeedX = Math.Cos(way) * BallSpeed, SpeedY = Math.Sin(way) * BallSpeed });
        Game.Sound.PlayEffect(SoundEffect.FireRod);
    }

    // ---- what both do to each other

    private void StrikeCrest()
    {
        if (_noHurt > 0 || _taken >= Full / Openings) return;
        var (x, y) = _body.At(12);
        var blow = Room.Blows((int)x - 20, (int)y - 20, 40, 40, BlowKind.AnySword | BlowKind.AnyArrow | BlowKind.Hammer | BlowKind.Bomb | BlowKind.FireRod | BlowKind.IceRod |
            BlowKind.Somaria | BlowKind.Byrna | BlowKind.Thrown | BlowKind.OwnWeapon | BlowKind.Boomerang | BlowKind.Hookshot).FirstOrDefault();
        if (blow == null) return;
        double worth = blow.Is(BlowKind.Spin | BlowKind.Bomb) ? 4 : blow.Is(BlowKind.Dash | BlowKind.Hammer | BlowKind.SilverArrow) ? 3 :
            blow.Is(BlowKind.Sword | BlowKind.FireRod | BlowKind.IceRod | BlowKind.OwnWeapon) ? 2 : blow.Is(BlowKind.Hookshot | BlowKind.Boomerang) ? 0 : 1;
        _noHurt = NoHurt;
        if (worth == 0)
        {
            Game.Sound.PlayEffect(SoundEffect.Tink);
            return;
        }
        worth = Math.Min(worth, Full / Openings - _taken);
        (_health, _taken) = (Math.Max(0, _health - worth), _taken + worth);
        Game.Sound.PlayEffect(SoundEffect.BossHit);
        if (_health > 0.01) return;
        EndRide();
        Blow(Way.North, 0);
        _balls.Clear();
        if (_isFloor) Room.Trial.Flight.Throw(MiddleX, MiddleY + 10);
        Become(Doing.Dying);
    }

    private void Hurt(int amount)
    {
        if (Game.Link.Blinking > 0 || Game.Link.CurrentMove is { Untouchable: true }) return;
        Game.Link.Damage(amount * (2 + _rage) / 2);
    }

    // Its bite and its body end the cape and the ring of Byrna, as Moldorm's touch does.
    private static void EndCharms() => Tactics.EndCharms();

    private void FlyBalls(int x, int y)
    {
        var wind = Room.Trial.Wind;
        for (int i = _balls.Count - 1; i >= 0; i--)
        {
            var ball = _balls[i];
            (ball.X, ball.Y, ball.Left) = (ball.X + ball.SpeedX + wind.X * 0.3, ball.Y + ball.SpeedY + wind.Y * 0.3, ball.Left - 1);
            bool isStruck = Room.Blows((int)ball.X - 7, (int)ball.Y - 7, 14, 14, BlowKind.AnySword | BlowKind.Hammer).Any();
            bool isTouching = Math.Abs(ball.X - x) < 11 && Math.Abs(ball.Y - (y - 8)) < 12 && Game.Link.Z < 14;
            if (isTouching) Hurt(OneHeart);
            if (isStruck) Game.Sound.PlayEffect(SoundEffect.Poof);
            if (isStruck || isTouching || ball.Left <= 0) _balls.RemoveAt(i);
        }
    }

    // Without bombs there is no way on: some lie there again.
    private void KeepBombs()
    {
        if (_clock % 240 != 100 || _health <= Full * 2 / 3 || Game.Link.Bombs > 0) return;
        if (Game.Actors.OfType<Sprite>().Any(one => one.Exists && one.GameType == SpriteId.Bombs4)) return;
        Game.Sprites[SpriteId.Bombs4].SpawnAnyway(Room.WorldX(MiddleX - 60 + _random.Next(120)), Room.WorldY(MiddleY + 20));
    }

    private void Die()
    {
        if (_time < 50) SetFloor(Game.Link.CurrentMove == null && _isFloor && _time < 3);
        _body.MoveTo(_body.X + Math.Cos(_body.Heading) * 0.5, _body.Y + Math.Sin(_body.Heading) * 0.5);
        if (_time % 14 == 0) Game.Sound.PlayEffect(SoundEffect.Explosion);
        if (_time < Dying) return;
        SetFloor(false);
        Room.Do(Beaten);
        Look(false);
        Game.Sound.PlayMusic(MusicTrack.BossBeaten);
        GiveHeart();
    }

    // ---- what is seen

    public override void Draw()
    {
        if (_doing == Doing.Waiting || Room.HasDone(Beaten)) return;
        if (_doing == Doing.Warning && _frames % 8 < 5)
            for (int x = MiddleX - 128; x < MiddleX + 128; x += 16) Room.Lay(s_line, x, MiddleY - 16, 0.5);
        if (_doing == Doing.Coiled && _time < Charging / Faster && _frames % 10 < 6) Light(0.15 + 0.35 * _time * Faster / Charging);
        if (_doing == Doing.Coiled && _time - (int)(Charging / Faster) is >= 0 and < 14)
        {
            Light(0.9);
            for (int i = -2; i <= 2; i++) Room.Lay(s_strike, MiddleX - 12 + i * 44, MiddleY - _far * 62 - 90 + Math.Abs(i) * 6);
        }
        if (_doing != Doing.Warning && (_doing != Doing.Dying || _time < 120 || _time % 4 < 2))
            _body.Draw(Room, _doing is Doing.BreathingOut or Doing.BreathingIn or Doing.Dying, _noHurt > NoHurt - 10 && _noHurt % 4 < 2 || _doing == Doing.Dying && _time % 6 < 3, _glow, _bolts, _frames);
        foreach (var ball in _balls)
            Game.Graphics.DrawWorld(s_ball, 0, Room.WorldX(0) + ball.X - 8, Room.WorldY(0) + ball.Y - 8, new PictureStyle { Priority = 3, InFront = true, Scale = _frames % 6 < 3 ? 1 : 0.8 });
        if (_doing == Doing.Dying)
            for (int i = 0; i < 6; i++)
            {
                var (x, y) = _body.At((_time * 7 + i * 83) % Serpent.Length);
                double size = (_time + i * 5) % 20 / 10.0;
                Game.Graphics.DrawWorld(s_ball, 0, Room.WorldX(0) + x - 8, Room.WorldY(0) + y - 8, new PictureStyle { Priority = 3, InFront = true, Scale = 1 + size, Opacity = 1 - size / 2.2, Adds = true });
            }
    }

    private void Light(double opacity)
    {
        for (int y = MiddleY - WideY + 5; y < MiddleY + WideY; y += 16)
        for (int x = MiddleX - 128; x < MiddleX + 128; x += 16)
            if ((y + 8 - MiddleY) * _far < 0 && CourageMaps.Eye.Kind(x + 8 >> 4, y + 8 >> 4) == SkyMap.Stone) Room.Lay(s_flash, x, y, opacity);
    }

    private static ModImage DrawStrike()
    {
        var pen = new Pen(24, 128);
        (int X, int Y)[] way = [(12, 0), (5, 26), (17, 50), (7, 78), (18, 100), (11, 127)];
        foreach (var (thick, color) in new[] { (7, Recolor.Rgb(248, 160, 40)), (4, Recolor.Rgb(255, 232, 96)), (2, Recolor.Rgb(255, 255, 255)) })
            for (int i = 0; i + 1 < way.Length; i++) pen.Line(way[i].X, way[i].Y, way[i + 1].X, way[i + 1].Y, thick, color);
        return pen.Done();
    }

    /// <summary>Its health and the time before it enrages.</summary>
    public void DrawBar(UiPainter p)
    {
        if (!IsOn || Room.Trial.Here != Room || Game.World.Module == GameModule.GameOver) return;
        BossFights.DrawBar(p, "Galemaw", Math.Clamp(_health / Full, 0, 1), _rage, Math.Max(0, (TimeLimit - _clock + FramesPerSecond - 1) / FramesPerSecond));
    }
}
