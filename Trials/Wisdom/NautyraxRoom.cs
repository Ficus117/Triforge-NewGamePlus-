using Triforge.Api;
using Triforge.Presentation.Ui;

namespace NewGamePlus.Wisdom;

/// <summary>
/// The last room: three pools with water for two. Nautyrax' shell stops everything; only out of the water does its soft body
/// lie open. Two levers move the water, each between the middle pool and one at the side. At two thirds of its health it
/// learns to slip into the full pool beside its own; at one third it pulls the levers itself, and only ice on a pool stops it.
/// </summary>
internal sealed class NautyraxRoom : PlainRoom
{
    private enum Does { Rises, Swims, Aims, Spins, Returns, Leaps, Lies, Crawls, Falls }

    private const int Across = 256, Down = 256, Wall = 72, PoolTop = 120, PoolHeight = 72;
    private const int West = 0, Middle = 1, East = 2, None = -1;
    private static readonly (int X, int Width)[] s_pools = [(24, 56), (96, 64), (176, 56)];
    private static readonly int[] s_levers = [80, 160];    // (the left: West and Middle; the right: Middle and East)

    private const int Start = 190;                       // (Link comes so far before it begins)
    private const int PourFrames = 36, Second = 60;
    private const int Full = 300, AStrike = 8, Weakest = 2;    // (its health, and the most a strike does: that of the Golden Sword)
    private const int OpenFor = 5 * Second, OpenInRage = 3 * Second, RageAfter = 150 * Second;
    private const int IceLasts = 10 * Second, Glows = Second, ThinksFor = 2 * Second;
    private const int BlindFor = 3 * Second;
    private const double LeapSpeed = 2.6, SpinSpeed = 3.1, CrawlSpeed = 1.4, SpinReach = 130;
    private const int ContactDamage = 3, SpinDamage = 5, NoDamage = 2;

    private readonly Trial _trial;
    private readonly Nautyrax _type;
    private readonly InkShot _ink;
    private readonly Action _leave;
    private readonly WaterPicture[] _water;
    private readonly bool[] _isFull = new bool[3];
    private readonly double[] _shown = new double[3];

    private Sprite _boss;
    private bool _isOn;
    private Does _does;
    private int _time, _home, _next, _frames, _ice = None, _iceLeft, _pourLeft, _mind, _glow = None, _blind, _turn, _shots;
    private double _x, _y, _fromX, _fromY, _toX, _toY, _speedX, _speedY, _health;
    private bool _spinsNext;

    public NautyraxRoom(ModContext context, Temple temple, RoomId id, Trial trial, Func<int> hardness, Action leave) : base(temple, id, Across, Down, Wall)
    {
        (_trial, _hardnessOf, _leave) = (trial, hardness, leave);
        _type = context.RegisterSprite(new Nautyrax { Room = this });
        _ink = context.RegisterSprite(new InkShot { Room = this });
        _water = s_pools.Select(pool => new WaterPicture(pool.Width)).ToArray();
        ToDrain = AddFoot(Lock.Bars);
        Out = AddDoor(112, Lock.Bars);
        for (int i = 0; i < s_levers.Length; i++)
        {
            int lever = i;
            Things.Add(new Thing(s_levers[i], Wall - 10, () => Pull(lever, byLink: true)));
        }
        var pools = context.AddSpot("WisdomPool", "A pool before Nautyrax");
        pools.Causes = SpotCause.Hit;
        pools.HitBy = BlowKind.AnyIce | BlowKind.AnyFire;
        pools.Mode = SpotMode.Repeats;
        (pools.Width, pools.Height) = (48, PoolHeight);
        pools.Started = (spot, _) => Shot((int)spot.Tag, spot.LastBlow.Is(BlowKind.AnyIce));
        for (int i = 0; i < s_pools.Length; i++) pools.Place(id, s_pools[i].X + (s_pools[i].Width - 48) / 2, PoolTop).Tag = i;
    }

    private readonly Func<int> _hardnessOf;

    public Way ToDrain { get; }

    /// <summary>The way out behind it, open once it is beaten.</summary>
    public Way Out { get; }

    private bool IsRage => _frames > RageAfter;
    private double Quicker => IsRage ? 1.5 : 1;
    private double Most => Full * (4 + _hardnessOf()) / 5.0;
    private int Phase => _health > Most * 2 / 3 ? 1 : _health > Most / 3 ? 2 : 3;
    private bool IsInWater => _does is Does.Rises or Does.Swims or Does.Aims;

    private static double CenterOf(int pool) => s_pools[pool].X + s_pools[pool].Width / 2.0;
    private const double Deep = PoolTop + PoolHeight / 2.0 + 14;

    public bool IsInside(int worldX, int worldY) => worldX - WorldX(0) is > Side and < Across - Side && worldY - WorldY(0) is > Wall - 8 and < Down - Foot;

    // ---- As Link comes ----

    public override void Entered()
    {
        foreach (var old in Game.Actors.OfType<Sprite>().Where(one => one.Exists && (one.ModType == _type || one.ModType == _ink)).ToList()) old.Remove();
        (_boss, _isOn, _ice, _glow, _blind, _pourLeft, _frames) = (null, false, None, None, 0, 0, 0);
        (_isFull[West], _isFull[Middle], _isFull[East]) = (true, true, false);
        for (int i = 0; i < 3; i++) _shown[i] = _isFull[i] ? 1 : 0;
        ToDrain.IsRaised = true;
        Out.IsRaised = _trial.IsWon;
        base.Entered();
        Settle();
        if (_trial.HasHeartLeft) GiveHeart();
    }

    private void GiveHeart() => _trial.GiveHeart(WorldX(Across / 2 - 8), WorldY(208));

    private void Begin()
    {
        Move(ToDrain, up: false);
        (_isOn, _home, _health, _does, _time, _mind, _spinsNext) = (true, Middle, Most, Does.Rises, 90, 0, false);
        (_x, _y) = (CenterOf(Middle), Deep);
        Game.Sound.PlayMusic(MusicTrack.Boss);
        _boss = _type.Spawn(WorldX((int)_x - 8), WorldY((int)_y - 16), one =>
        {
            one.IgnoresFloor = one.NotAnEnemy = one.AlwaysActive = true;
            one.DrawPriority = 2;
        });
    }

    // ---- The water ----

    /// <summary>A lever: the water goes from the full one of its two pools into the empty one. Ice on either holds it.</summary>
    private void Pull(int lever, bool byLink)
    {
        if (_pourLeft > 0) return;
        Game.Sound.PlayEffect(SoundEffect.Switch);
        int one = lever, other = lever + 1;
        if (_isFull[one] == _isFull[other] || _ice == one || _ice == other)
        {
            Game.Sound.PlayEffect(SoundEffect.Clank);
            return;
        }
        int from = _isFull[one] ? one : other;
        // (it feels the water go)
        if (_isOn && byLink && Phase >= 2 && IsInWater && _home == from && Beside(from) is var refuge and not None) LeapTo(refuge);
        (_isFull[one], _isFull[other]) = (_isFull[other], _isFull[one]);
        _pourLeft = PourFrames;
        _mind = 0;
        Game.Sound.PlayEffect(SoundEffect.WaterDrain);
        Rule();
    }

    // A full pool beside another, with no ice on it.
    private int Beside(int pool)
    {
        for (int i = 0; i < 3; i++)
            if (Math.Abs(i - pool) == 1 && _isFull[i] && _ice != i) return i;
        return None;
    }

    private void Shot(int pool, bool isIce)
    {
        if (!isIce)
        {
            if (_ice == pool) Thaw();
            return;
        }
        if (_ice != None || !_isFull[pool] || _pourLeft > 0) return;
        if (_isOn && _home == pool && _does is not (Does.Lies or Does.Crawls or Does.Falls)) return;    // (its own breaks at once)
        (_ice, _iceLeft) = (pool, IceLasts);
        Game.Sound.PlayEffect(SoundEffect.IceRod);
        Rule();
        Settle();
    }

    private void Thaw()
    {
        _ice = None;
        Game.Sound.PlayEffect(SoundEffect.Flame);
        Rule();
        Settle();
    }

    protected override void Lay()
    {
        base.Lay();
        for (int i = 0; i < 3; i++)
            if (_isFull[i] && (_shown[i] >= 1 || _ice == i)) Set(s_pools[i].X, PoolTop, s_pools[i].Width, PoolHeight, _ice == i ? TileBehavior.Ice : TileBehavior.DeepWater);
    }

    private void Settle()
    {
        bool swims = UnderLink == TileBehavior.DeepWater;
        if (swims && Game.Link.State == LinkState.Ground) Swimmer.Float();
        else if (!swims && Game.Link.State == LinkState.Swimming) Swimmer.Stand();
    }

    // ---- Each frame ----

    public override void Update()
    {
        base.Update();
        if (!Game.World.IsPlaying) return;
        if (_blind > 0) _blind--;
        if (!_isOn)
        {
            if (!_trial.IsWon && LinkY < Start) Begin();
            else if (_trial.IsWon && Out.IsRaised && LinkY < Wall - 20) _leave();
        }
        else if (_does != Does.Falls) _frames++;
        for (int i = 0; i < 3; i++) _shown[i] = Math.Clamp(_shown[i] + (_isFull[i] ? 1.0 : -1.0) / PourFrames, 0, 1);
        if (_pourLeft > 0 && --_pourLeft == 0)
        {
            Rule();
            Settle();
        }
        if (_ice != None && --_iceLeft <= 0) Thaw();
    }

    public void Act(Sprite boss)
    {
        if (_boss != boss || !_isOn)
        {
            boss.Remove();    // (of a saved state: its room has begun anew)
            return;
        }
        boss.Health = 200;
        if (_time > 0) _time--;
        switch (_does)
        {
            case Does.Rises: if (_time == 0) Swim(); break;
            case Does.Swims: InPool(); break;
            case Does.Aims: Aim(boss); break;
            case Does.Spins: Spin(); break;
            case Does.Returns: if (Go(_toX, _toY, SpinSpeed * Quicker)) Land(); break;
            case Does.Leaps: if (Go(_toX, _toY, LeapSpeed * Quicker)) { _home = _next; Land(); } break;
            case Does.Lies: if (_time == 0) Crawl(); break;
            case Does.Crawls: if (Go(_toX, _toY, CrawlSpeed * Quicker)) { _home = _next; Land(); } break;
            case Does.Falls: End(boss); return;
        }
        if (Phase == 3) Think();
        (boss.X, boss.Y) = (WorldX((int)Math.Round(_x) - 8), WorldY((int)Math.Round(_y) - 16));
        bool isOpen = _does == Does.Lies;
        boss.Invincible = boss.SwordClinks = boss.DeflectsArrows = !isOpen;
        boss.ContactDamage = _does is Does.Spins or Does.Returns ? SpinDamage : _does is Does.Rises or Does.Lies ? NoDamage : ContactDamage;
        boss.Harmless = _does is Does.Rises or Does.Lies;
        boss.CheckContactWithLink();
    }

    private void Swim() => (_does, _time) = (Does.Swims, (int)((Phase == 1 ? 110 : 85) / Quicker));

    // The water it came to may be gone by now.
    private void Land()
    {
        (_x, _y) = (_toX, _toY);
        if (_isFull[_home] && _ice != _home)
        {
            Game.Sound.PlayEffect(SoundEffect.BigSplash);
            Swim();
        }
        else Strand();
    }

    private void Strand()
    {
        (_does, _time) = (Does.Lies, IsRage ? OpenInRage : OpenFor);
        Game.Sound.PlayEffect(SoundEffect.Land);
    }

    private void InPool()
    {
        if (!_isFull[_home])
        {
            if (_pourLeft == 0) Strand();
            return;
        }
        // it swims to and fro under Link's eyes
        var (left, width) = s_pools[_home];
        _x += Math.Clamp(Math.Clamp(LinkX + 8, left + 22, left + width - 22) - _x, -.5, .5);
        if (_time > 0) return;
        int nearest = Enumerable.Range(0, 3).Where(pool => _isFull[pool] && _ice != pool).OrderBy(pool => Math.Abs(CenterOf(pool) - LinkX - 8)).First();
        if (nearest != _home) LeapTo(nearest);
        else if (_spinsNext) BeginSpin();
        else
        {
            (_does, _time, _shots) = (Does.Aims, (int)(50 / Quicker), 0);
            _turn = 0;
        }
        _spinsNext = !_spinsNext;
    }

    private void LeapTo(int pool)
    {
        (_does, _next, _toX, _toY) = (Does.Leaps, pool, CenterOf(pool), Deep);
        (_fromX, _fromY) = (_x, _y);
        Game.Sound.PlayEffect(SoundEffect.BigSplash);
    }

    private void Aim(Sprite boss)
    {
        if (!_isFull[_home])
        {
            if (_pourLeft == 0) Strand();
            return;
        }
        if (_time > 0) return;
        int most = Phase == 1 ? 3 : 5;
        if (_shots++ == most)
        {
            Swim();
            return;
        }
        // a line of ink, each where Link is then
        double angle = Math.Atan2(LinkY + 12 - (_y - 16), LinkX + 8 - _x);
        _ink.Shoot(boss, angle);
        boss.PlaySound(SoundEffect.SmallSplash);
        _time = (int)(14 / Quicker);
    }

    private void BeginSpin()
    {
        double dx = LinkX + 8 - _x, dy = LinkY + 20 - _y, far = Math.Max(1, Math.Sqrt(dx * dx + dy * dy)), speed = SpinSpeed * Quicker;
        (_does, _speedX, _speedY, _time) = (Does.Spins, dx / far * speed, dy / far * speed, (int)(SpinReach / speed));
        (_toX, _toY) = (_x, Deep);
        Game.Sound.PlayEffect(SoundEffect.Spin);
    }

    private void Spin()
    {
        _x += _speedX;
        _y += _speedY;
        if (_x is < Side + 22 or > Across - Side - 22) _speedX = -_speedX;
        if (_y is < Wall + 30 or > Down - Foot - 2) _speedY = -_speedY;
        if (_time == 0) _does = Does.Returns;
    }

    private bool Go(double x, double y, double speed)
    {
        double dx = x - _x, dy = y - _y, far = Math.Sqrt(dx * dx + dy * dy);
        if (far <= speed) return true;
        _x += dx / far * speed;
        _y += dy / far * speed;
        return false;
    }

    private void Crawl()
    {
        int pool = Enumerable.Range(0, 3).Where(one => _isFull[one] && _ice != one).OrderBy(one => Math.Abs(CenterOf(one) - _x)).FirstOrDefault(None);
        if (pool == None) return;
        (_does, _next, _toX, _toY) = (Does.Crawls, pool, CenterOf(pool), Deep);
    }

    // At the end it pulls the levers: the middle is not to stay dry while it swims beside it.
    private void Think()
    {
        int lever = _home == West ? 1 : 0;    // (the one that fills the middle from the other side)
        if (_isFull[Middle] || _home == Middle || !(IsInWater || _does is Does.Spins or Does.Returns))
        {
            (_mind, _glow) = (0, None);
            return;
        }
        if (++_mind < ThinksFor) return;
        if (_mind == ThinksFor) Game.Sound.PlayEffect(SoundEffect.SwordCharged);
        _glow = lever;
        if (_mind < ThinksFor + Glows) return;
        (_mind, _glow) = (0, None);
        Pull(lever, byLink: false);
    }

    // ---- Strikes ----

    /// <summary>A weapon strikes it: only its open body feels it, and no weapon more than a strong sword.</summary>
    public void Struck(DamageArgs hit)
    {
        if (hit.Sprite?.ModType != _type) return;
        int amount = hit.Amount;
        hit.Amount = 0;
        if (_does != Does.Lies || amount <= 0) return;
        int phase = Phase;
        _health -= Math.Clamp(amount / 2, Weakest, AStrike);
        Game.Sound.PlayEffect(SoundEffect.BossHit);
        _boss.HitFlash = 20;
        if (_health <= 0)
        {
            (_does, _time) = (Does.Falls, 150);
            _blind = 0;
        }
        else if (Phase != phase) Crawl();    // (it has had enough, and has learned)
    }

    /// <summary>What it does to Link, in its rage: twice as much.</summary>
    public void Strikes(DamageArgs hit)
    {
        if (IsRage && hit.Attacker is Sprite by && (by.ModType == _type || by.ModType == _ink)) hit.Amount *= 2;
    }

    public void Blind() => _blind = BlindFor;

    private void End(Sprite boss)
    {
        boss.Harmless = true;
        if (_time % 12 == 0)
        {
            Game.Sound.PlayEffect(SoundEffect.Explosion);
            _turn++;
        }
        if (_time > 0) return;
        boss.Remove();
        (_boss, _isOn) = (null, false);
        Game.Sound.PlayMusic(MusicTrack.BossBeaten);
        Move(ToDrain, up: true);
        GiveHeart();
        Move(Out, up: true);
    }

    // ---- As it is seen ----

    protected override void Paint(Canvas picture)
    {
        base.Paint(picture);
        foreach (int x in s_levers) Props.Lever(picture, x, Wall - 20);
        foreach (var (x, width) in s_pools)
        {
            picture.Fill(x - 2, PoolTop - 2, width + 4, PoolHeight + 4, Canvas.Ink);
            picture.Slabs(x, PoolTop, width, PoolHeight);
            picture.Each(x, PoolTop, width, PoolHeight, (u, v, old) => Canvas.Mix(old, Canvas.Deep, v < PoolTop + 8 ? .8 : .45));
        }
        for (int i = 0; i < s_levers.Length; i++)
        {
            // what it joins
            picture.Fill(s_levers[i] + 2, Wall - 28, 12, 5, Canvas.Ink);
            picture.Fill(s_levers[i] + 3, Wall - 27, 4, 3, Canvas.Rgb(90, 148, 231));
            picture.Fill(s_levers[i] + 9, Wall - 27, 4, 3, Canvas.Rgb(90, 148, 231));
        }
    }

    public override void Draw()
    {
        for (int i = 0; i < 3; i++)
            if (_shown[i] > 0) _water[i].Draw(_ice == i, WorldX(s_pools[i].X), WorldY(PoolTop), WorldY(PoolTop + PoolHeight), _shown[i]);
        if (_glow != None && WaterPicture.Beat / 4 % 2 == 0) 
        {
            Temple.Draw(Props.Glow, WorldX(s_levers[_glow] - 4), WorldY(Wall - 24));
            foreach (int pool in (int[])[_glow, _glow + 1])
                foreach (int y in (int[])[PoolTop - 3, PoolTop + PoolHeight])
                    Temple.Draw(s_pools[pool].Width == 64 ? Props.WideLine : Props.Line, WorldX(s_pools[pool].X), WorldY(y));
        }
        base.Draw();
    }

    public void DrawBoss(Sprite boss)
    {
        int beat = boss.Age / 14 % 2;
        bool faces = _does == Does.Crawls ? _toX >= _x : LinkX + 8 >= _x;
        switch (_does)
        {
            case Does.Rises:
                if (_time < 60) boss.Draw(NautyraxArt.Swims, beat, !faces, 0, 8 + _time / 6);
                break;
            case Does.Swims: boss.Draw(NautyraxArt.Swims, beat, !faces, 0, 8 + (boss.Age / 24 % 2)); break;
            case Does.Aims: boss.Draw(NautyraxArt.Aims, boss.Age / 4 % 2, !faces, 0, 8); break;
            case Does.Lies: boss.Draw(NautyraxArt.Lies, beat, !faces); break;
            case Does.Falls:
                if (_time / 3 % 2 == 0) boss.Draw(NautyraxArt.Lies, 1, !faces, _time % 3 - 1);
                DrawBlast(boss);
                break;
            case Does.Crawls: boss.Draw(NautyraxArt.Shell, 0, !faces, boss.Age / 6 % 2); break;
            case Does.Leaps:
                double way = Math.Abs(_toX - _fromX), gone = way == 0 ? 1 : Math.Abs(_x - _fromX) / way;
                Game.Graphics.DrawShadow((int)WorldX((int)_x), WorldY((int)_y) - 2);
                boss.Draw(NautyraxArt.Shell, boss.Age / 3 % NautyraxArt.Turns, !faces, 0, -(int)(28 * Math.Sin(Math.PI * gone)));
                break;
            default: boss.Draw(NautyraxArt.Shell, boss.Age / 2 % NautyraxArt.Turns, _speedX < 0); break;
        }
    }

    private void DrawBlast(Sprite boss)
    {
        int step = 11 - _time % 12, x = boss.X + 8 + _turn * 37 % 48 - 24, y = boss.Y - 8 + _turn * 23 % 36 - 18;
        Game.Graphics.DrawWorld(Props.Blast, Math.Min(2, step / 4), x - 16, y - 16);
    }

    /// <summary>At the foot of the picture, as for every boss of New Game +. Ink in Link's eyes comes before it.</summary>
    public void DrawHud(UiPainter painter)
    {
        if (!IsHere || !_isOn || Game.World.Module == GameModule.GameOver) return;
        int seconds = Math.Max(0, (RageAfter - _frames + Second - 1) / Second);
        BossFights.DrawBar(painter, "Nautyrax", (float)Math.Clamp(_health / Most, 0, 1), seconds, IsRage ? 1 : 0);
    }

    /// <summary>The blot goes with the picture of the game.</summary>
    public void DrawInk()
    {
        if (!IsHere || _blind == 0) return;
        double fade = Math.Min(1, _blind / 40.0);
        Game.Graphics.DrawWorld(NautyraxArt.Blot, 0, Game.Link.X + 8 - 64, Game.Link.Y + 12 - 56, new PictureStyle { Priority = 3, Opacity = fade });
    }
}
