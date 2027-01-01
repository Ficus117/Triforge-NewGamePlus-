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

    private const string WardDone = "Ward", MillDone = "Mill", StairDone = "Stair", SlabsDone = "Slabs", OssuaryDone = "Ossuary";
    private const string FirstKey = "Key1", SecondKey = "Key2", BigKey = "BigKey";

    public static Crypt Now { get; private set; }

    private readonly Adventure _adventure;
    private readonly Treasury _treasury;
    private readonly Trial _trial;
    private readonly Skeleton _skeleton;
    private readonly Captain[] _captains;
    private readonly Wheel _wheel;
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
    private readonly Gate _stairGate, _wardGate, _millGate, _slabsGate, _graveGate;
    private readonly Plate _wardLeft, _wardRight, _bridgeWest, _bridgeEast, _millPlate, _slabsPlate;
    private readonly Chamber _stair, _ward, _ossuary, _catacomb, _grave;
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
        _wheel = context.RegisterSprite(new Wheel(Pictures.Wheel));
        _keyDrop = context.RegisterSprite(new KeyDrop(this, Pictures.Keys));
        _dark = new CryptDark(treasury, context.LoadImage("Content/light.png"), context.LoadImage("Content/dark.png"));
        _tomb = new Tomb(_trial, adventure, Pictures.Grave);
        CryptRooms.Make(_trial, context);

        _stairGate = Add(new Gate(this, StairDone, CryptPlan.StairWay with { Y = 79, Height = 1 }, Pictures.Gate));
        _wardGate = Add(new Gate(this, WardDone, CryptPlan.BridgeWay with { X = 42, Width = 1 }, Pictures.Gate));
        _millGate = Add(new Gate(this, MillDone, new Area(108, 66, 2, 2), Pictures.Gate));
        _slabsGate = Add(new Gate(this, SlabsDone, CryptPlan.HammerWay with { X = 18, Width = 1 }, Pictures.Gate));
        _graveGate = Add(new Gate(this, OssuaryDone, CryptPlan.GraveWay with { Y = 31, Height = 1 }, Pictures.Gate));
        Add(new Gate(this, "EastLock", CryptPlan.EastWay with { X = 92, Width = 1 }, Pictures.Gate, GateLock.Small));
        Add(new Gate(this, "DownLock", CryptPlan.DownWay with { Y = 76, Height = 1 }, Pictures.Gate, GateLock.Small));
        Add(new Gate(this, "KingsLock", CryptPlan.KingsWay with { Y = 57, Height = 1 }, Pictures.Gate, GateLock.Big));

        _throneGate = Add(new Gate(this, "Throne", CryptPlan.GraveWay with { Y = 28, Height = 1 }, Pictures.Gate));
        _king = new King(context, this);
        foreach (var fixture in _king.Fixtures) Add(fixture);

        Add(new Coffin(this, "StairCoffin", 77, 85, null));
        Add(new Coffin(this, "SwordCoffin", 72, 61, Rank.Sword));
        Add(new Coffin(this, "BowCoffin", 76, 61, Rank.Bow));
        Add(new Coffin(this, "HammerCoffin", 82, 61, Rank.Hammer));

        _wardLeft = Add(new Plate(this, new Area(48, 64, 1, 1)));
        _wardRight = Add(new Plate(this, new Area(57, 69, 1, 1)));
        _bridgeWest = Add(new Plate(this, new Area(27, 70, 2, 2)));
        _bridgeEast = Add(new Plate(this, new Area(32, 70, 2, 2)));
        _millPlate = Add(new Plate(this, new Area(112, 61, 1, 1)));
        _slabsPlate = Add(new Plate(this, new Area(21, 80, 2, 2)));
        Add(new Post(this, 26, 63, () => _bridgeWest.IsDown || Has("SwordCoffin")));
        Add(new Post(this, 34, 68, () => _bridgeEast.IsDown || Has("SwordCoffin")));
        Add(new Post(this, 107, 72, () => true));
        Add(new Post(this, 100, 74, () => true));
        Belt = Add(new Belt(this));
        Add(new Crystal(this, 102, 65));
        Add(new Crystal(this, 116, 63));
        _spans = CryptPlan.Spans.Select(area => Add(new Span(this, area))).ToArray();

        _stair = new("Stair", CryptPlan.Stair, [new(82, 88)], EmptyOnce: StairDone);
        _ward = new("Ward", CryptPlan.Ward, [new(48, 69), new(52, 63, Skeleton.Red), new(54, 70), new(57, 64, Skeleton.Red)]);
        _ossuary = new("Ossuary", CryptPlan.Ossuary,
            [new(73, 38), new(79, 38, Skeleton.Red), new(86, 38), new(73, 43, Skeleton.Red), new(86, 43, Skeleton.Red), new(73, 48), new(83, 47), new(87, 48)],
            EmptyOnce: OssuaryDone);
        _catacomb = new("Catacomb", CryptPlan.Catacomb, []);
        _grave = new("Grave", CryptPlan.KingsGrave with { Height = 18 }, []);
        _chambers =
        [
            _stair, new("Hall", CryptPlan.Hall, []), _ward, new("Bridge", CryptPlan.Bridge, [new(35, 62), new(36, 70, Skeleton.Red)]),
            new("SwordTomb", CryptPlan.SwordTomb, []), new("Mill", CryptPlan.Mill, [new(103, 64), new(105, 60), new(115, 66, Skeleton.Red)]),
            new("Gallery", CryptPlan.Gallery,
            [
                new(127, 60.5, Skeleton.Archer, 1), new(132.5, 60.5, Skeleton.Archer, 1), new(138, 60.5, Skeleton.Archer, 1),
                new(127, 72.5, Skeleton.Archer, -1), new(132.5, 72.5, Skeleton.Archer, -1), new(138, 72.5, Skeleton.Archer, -1),
            ], IsReplaced: false),
            new("BowTomb", CryptPlan.BowTomb, []), _catacomb, new("Slabs", CryptPlan.Slabs, [new(39, 79), new(39, 88)]),
            new("HammerTomb", CryptPlan.HammerTomb, []), _ossuary, _grave,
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

    /// <summary>Frames a skeleton lies, and a captain.</summary>
    public int HeapTime => Math.Max(ShortestHeap, LongestHeap - (Hardness - 1) * Second / 2);
    public int CaptainsHeapTime => Math.Max(ShortestCaptains, LongestCaptains - (Hardness - 1) * Second);

    /// <summary>The shield is strong enough to send a shot back.</summary>
    public bool SendsBack => _treasury[Treasure.Shield] > 0;

    public bool Has(string deed) => _trial.HasDone(deed);
    public void Keep(string deed) => _trial.Do(deed);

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
        return !CryptPlan.IsFloor((int)Math.Floor(px * 2), (int)Math.Floor(py * 2)) || CryptRooms.Chests.Any(chest => chest.Contains(px, py)) ||
            _fixtures.Any(one => one.IsSolid && one.Area.Contains(px, py));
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
        if (s.VelocityZ < 0 && _fixtures.Any(one => one is Power.Belt or Plate { IsDown: false } && one.IsUnder(s)))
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
        int index = Array.FindIndex(_chambers[st.Chamber].Skeletons, one => WorldX(one.X) == st.HomeX && WorldY(one.Y) == st.HomeY);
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
        DropKeys();
    }

    // For each captain laid to rest a key falls into the hall, and stays there until Link takes it.
    private void DropKeys()
    {
        int laid = _coffins.Count(one => one.Owner != null && one.IsShut);
        string[] keys = [FirstKey, SecondKey, BigKey];
        for (int i = 0; i < laid; i++)
            if (!Has(keys[i])) _keyDrop.Fall(WorldX(79.5) + 20 * (i % 2), WorldY(66), keys[i], i == 2);
    }

    /// <summary>Link has taken a key.</summary>
    public void TakeKey(string key, bool isBig)
    {
        if (Has(key)) return;
        Keep(key);
        if (isBig) Dungeon.HasBigKey = true;
        else Dungeon.Keys++;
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
            if (Game.World.Module is GameModule.Dungeon or GameModule.Interface && Game.World.IsIndoors) return;
            if (Game.World.Module == GameModule.GameOver) return;    // a fairy may yet help him: the fight goes on
            if (_here != null) Leave();
            _isIn = false;
            return;
        }
        if (!_isIn)
        {
            _isIn = true;
            _here = null;
            _comingBack.Clear();
            foreach (var fixture in _fixtures) fixture.Begin();
        }
        if (Game.World.IsPlaying) Play();
        foreach (var fixture in _fixtures) fixture.Draw();
        _king.Draw();
        _dark.Draw(_here == _catacomb);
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
        foreach (var fixture in _fixtures) fixture.Update();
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
        if (_here == _ossuary && !Has(OssuaryDone) && Bones.All.Where(s => s.ModType is Skeleton && _chambers[Bones.Of(s).Chamber] == _ossuary).ToList() is { } all &&
            all.Count == _ossuary.Skeletons.Length && all.All(s => !Bones.Fights(s))) Solve(_graveGate);
    }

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
        foreach (var s in Game.Actors.ModSprites.Where(s => s.ModType is Wheel).ToList()) s.Remove();
        _comingBack.Clear();
        if (_here == _grave) _king.Rest();
        _here = chamber;
        int number = Array.IndexOf(_chambers, chamber);
        if ((chamber.EmptyOnce == null || !Has(chamber.EmptyOnce)) && !Bones.All.Any(s => s.ModType is Skeleton && Bones.Of(s).Chamber == number && Bones.Of(s).Mode != BonesMode.Carried))
            for (int i = 0; i < chamber.Skeletons.Length; i++) Stand(number, i);
        switch (chamber.Name)
        {
            case "SwordTomb": WakeCaptain(Rank.Sword, 25, 42); break;
            case "BowTomb": WakeCaptain(Rank.Bow, 132, 42); break;
            case "HammerTomb": WakeCaptain(Rank.Hammer, 6, 82); break;
            case "Grave": _king.Come(); break;
            case "Hall":
                DropKeys();
                SendPoes();
                break;
            case "Mill":
                _wheel.Roll(WorldX(108.5), WorldY(70.5), WorldX(108.5), WorldY(73.5), 1.1);
                _wheel.Roll(WorldX(99.5), WorldY(67.5), WorldX(99.5), WorldY(73.5), 1.3);
                _wheel.Roll(WorldX(117.5), WorldY(73.5), WorldX(117.5), WorldY(67.5), 1.3);
                break;
            case "Catacomb":
                SendGibdos();
                break;
        }
    }

    private void Stand(int chamber, int index)
    {
        var place = _chambers[chamber].Skeletons[index];
        var s = _skeleton.Raise(WorldX(place.X), WorldY(place.Y), chamber, place.Color);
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
        _captains[(int)rank].Raise(WorldX(x), WorldY(y), Array.IndexOf(_chambers, _here));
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

    private static readonly (double X, double Y)[] s_gibdos = [(50, 80), (57, 79), (52, 86), (60, 87), (48, 88)];

    private static void SendGibdos()
    {
        foreach (var gibdo in Game.Actors.OfType<Sprite>().Where(s => s.GameType == SpriteId.Gibdo).ToList()) gibdo.Remove();
        foreach (var (x, y) in s_gibdos) Game.Enemies[EnemyId.Gibdo].SpawnAnyway(WorldX(x), WorldY(y));
    }

    // One for each captain at rest: what was in him is not.
    private void SendPoes()
    {
        foreach (var poe in Game.Actors.OfType<Sprite>().Where(s => s.GameType == SpriteId.Poe).ToList()) poe.Remove();
        int laid = _coffins.Count(one => one.Owner != null && one.IsShut);
        for (int i = 0; i < laid; i++) Game.Enemies[EnemyId.Poe].SpawnAnyway(WorldX(73 + 6 * i), WorldY(70));
    }

    private static void SendWallmaster() => Game.Enemies[EnemyId.Wallmaster].SpawnAnyway(Game.Link.X, Game.Link.Y);
}
