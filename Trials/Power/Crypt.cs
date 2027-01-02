using Triforge.Api;

namespace NewGamePlus.Power;

/// <summary>
/// The Trial of Power: a crypt under the Dark World's cemetery. Its dead fall into heaps of bones and get up again, and the
/// heaps are what its doors are opened with. Three captains are to be carried back into their coffins; then the king wakes.
/// </summary>
internal sealed class Crypt
{
    private const int Second = 60, Tile = CryptPlan.Tile;
    private const int LongestHeap = 5 * Second, ShortestHeap = 3 * Second, LongestCaptains = 10 * Second, ShortestCaptains = 6 * Second;
    private const int ComesBack = 4 * Second;              // a skeleton that was ended, at its place again
    private const int LeftBehind = 3 * Second, Far = 20 * Tile;
    private const int WallmasterEvery = 11 * Second;

    private const int Falls = 2, GlideSpeed = 5;    // (the game's number for it; pixels a frame)
    private const int PictureWidth = 256, PictureHeight = 224;

    private const string Seen = "Seen";
    private const string WardDone = "Ward", MillDone = "Mill", StairDone = "Stair", SlabsDone = "Slabs", VigilDone = "Vigil";
    // what a captain laid to rest has given: his key, and that it was the big one
    private const string KeyTaken = "KeyTaken", KeyIsBig = "KeyIsBig", BigKey = "BigKey";

    public static Crypt Now { get; private set; }

    private readonly Adventure _adventure;
    private readonly Treasury _treasury;
    private readonly Trial _trial;
    private readonly Skeleton _skeleton;
    private readonly Captain[] _captains;
    private readonly Spikes _spikes;
    private readonly KeyDrop _keyDrop;
    private readonly CryptDark _dark;
    private readonly Tomb _tomb;
    private readonly King _king;
    private readonly Gate _throneGate;
    private readonly List<Fixture> _fixtures = [];
    private readonly List<Gate> _gates = [];
    private readonly List<Coffin> _coffins = [];
    private readonly Span[] _spans;
    private readonly Chamber[] _chambers;
    private readonly List<(int Chamber, int Index, int Frames)> _comingBack = [];
    private readonly Gate _stairGate, _wardGate, _millGate, _slabsGate, _vigilGate, _treasuryGate, _shortGate;
    private readonly Brazier[] _braziers;
    private readonly Plate _wardLeft, _wardRight, _bridgeWest, _bridgeEast, _millPlate, _slabsPlate;
    private readonly Chamber _vigil, _maze, _catacomb, _grave, _steps1, _treasury1;
    private readonly List<Sprite> _foes = [], _traps = [];
    private bool _isSecond;    // (those who come when the first are beaten are there)
    private Level _level, _passing;
    private bool _hasFairies;
    private Chamber _here;
    private bool _isIn;
    private int _clock;

    public Crypt(ModContext context, Adventure adventure, Treasury treasury, TrialHeart heart)
    {
        Now = this;
        (_adventure, _treasury) = (adventure, treasury);
        _trial = new Trial(context, adventure, heart, Pendant.Power);
        Pictures = new CryptPictures(context);
        Shots = context.RegisterSprite(new CryptShots(this, Pictures.Shots));
        _skeleton = context.RegisterSprite(new Skeleton(this, Pictures.Skeletons, Pictures.Heap, Pictures.Bow));
        _captains = Enum.GetValues<Rank>().Select(rank => context.RegisterSprite(new Captain(this, rank, Pictures.Captain(rank), Pictures.CaptainsHeap))).ToArray();
        _spikes = context.RegisterSprite(new Spikes(Pictures.Game));
        _keyDrop = context.RegisterSprite(new KeyDrop(this));
        _dark = new CryptDark(treasury, context.LoadImage("Content/light.png"), context.LoadImage("Content/dark.png"));
        _tomb = new Tomb(_trial, adventure, Pictures);
        CryptRooms.Make(_trial, context);
        _trial.Dungeon.MapScreen = () => new CryptMap(this);

        // B1
        _stairGate = Add(new Gate(this, StairDone, CryptPlan.EntranceWay.Part(0, 4, 2), Facing.Up));
        var collapseGate = Add(new Gate(this, "Guards", CryptPlan.CollapseWay.Part(0, 2, 2), Facing.Down));
        _vigilGate = Add(new Gate(this, VigilDone, CryptPlan.StepsWay1.Part(0, 10, 2), Facing.Up));
        Add(new Coffin(this, "StairCoffin", CryptPlan.Entrance.Part(1, 2), null));

        // B2
        _wardGate = Add(new Gate(this, WardDone, CryptPlan.BridgeWay.Part(3, 0, 1, 2), Facing.Left));
        var cellGate = Add(new Gate(this, "Cell", CryptPlan.CellWay.Part(0, 2, 2), Facing.Up));
        Add(new Gate(this, "Lock2", CryptPlan.LockWay2.Part(2, 0, 1, 2), Facing.Right, GateLock.Small));
        Add(new CrackedWall(this, "FairyWall", CryptPlan.FairyWay.Part(5, 0, 2, 2)));
        Add(new Coffin(this, "SwordCoffin", CryptPlan.SwordCrypt.Part(5, 3), Rank.Sword));
        _wardLeft = Add(new Plate(this, CryptPlan.Ward.Part(3, 3)));
        _wardRight = Add(new Plate(this, CryptPlan.Ward.Part(12, 8)));
        _bridgeWest = Add(new Plate(this, CryptPlan.Bridge.Part(3, 10, 2, 2)));
        _bridgeEast = Add(new Plate(this, CryptPlan.Bridge.Part(10, 10, 2, 2)));
        Add(new Post(this, CryptPlan.Bridge.Part(4, 3), () => _bridgeWest.IsDown || Has("SwordCoffin")));
        Add(new Post(this, CryptPlan.Bridge.Part(12, 8), () => _bridgeEast.IsDown || Has("SwordCoffin")));

        // B3
        _millGate = Add(new Gate(this, MillDone, CryptPlan.Mill.Part(10, 7, 2, 2), Facing.Right));
        _treasuryGate = Add(new Gate(this, "Barracks", CryptPlan.TreasuryWay.Part(14, 0, 1, 2), Facing.Left));
        Add(new Gate(this, "Lock3", CryptPlan.LockWay3.Part(4, 0, 1, 2), Facing.Left, GateLock.Small));
        Add(new Coffin(this, "BowCoffin", CryptPlan.BowCrypt.Part(5, 3), Rank.Bow));
        _millPlate = Add(new Plate(this, CryptPlan.Mill.Part(14, 2)));
        Add(new Post(this, CryptPlan.Mill.Part(9, 13), () => true));
        Add(new Post(this, CryptPlan.Mill.Part(2, 15), () => true));
        Belt = Add(new Belt(this));
        Add(new Crystal(this, CryptPlan.Mill.Part(4, 6)));
        Add(new Crystal(this, CryptPlan.Mill.Part(18, 4)));

        // B4
        _slabsGate = Add(new Gate(this, SlabsDone, CryptPlan.HammerWay.Part(2, 0, 1, 2), Facing.Left));
        _shortGate = Add(new Gate(this, "Short", CryptPlan.ShortWay.Part(0, 3, 2), Facing.Up));
        Add(new Coffin(this, "HammerCoffin", CryptPlan.HammerCrypt.Part(6, 3), Rank.Hammer));
        _slabsPlate = Add(new Plate(this, CryptPlan.Slabs.Part(1, 3, 2, 2)));
        _spans = CryptPlan.Spans.Select(area => Add(new Span(this, area))).ToArray();

        // B5
        var pitGate = Add(new Gate(this, "BonePit", CryptPlan.PitWay.Part(3, 0, 1, 2), Facing.Right));
        var graveGate = Add(new Gate(this, "Ossuary", CryptPlan.GraveWay.Part(0, 7, 2), Facing.Up));
        Add(new Gate(this, "KingsLock", CryptPlan.GraveWay.Part(0, 4, 2), Facing.Up, GateLock.Big));
        _throneGate = Add(new Gate(this, "Throne", CryptPlan.GraveWay.Part(0, 1, 2), Facing.Up));
        _king = new King(context, this);
        foreach (var fixture in _king.Fixtures) Add(fixture);

        _braziers = [.. CryptRooms.Braziers.Select(one => new Brazier(one.Area))];
        _grave = new("Grave", CryptPlan.KingsGrave with { Height = 18 });
        _vigil = new("Vigil", CryptPlan.Vigil, new(4, 10), new(11, 3)) { IsDark = true, EmptyOnce = VigilDone, Traps = [new(SpriteId.BigSpike, 14, 8)] };
        _maze = new("Maze", CryptPlan.Maze) { IsDark = true, Foes = [new(EnemyId.Gibdo, 16, 4), new(EnemyId.Gibdo, 24, 12), new(EnemyId.Gibdo, 40, 4)],
            Traps = [new(SpriteId.Firesnake, 8, 0), new(SpriteId.Firesnake, 12, 16), new(SpriteId.Firesnake, 36, 4), new(SpriteId.Firesnake, 46, 12)] };
        _catacomb = new("Catacomb", CryptPlan.Catacomb) { Foes = [new(EnemyId.Gibdo, 4, 3), new(EnemyId.Gibdo, 10, 3), new(EnemyId.Gibdo, 6, 10), new(EnemyId.Gibdo, 14, 10)], Traps = [new(SpriteId.Beamos, 10, 9), new(SpriteId.Firesnake, 4, 8), new(SpriteId.Firesnake, 16, 5)] };
        _steps1 = new("Steps1", CryptPlan.Steps1) { Traps = [new(SpriteId.AntiFairy, 3, 2), new(SpriteId.AntiFairy, 8, 5)] };
        _treasury1 = new("Treasury", CryptPlan.Treasury) { Traps = [new(SpriteId.FireBarClockwise, 3, 8), new(SpriteId.FireBarCounterClockwise, 13, 8), new(SpriteId.AntiFairy, 5, 4), new(SpriteId.AntiFairy, 11, 10), new(SpriteId.Firesnake, 8, 11)] };
        _chambers =
        [
            new("Entrance", CryptPlan.Entrance, new Stand(6, 5)) { IsReplaced = true, EmptyOnce = StairDone },
            new("Hall", CryptPlan.Hall) { Traps = [new(SpriteId.FireBarClockwise, 5, 6.5), new(SpriteId.FireBarCounterClockwise, 14, 6.5)] },
            new("Guardroom", CryptPlan.Guardroom, new(3, 9), new(7, 2, Skeleton.Red), new(10, 9, Skeleton.Red))
                { Opens = collapseGate, Traps = [new(SpriteId.AntiFairy, 5, 6), new(SpriteId.AntiFairy, 13, 7)], Foes = [new(EnemyId.Gibdo, 2, 2), new(EnemyId.Gibdo, 7, 6)], Second = [new(EnemyId.Stalfos, 3, 3), new(EnemyId.Stalfos, 11, 3), new(EnemyId.Gibdo, 7, 9)] },
            new("Collapse", CryptPlan.Collapse) { Traps = [new(SpriteId.Beamos, 8, 11), new(SpriteId.BigSpike, 18, 9)] },
             _vigil, _steps1,

            new("Steps2", CryptPlan.Steps2) { Traps = [new(SpriteId.Beamos, 8, 7)] },
            new("Ward", CryptPlan.Ward, new(3, 8), new(7, 2, Skeleton.Red), new(9, 9), new(12, 3, Skeleton.Red)) { IsReplaced = true, Traps = [new(SpriteId.BigSpike, 1, 2), new(SpriteId.BigSpike, 14, 9)] },
            new("Bridge", CryptPlan.Bridge, new(13, 2), new(14, 10, Skeleton.Red)) { IsReplaced = true, Tracks = [new(1, 2, 1, 9, 1.4)] },
            new("SwordTomb", CryptPlan.SwordTomb), new("SwordCrypt", CryptPlan.SwordCrypt) { Traps = [new(SpriteId.FireBarClockwise, 5.5, 7)] },
            new("Cell", CryptPlan.Cell, new(3, 3), new(10, 7)) { Opens = cellGate, Foes = [new(EnemyId.RedBari, 9, 2), new(EnemyId.RedBari, 3, 8), new(EnemyId.RedBari, 11, 4)], Second = [new(EnemyId.Stalfos, 4, 3), new(EnemyId.Stalfos, 9, 8)] },
            new("FairyRoom", CryptPlan.FairyRoom), new("StepsDown2", CryptPlan.StepsDown2) { Traps = [new(SpriteId.FireBarClockwise, 5, 4)] },

            new("Steps3", CryptPlan.Steps3) { Traps = [new(SpriteId.FireBarCounterClockwise, 7, 4)] }, new("BowCrypt", CryptPlan.BowCrypt) { Traps = [new(SpriteId.Firesnake, 3, 7), new(SpriteId.Firesnake, 9, 4)] },
            new("Mill", CryptPlan.Mill, new(5, 5), new(7, 1), new(17, 7, Skeleton.Red))
                { IsReplaced = true, Tracks = [new(10.5, 11.5, 10.5, 14.5, 1.1), new(1.5, 8.5, 1.5, 14.5, 1.3), new(19.5, 14.5, 19.5, 8.5, 1.3)] },
            new("Gallery", CryptPlan.Gallery,
                new(3, 0.5, Skeleton.Archer, 1), new(8.5, 0.5, Skeleton.Archer, 1), new(14, 0.5, Skeleton.Archer, 1),
                new(3, 12.5, Skeleton.Archer, -1), new(8.5, 12.5, Skeleton.Archer, -1), new(14, 12.5, Skeleton.Archer, -1)) { Tracks = [new(6, 4, 6, 9, 1.6), new(11.5, 9, 11.5, 4, 1.6)] },
            new("BowTomb", CryptPlan.BowTomb),
            new("Barracks", CryptPlan.Barracks, new(4, 7, Skeleton.Red), new(15, 7, Skeleton.Red))
                { Opens = _treasuryGate, Traps = [new(SpriteId.Firesnake, 9, 5), new(SpriteId.Firesnake, 10, 9)], Foes = [new(EnemyId.Stalfos, 6, 3), new(EnemyId.Stalfos, 13, 3), new(EnemyId.Stalfos, 6, 11), new(EnemyId.Stalfos, 13, 11)], Second = [new(EnemyId.Gibdo, 4, 4), new(EnemyId.Gibdo, 15, 4), new(EnemyId.Gibdo, 9, 11)] },
            _treasury1, new("StepsDown3", CryptPlan.StepsDown3) { Traps = [new(SpriteId.BigSpike, 1, 4)] },

            new("Steps4", CryptPlan.Steps4) { Traps = [new(SpriteId.Beamos, 10, 6), new(SpriteId.Firesnake, 15, 4)] }, _maze, _catacomb, new("HammerCrypt", CryptPlan.HammerCrypt) { Traps = [new(SpriteId.AntiFairy, 3, 6), new(SpriteId.AntiFairy, 10, 4), new(SpriteId.AntiFairy, 7, 8)] },
            new("Slabs", CryptPlan.Slabs, new(19, 2), new(19, 11)) { IsReplaced = true, Traps = [new(SpriteId.AntiFairy, 8, 3), new(SpriteId.AntiFairy, 13, 10), new(SpriteId.AntiFairy, 2, 6)] },
            new("HammerTomb", CryptPlan.HammerTomb), new("StepsDown4", CryptPlan.StepsDown4) { Traps = [new(SpriteId.BigSpike, 1, 4)] },

            new("Steps5", CryptPlan.Steps5) { Traps = [new(SpriteId.FireBarClockwise, 7, 5), new(SpriteId.AntiFairy, 3, 3), new(SpriteId.AntiFairy, 10, 6)] },
            new("BonePit", CryptPlan.BonePit, new(5, 3), new(12, 3, Skeleton.Red), new(5, 12, Skeleton.Red), new(12, 12)) { Opens = pitGate, Traps = [new(SpriteId.FireBarCounterClockwise, 9, 8), new(SpriteId.BigSpike, 1, 7)], Second = [new(EnemyId.Gibdo, 4, 8), new(EnemyId.Gibdo, 13, 8)] },
            new("Ossuary", CryptPlan.Ossuary,
                new(2, 2), new(8, 2, Skeleton.Red), new(15, 2), new(2, 7, Skeleton.Red), new(15, 7, Skeleton.Red), new(2, 12), new(12, 11), new(16, 12)) { Opens = graveGate, Traps = [new(SpriteId.FireBarClockwise, 9, 7), new(SpriteId.BigSpike, 16, 6)] },
            _grave,
        ];
    }

    public CryptPictures Pictures { get; }
    public CryptShots Shots { get; }
    public Belt Belt { get; }
    public ModDungeon Dungeon => _trial.Dungeon;
    public Trial Trial => _trial;
    /// <summary>The number of the room Link is in.</summary>
    public int Here => Array.IndexOf(_chambers, _here);

    public int Hardness => Math.Max(1, _adventure.Hardness);

    /// <summary>From New Game +2 on, when Link has his upgrades, the dead fight harder: more at once, and with more blows in a row.</summary>
    public bool IsGrim => Hardness >= 2;

    // What the dead do to Link, in eighths of a heart, in New Game +2 and before the levels of his mail. His mail itself does not count:
    // the crypt is for one who has the Red Mail.
    private const int Touch = 20, Spiked = 30, Captains = 40, Kings = 50, Others = 24;

    private int Blow(int eighths) => eighths * (3 + Hardness) / 5;

    /// <summary>Something in the crypt strikes Link.</summary>
    public void Strikes(DamageArgs hit)
    {
        if (!_isIn || hit.Attacker is not { } by) return;
        hit.Amount = by.ModType switch
        {
            KingsHand or KingsSkull => Blow(Kings),
            Captain => Blow(Captains),
            Spikes => Blow(Spiked),
            Skeleton or CryptShots => Blow(Touch),
            _ => Math.Max(hit.Amount, Blow(Others)),
        };
    }

    /// <summary>Hurts Link without a touch; the levels of his mail help here too.</summary>
    public void Hurt(int eighths) => Game.Link.Damage(Math.Max(1, (int)Math.Round(Blow(eighths) * (1 - 0.1 * _treasury[Treasure.Mail]))));

    /// <summary>Frames a skeleton lies, and a captain. Twice as long in a room to clear, where all have to lie at the same time.</summary>
    public int HeapTime => Math.Max(ShortestHeap, LongestHeap - (Hardness - 1) * Second / 2) * (_here?.Opens != null ? 2 : 1);
    public int CaptainsHeapTime => Math.Max(ShortestCaptains, LongestCaptains - (Hardness - 1) * Second);

    /// <summary>The shield is strong enough to send a shot back.</summary>
    public bool SendsBack => _treasury[Treasure.Shield] > 0;

    public bool Has(string deed) => _trial.HasDone(deed);
    public void Keep(string deed) => _trial.Do(deed);

    /// <summary>Link has been in this room; or at an end of this way.</summary>
    public bool HasSeen(Area area)
    {
        if (_chambers.FirstOrDefault(one => one.Area.X == area.X && one.Area.Y == area.Y) is { } chamber) return Has(Seen + chamber.Name);
        return _chambers.Any(one => Has(Seen + one.Name) && one.Area.X <= area.Right && one.Area.Right >= area.X && one.Area.Y <= area.Bottom && one.Area.Bottom >= area.Y);
    }

    // those of the floor Link is on
    private IEnumerable<Fixture> Standing => _fixtures.Where(one => one.Level == _level);

    private T Add<T>(T fixture) where T : Fixture
    {
        _fixtures.Add(fixture);
        if (fixture is Gate gate) _gates.Add(gate);
        if (fixture is Coffin coffin) _coffins.Add(coffin);
        return fixture;
    }

    // ---- where things can be

    private static double PlanX(double x) => (x - CryptPlan.Left) / Tile;
    private static double PlanY(double y) => (y - CryptPlan.Top) / Tile;
    private static int WorldX(double x) => CryptPlan.Left + (int)(x * Tile);
    private static int WorldY(double y) => CryptPlan.Top + (int)(y * Tile);

    /// <summary>A wall, a gate or something else that stands in the way, at a world pixel. The low hole of the mill is none for bones.</summary>
    private bool IsWallAt(double x, double y)
    {
        (double px, double py) = (PlanX(x), PlanY(y));
        if (CryptPlan.BeltHole.Contains(px, py)) return false;
        return !CryptPlan.IsFloor((int)Math.Floor(px * 2), (int)Math.Floor(py * 2)) || CryptRooms.IsTaken(px, py) ||
            Standing.Any(one => one.IsSolid && one.Area.Contains(px, py));
    }

    private bool IsHoleAt(double x, double y)
    {
        (double px, double py) = (PlanX(x), PlanY(y));
        return CryptPlan.IsPit((int)Math.Floor(px * 2), (int)Math.Floor(py * 2)) && !_spans.Any(span => span.IsWhole && span.Area.Contains(px, py));
    }

    private static readonly (int X, int Y)[] s_feet = [(3, 5), (12, 5), (3, 14), (12, 14)];

    /// <summary>A body of 16 by 16 with its top left there would be in a wall.</summary>
    public bool IsBlocked(int x, int y) => s_feet.Any(foot => IsWallAt(x + foot.X, y + foot.Y));

    public bool CanWalk(int x, int y) => s_feet.All(foot => !IsWallAt(x + foot.X, y + foot.Y) && !IsHoleAt(x + foot.X, y + foot.Y));

    public bool StopsShot(int x, int y) => IsWallAt(x, y);

    /// <summary>A bomb goes off beside it.</summary>
    public bool IsBlasted(Sprite s, int reach) => Game.Actors.OfType<Ancilla>().Any(one =>
        Game.Effects.IsExploding(one) && Math.Abs(one.X - s.X - 8) < reach && Math.Abs(one.Y - s.Y - 8) < reach);

    // ---- what becomes of bones

    /// <summary>They fly into something that takes them.</summary>
    public bool Meets(Sprite s, BonesState st)
    {
        if (_coffins.FirstOrDefault(one => one.Takes(s) && one.IsReached(s)) is { } coffin)
        {
            s.Remove();
            coffin.Shut();
            return true;
        }
        if (s.ModType is Skeleton && _king.IsHit(s))
        {
            s.PlaySound(SoundEffect.Shatter);
            s.Remove();
            return true;
        }
        if (Math.Abs(s.VelocityX) + Math.Abs(s.VelocityY) < 16) return false;
        // coming down over a switch or the belt, they stay there
        if (s.VelocityZ < 0 && Standing.Any(one => one is Power.Belt or Plate { IsDown: false } && one.IsUnder(s)))
        {
            s.Stop();
            return false;
        }
        // they bowl over the skeletons they meet, and fly on
        foreach (var other in Bones.All.Where(one => one != s && one.ModType is Skeleton && Bones.Fights(one) && one.HitBox.Overlaps(s.HitBox)).ToList())
        {
            ((Bones)other.ModType).Collapse(other, Bones.Of(other));
            s.PlaySound(SoundEffect.EnemyHit);
        }
        return false;
    }

    /// <summary>They lie there now: on the floor, or over a hole.</summary>
    public void Landed(Sprite s, BonesState st)
    {
        if (!IsHoleAt(s.X + 8, s.Y + 10)) return;
        s.PlaySound(SoundEffect.Fall);
        if (s.ModType is KingsSkull) _king.Buried(s);
        else if (s.ModType is KingsHand) Bones.ToFloor(s);
        else Gone(s, st);
    }

    public void Destroyed(Sprite s, BonesState st)
    {
        if (s.ModType is KingsHand or KingsSkull) return;
        s.PlaySound(SoundEffect.Shatter);
        Gone(s, st);
    }

    // A captain is in his tomb again, with all his strength, when Link next comes there; a skeleton that is needed gets up at its place.
    private void Gone(Sprite s, BonesState st)
    {
        Bones.LetGo(s);
        s.Remove();
        if (s.ModType is not Skeleton || st.Chamber < 0 || !_chambers[st.Chamber].IsReplaced || st.IsGuest) return;
        int index = Array.FindIndex(_chambers[st.Chamber].Skeletons, one => _chambers[st.Chamber].WorldX(one.X) == st.HomeX && _chambers[st.Chamber].WorldY(one.Y) == st.HomeY);
        if (index >= 0) _comingBack.Add((st.Chamber, index, ComesBack));
    }

    /// <summary>A coffin's lid has shut.</summary>
    public void Laid(Coffin coffin)
    {
        if (coffin is HandCoffin) return;
        if (coffin.Owner == null)
        {
            _stairGate.OpenForGood();
            Game.Sound.PlayEffect(SoundEffect.Secret);
            return;
        }
        Game.Sound.PlayEffect(SoundEffect.Secret);
        if (coffin.Owner == Rank.Hammer) _shortGate.OpenForGood();
        if (_coffins.Count(one => one.Owner != null && one.IsShut) == _captains.Length) Keep(KeyIsBig + coffin.Owner);
        DropKey(coffin);
    }

    // For a captain laid to rest a key falls beside his coffin, and stays there until Link takes it: the big one for the last of them.
    private void DropKey(Coffin coffin)
    {
        if (!coffin.IsShut || Has(KeyTaken + coffin.Owner)) return;
        _keyDrop.Fall(coffin.Left + Tile / 2, coffin.Top + 3 * Tile + 8, coffin.Owner.ToString(), Has(KeyIsBig + coffin.Owner));
    }

    /// <summary>Link has taken a captain's key.</summary>
    public void TakeKey(string captain, bool isBig)
    {
        if (Has(KeyTaken + captain)) return;
        Keep(KeyTaken + captain);
        if (isBig) Dungeon.HasBigKey = true;
        else Dungeon.Keys++;
    }

    // An adventure begun with an earlier version, whose keys were in another order: all at rest, but no big key from any of them.
    private void Repair()
    {
        if (Dungeon.HasBigKey || Has(BigKey) || _coffins.Any(one => one.Owner != null && (!one.IsShut || Has(KeyIsBig + one.Owner)))) return;
        Keep(KeyIsBig + Rank.Hammer);
        if (Has(KeyTaken + Rank.Hammer)) Dungeon.HasBigKey = true;
    }

    /// <summary>The big chest holds the King's Grip; the game knows it as the mitts.</summary>
    public void Giving(ItemGivingArgs e)
    {
        if (e.Source is { Kind: ItemSourceKind.Chest, Room: { } room } && CryptPlan.IsPart(room.Id) && e.Item == ReceiptId.TitansMitt)
            _treasury.GivingOwn(e, Treasure.KingsGrip, ReceiptId.TitansMitt);
    }

    public void Struck(DamageArgs hit)
    {
        if (hit.Sprite?.ModType is Bones bones) bones.Struck(hit.Sprite, hit);
    }

    /// <summary>The Hammerer's blow: slabs near it come loose.</summary>
    public void Shake(Sprite by)
    {
        foreach (var span in _spans)
            if (Math.Abs(span.Left - by.X) < 7 * Tile && Math.Abs(span.Top - by.Y) < 7 * Tile) span.Break();
    }

    // ---- each frame

    /// <summary>A saved state was loaded: what stands in the crypt is as it was then.</summary>
    public void GoOn()
    {
        _isIn = false;
        Leave();
        _comingBack.Clear();
        _tomb.Forget();
    }

    public void Update()
    {
        _tomb.Update();
        bool isIn = _adventure.IsPlus && Game.World.Module is GameModule.Dungeon or GameModule.Interface && CryptPlan.IsPart(Game.World.LoadedRoom) && Game.World.BigRoom != null;
        if (!isIn)
        {
            if (Game.World.Module is GameModule.Dungeon or GameModule.Interface && Game.World.IsIndoors)
            {
                if (_isIn && Game.World.Module == GameModule.Dungeon && CryptPlan.IsPart(Game.World.LoadedRoom)) DrawOnTheWay();
                return;
            }
            if (Game.World.Module == GameModule.GameOver) return;    // a fairy may yet help him: the fight goes on
            if (_here != null) Leave();
            _isIn = false;
            return;
        }
        _passing = null;
        var level = CryptPlan.LevelOf(Game.World.LoadedRoom);
        if (!_isIn || level != _level)
        {
            if (!_isIn)
            {
                _hasFairies = true;
                Repair();
            }
            (_isIn, _level) = (true, level);
            ComeToFloor();
        }
        if (Game.World.IsPlaying) Play();
        KeepViewForFall();
        foreach (var fixture in Standing) fixture.Draw();
        _king.Draw();
        _dark.Draw(Darkness);
    }

    // The game works out where Link lands from the room that the top of the picture is in as he falls. Over the seam of two
    // rooms that is the wrong one: the picture glides into his own room while he falls, as it does before the stairs.
    private void KeepViewForFall()
    {
        var memory = Game.Memory;
        if (memory.player_near_pit_state != Falls || memory.submodule_index != 0) return;
        int top = CryptPlan.Top + (int)Math.Floor(PlanY(Game.Link.Y + 8) / CryptPlan.PartSize) * CryptPlan.PartSize * Tile + 2 * Tile;
        int by = Math.Min(top - memory.BG2VOFS_copy2, GlideSpeed);
        if (by <= 0) return;
        memory.BG2VOFS_copy2 += (ushort)by;
        memory.BG1VOFS_copy2 += (ushort)by;
        memory.camera_y_coord_scroll_low += (ushort)by;
        memory.camera_y_coord_scroll_hi += (ushort)by;
    }

    // Between two floors, by the stairs or through a hole, the game has one room only: the floor in the picture is drawn, no more.
    private void DrawOnTheWay()
    {
        var level = CryptPlan.LevelAt(PlanX(Game.Memory.BG2HOFS_copy2 + PictureWidth / 2), PlanY(Game.Memory.BG2VOFS_copy2 + PictureHeight / 2));
        if (level == null) return;
        if (level != (_passing ?? _level))
        {
            if (_here != null) Leave();
            foreach (var brazier in _braziers) brazier.Forget();
            foreach (var fixture in _fixtures.Where(one => one.Level == level)) fixture.Begin();
            _dark.Begin(Darkness);
        }
        _passing = level;
        foreach (var fixture in _fixtures.Where(one => one.Level == level)) fixture.Draw();
        _dark.Draw(Darkness);
    }

    // By the stairs or through a hole: nobody comes along from the floor he was on.
    private void ComeToFloor()
    {
        if (_here != null) Leave();
        _comingBack.Clear();
        _foes.Clear();
        _traps.Clear();
        foreach (var s in Bones.All.Where(s => CryptPlan.LevelAt(PlanX(s.X + 8), PlanY(s.Y + 8)) != _level).ToList()) s.Remove();
        foreach (var brazier in _braziers) brazier.Forget();
        foreach (var fixture in Standing) fixture.Begin();
        if (_level != null) Game.Memory.dung_cur_floor = (byte)-_level.Number;    // (the game counts on from here for its sign)
        _dark.Begin(Darkness);
    }

    private void Leave()
    {
        _king.Rest();
        _here = null;
    }

    private void Play()
    {
        _clock++;
        foreach (var s in Bones.All.ToList()) ((Bones)s.ModType).Tick(s);
        var chamber = _chambers.FirstOrDefault(one => one.Area.Contains(PlanX(Game.Link.X + 8), PlanY(Game.Link.Y + 16)));
        if (chamber != null && chamber != _here) Come(chamber);
        foreach (var brazier in _braziers) brazier.Update();
        foreach (var fixture in Standing) fixture.Update();
        Puzzles();
        _king.Update();
        CaptainsLeftBehind();
        ComeBack();
        if (_here == _catacomb && _clock % WallmasterEvery == 0) SendWallmaster();
    }

    private void Puzzles()
    {
        if (_wardLeft.IsDown && _wardRight.IsDown && !Has(WardDone)) Solve(_wardGate);
        if (_slabsPlate.IsDown && !Has(SlabsDone)) Solve(_slabsGate);
        if (_millPlate.IsDown && !Has(MillDone)) Solve(_millGate);
        _throneGate.Set(!_king.IsFighting);
        if (_here == null) return;
        if (_here == _vigil && !Has(VigilDone) && In(_vigil).All(one => one.Burns)) Solve(_vigilGate);
        if (_here.Opens is { } gate && !gate.IsOpen && IsCleared)
        {
            if (IsGrim && !_isSecond && _here.Second.Length > 0)
            {
                _isSecond = true;
                Send(_here.Second);
                Game.Sound.PlayEffect(SoundEffect.Rattle);
            }
            else Solve(gate);
        }
        // who comes from behind, by the stairs or through the hole, is not shut in
        if (_here == _steps1) _vigilGate.OpenForGood();
        if (_here == _treasury1) _treasuryGate.OpenForGood();
    }

    // Nobody of the room Link is in stands any more: its enemies are dead, its skeletons are heaps, or gone.
    private bool IsCleared => !_foes.Any(one => one.Exists) && !Bones.All.Any(s => s.ModType is Skeleton && Bones.Of(s).Chamber == Here && Bones.Fights(s));

    private IEnumerable<Brazier> In(Chamber chamber) => _braziers.Where(one => chamber.Area.Contains(one.Area.X, one.Area.Y));

    private double Darkness
    {
        get
        {
            if ((_here ?? Below) is not { IsDark: true } room || room.EmptyOnce != null && Has(room.EmptyOnce)) return 0;
            return 1 - In(room).Count(one => one.Burns) / (In(room).Count() + 1.0);
        }
    }

    // While Link is still falling: the dark room he falls into. (He comes down from above the picture.)
    private Chamber Below => _chambers.FirstOrDefault(one => one.IsDark && PlanX(Game.Link.X + 8) is var x && PlanY(Game.Link.Y + 16) is var y &&
        x >= one.Area.X && x < one.Area.X + one.Area.Width && y >= one.Area.Y - CryptPlan.PartSize / 2 && y < one.Area.Y + one.Area.Height);

    private static void Solve(Gate gate)
    {
        gate.OpenForGood();
        Game.Sound.PlayEffect(SoundEffect.Secret);
    }

    // Link comes into a room: who waits there stands up, and those of the room he left go, but for what he carries.
    private void Come(Chamber chamber)
    {
        foreach (var s in Bones.All.ToList())
            if (s.ModType is Skeleton && Bones.Of(s).Mode != BonesMode.Carried && Bones.Of(s).Chamber != Array.IndexOf(_chambers, chamber)) s.Remove();
        foreach (var s in Game.Actors.ModSprites.Where(s => s.ModType is Spikes).ToList()) s.Remove();
        _comingBack.Clear();
        if (_here == _grave) _king.Rest();
        _here = chamber;
        Keep(Seen + chamber.Name);
        int number = Array.IndexOf(_chambers, chamber);
        foreach (var one in _foes.Concat(_traps).Where(one => one.Exists)) one.Remove();
        _foes.Clear();
        _traps.Clear();
        bool isEmpty = chamber.EmptyOnce != null && Has(chamber.EmptyOnce) || chamber.Opens is { } opens && Has(opens.Id);
        _isSecond = false;
        if (!isEmpty) Send(chamber.Foes);
        Set(chamber.Traps);
        foreach (var (x1, y1, x2, y2, speed) in chamber.Tracks) _spikes.Slide(chamber.WorldX(x1), chamber.WorldY(y1), chamber.WorldX(x2), chamber.WorldY(y2), speed);
        if (!isEmpty && !Bones.All.Any(s => s.ModType is Skeleton && Bones.Of(s).Chamber == number && Bones.Of(s).Mode != BonesMode.Carried))
            for (int i = 0; i < chamber.Skeletons.Length; i++) Stand(number, i);
        switch (chamber.Name)
        {
            case "SwordTomb": WakeCaptain(Rank.Sword, 8, 4); break;
            case "BowTomb": WakeCaptain(Rank.Bow, 8, 4); break;
            case "HammerTomb": WakeCaptain(Rank.Hammer, 4, 6); break;
            case "SwordCrypt" or "BowCrypt" or "HammerCrypt": DropKey(_coffins.First(one => one.Owner != null && chamber.Area.Contains(one.Area.X, one.Area.Y))); break;
            case "Grave": _king.Come(); break;
            case "Hall": SendPoes(); break;
            case "FairyRoom": SendFairies(); break;
        }
    }

    private void Stand(int chamber, int index)
    {
        var place = _chambers[chamber].Skeletons[index];
        var s = _skeleton.Raise(_chambers[chamber].WorldX(place.X), _chambers[chamber].WorldY(place.Y), chamber, place.Color);
        if (s != null) Bones.Of(s).Turn = place.Turn;
    }

    /// <summary>The king calls one of his dead.</summary>
    public void Call(int x, int y)
    {
        if (_skeleton.Raise(x, y, Here, Random.Shared.Next(2) == 0 ? Skeleton.Red : Skeleton.Pale) is not { } s) return;
        Bones.Of(s).IsGuest = true;
        s.PlaySound(SoundEffect.Rattle);
    }

    public void DrawBar(Triforge.Presentation.Ui.UiPainter p)
    {
        if (_isIn) _king.DrawBar(p);
    }

    private void ComeBack()
    {
        for (int i = _comingBack.Count - 1; i >= 0; i--)
        {
            var (chamber, index, frames) = _comingBack[i];
            if (--frames > 0) { _comingBack[i] = (chamber, index, frames); continue; }
            _comingBack.RemoveAt(i);
            Stand(chamber, index);
        }
        // one that stands where Link can't get at it, across the chasm, gets up at its own place
        foreach (var s in Bones.All.ToList())
        {
            var st = Bones.Of(s);
            if (s.ModType is not Skeleton || st.Mode != BonesMode.Fights || st.Chamber < 0 || !_chambers[st.Chamber].IsReplaced || st.IsGuest) continue;
            bool isApart = _chambers[st.Chamber].Name is "Bridge" or "Slabs" or "Mill" && Math.Abs(s.X - st.HomeX) > 6 * Tile && Math.Abs(Game.Link.X - s.X) > 4 * Tile;
            st.Alone = isApart ? st.Alone + 1 : 0;
            if (st.Alone > LeftBehind) Gone(s, st);
        }
    }

    private void WakeCaptain(Rank rank, double x, double y)
    {
        if (_coffins.Any(one => one.Owner == rank && one.IsShut) || Bones.All.Any(s => s.ModType == _captains[(int)rank])) return;
        _captains[(int)rank].Raise(_here.WorldX(x), _here.WorldY(y), Here);
    }

    private void CaptainsLeftBehind()
    {
        foreach (var s in Bones.All.Where(s => s.ModType is Captain).ToList())
        {
            var st = Bones.Of(s);
            bool isFar = st.Mode == BonesMode.Fights && Math.Abs(s.X - Game.Link.X) + Math.Abs(s.Y - Game.Link.Y) > Far;
            st.Alone = isFar ? st.Alone + 1 : 0;
            if (st.Alone > LeftBehind) s.Remove();
        }
    }

    private void Send(Foe[] foes)
    {
        foreach (var foe in foes)
        {
            if (Game.Enemies[foe.Kind].SpawnAnyway(_here.WorldX(foe.X), _here.WorldY(foe.Y)) is not { } s) continue;
            s.PicturesFrom = HomeOf((SpriteId)foe.Kind);
            _foes.Add(s);
        }
    }

    private void Set(Trap[] traps)
    {
        foreach (var trap in traps)
        {
            if (Game.Sprites[trap.Kind].SpawnAnyway(_here.WorldX(trap.X), _here.WorldY(trap.Y)) is not { } s) continue;
            s.PicturesFrom = HomeOf(trap.Kind);
            _traps.Add(s);
        }
    }

    // One of the original game's rooms that has this sprite: its pictures are loaded there.
    private static readonly Dictionary<SpriteId, Room> s_homes = [];

    private static Room HomeOf(SpriteId kind)
    {
        if (s_homes.TryGetValue(kind, out var home)) return home;
        return s_homes[kind] = Enumerable.Range(0, 0x128).Select(id => Game.World.Rooms[(RoomId)id]).FirstOrDefault(room => room.Definition.Sprites.Any(one => one.Type == (byte)kind));
    }

    // One for each captain at rest: what was in him is not.
    private void SendPoes()
    {
        int laid = _coffins.Count(one => one.Owner != null && one.IsShut);
        for (int i = 0; i < laid; i++)
            if (Game.Enemies[EnemyId.Poe].SpawnAnyway(_here.WorldX(3 + 6 * i), _here.WorldY(7)) is { } poe) _foes.Add(poe);
    }

    // They are there once each time Link comes into the crypt.
    private void SendFairies()
    {
        if (!_hasFairies) return;
        _hasFairies = false;
        foreach (var (x, y) in s_fairies) Game.Sprites[SpriteId.Fairy].SpawnAnyway(_here.WorldX(x), _here.WorldY(y));
    }

    private static readonly (double X, double Y)[] s_fairies = [(3, 2.5), (5, 2.5), (2.5, 4.5), (5.5, 4.5)];

    private static void SendWallmaster() => Game.Enemies[EnemyId.Wallmaster].SpawnAnyway(Game.Link.X, Game.Link.Y);
}
