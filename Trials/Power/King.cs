using Triforge.Api;
using Triforge.Presentation.Ui;

namespace NewGamePlus.Power;

/// <summary>
/// Stalgrath, the Buried King. He sits in his grave: first his hands strike, and each is to be laid in a coffin; then he
/// breathes fire and calls his dead, whose bones Link throws at his skull; last the skull alone leaps after Link, until he
/// throws it into the grave. Nothing of him counts damage, only strikes.
/// </summary>
internal sealed class King
{
    private enum Stage { Rests, Rises, Hands, Fire, Skull, Ends, Gone }

    private const string Name = "Stalgrath, the Buried King";
    private const int Second = 60, Tile = CryptPlan.Tile;
    private const int RiseTime = 2 * Second, EndTime = 3 * Second;
    private const int SecondsOfPatience = 180, MorePatience = 60, HandsHeap = 8 * Second, HeapInRage = 6 * Second;
    private const int Slumps = 3, HeapsToSlump = 2, HeapsIfGrim = 3, FireTime = 5 * Second, FireRest = 2 * Second, CallEvery = 3 * Second;
    private const int LooksAt = 256, CameraSpeed = 4;
    private const double Farther = 0.62;
    private const int StrikesToCall = 3, BonesOfHands = 6, BonesOfFire = 3, MoreIfGrim = 3, Joints = 8;
    private const double OfHands = 0.4, OfFire = 0.3;

    // In tiles of the plan: the middle of him, where his hands are at rest, and where his dead come out of the floor.
    private const double Middle = 80, Edge = 12;
    private static readonly (double X, double Y)[] s_graves = [(71, 19), (88, 19), (74, 24), (85, 24)];

    private readonly Crypt _crypt;
    private readonly KingsHand _hand;
    private readonly KingsSkull _skull;
    private readonly HandCoffin[] _coffins;
    private readonly Rib[] _ribs;
    private readonly Eruption _bones;
    private Stage _stage;
    private int _clock, _frames, _slumps, _hits, _flash, _strikes;
    private double _shown;

    public King(ModContext context, Crypt crypt)
    {
        _crypt = crypt;
        _hand = context.RegisterSprite(new KingsHand(this, crypt));
        _skull = context.RegisterSprite(new KingsSkull(this, crypt));
        _coffins = [new HandCoffin(crypt, this, 70, 14), new HandCoffin(crypt, this, 88, 14)];
        _ribs = new[] { (72, 18), (77, 21), (82, 21), (87, 18), (74, 24), (85, 24) }.Select(at => new Rib(crypt, this, at.Item1, at.Item2)).ToArray();
        _bones = new Eruption(this, crypt);
    }

    public IEnumerable<Fixture> Fixtures => [.. _coffins, .. _ribs];
    public bool IsFighting => _stage is Stage.Rises or Stage.Hands or Stage.Fire or Stage.Skull or Stage.Ends;
    public bool IsAngry => _frames >= Patience;
    public bool RibsStand => _stage == Stage.Skull;
    public int HeapTime => IsAngry ? HeapInRage : HandsHeap;
    public int Hardness => _crypt.Hardness;
    public bool IsGrim => _crypt.IsGrim;
    public int Laid => _coffins.Count(one => one.IsShut);

    private int Patience => (SecondsOfPatience + (IsGrim ? MorePatience : 0) - 10 * (Hardness - 1)) * Second;
    private static int X(double x) => CryptPlan.Left + (int)(x * Tile);
    private static int Y(double y) => CryptPlan.Top + (int)(y * Tile);

    private static IEnumerable<Sprite> Of<T>() => Bones.All.Where(s => s.ModType is T);

    /// <summary>Link comes to the grave.</summary>
    public void Come()
    {
        if (_crypt.Trial.IsWon)
        {
            _stage = Stage.Gone;
            if (_crypt.Trial.HasHeartLeft) _crypt.Trial.GiveHeart(X(Middle) - 8, Y(17));
            return;
        }
        Rest();
        (_stage, _clock) = (Stage.Rises, 0);
        Watch(true);
        Game.Sound.PlayEffect(SoundEffect.Quake);
    }

    // The picture stands still and holds all of his room, from his skull to the way in.
    private bool _isWatched;

    private void Watch(bool isOn)
    {
        if (isOn == _isWatched) return;
        _isWatched = isOn;
        if (isOn) Game.Camera.PanTo(X(Middle), CryptPlan.Top + LooksAt, CameraSpeed);
        else Game.Camera.Follow(CameraSpeed);
        Game.Camera.ZoomTo(isOn ? Farther : 1, 60);
    }

    /// <summary>Link has left, or begins anew: nothing of the fight stays.</summary>
    public void Rest()
    {
        Watch(false);
        if (_stage != Stage.Gone) _stage = Stage.Rests;
        (_clock, _frames, _slumps, _hits, _strikes, _shown) = (0, 0, 0, 0, 0, 0);
        _bones.Clear();
        foreach (var s in Bones.All.Where(s => s.ModType is KingsHand or KingsSkull || Bones.Of(s).IsGuest).ToList())
        {
            Bones.LetGo(s);
            s.Remove();
        }
        foreach (var coffin in _coffins) coffin.Open();
        foreach (var rib in _ribs) rib.Begin();
    }

    public void Update()
    {
        if (!IsFighting) return;
        _clock++;
        if (_flash > 0) _flash--;
        if (_stage is Stage.Hands or Stage.Fire or Stage.Skull)
        {
            _frames++;
            if (_frames == Patience) Game.Sound.PlayEffect(SoundEffect.Quake);
        }
        _bones.Update();
        switch (_stage)
        {
            case Stage.Rises:
                _shown = Math.Min(1, _clock / (double)RiseTime);
                if (_clock % 24 == 1) Game.Effects.Tremor();
                if (_clock < RiseTime) return;
                Game.Sound.PlayMusic(MusicTrack.Boss);
                _skull.Raise(X(Middle) - 8, Y(Edge) - 46, _crypt.Here);
                for (int i = 0; i < 2; i++) _hand.Raise(X(Middle) - 8 + (i == 0 ? -104 : 104), Y(Edge) + 24, _crypt.Here, i);
                Next(Stage.Hands);
                return;
            case Stage.Hands:
                if (Laid == 2) Next(Stage.Fire);
                else if (_strikes >= StrikesToCall && AreHandsStill) Call(BonesOfHands);
                return;
            case Stage.Fire:
                Breathe();
                return;
            case Stage.Ends:
                End();
                return;
        }
    }

    private void Next(Stage stage)
    {
        (_stage, _clock, _strikes) = (stage, 0, 0);
        _bones.Clear();
    }

    // ---- the hands

    /// <summary>The other hand does nothing now that Link has to watch.</summary>
    public bool IsFree(Sprite hand) => !IsCalling && _strikes < StrikesToCall && (IsAngry || IsGrim && !IsHolding || !Of<KingsHand>().Any(s => s != hand && ((KingsHand)s.ModType).IsActing(Bones.Of(s))));

    /// <summary>A hand has Link in its grip: the other one spares him.</summary>
    public bool IsHolding => Of<KingsHand>().Any(s => ((KingsHand)s.ModType).Grips(Bones.Of(s)));

    /// <summary>A hand begins an attack.</summary>
    public void Strikes() => _strikes++;

    /// <summary>He calls bones out of the floor, and his hands keep still.</summary>
    public bool IsCalling => _bones.IsCalled;

    private static bool AreHandsStill
    {
        get
        {
            var hands = Of<KingsHand>().Where(s => Bones.Of(s).Mode == BonesMode.Fights).ToList();
            return hands.Count > 0 && hands.All(s => ((KingsHand)s.ModType).IsStill(Bones.Of(s)));
        }
    }

    private void Call(int count)
    {
        _strikes = 0;
        _bones.Call(count + (IsGrim ? MoreIfGrim : 0) + (IsAngry ? 3 : 0));
        Game.Sound.PlayEffect(SoundEffect.Quake);
        Game.Effects.Tremor();
    }

    public int HandsPause => (IsAngry ? 24 : 54) / (Laid + 1) + 12;

    // ---- the fire

    private void Breathe()
    {
        if (Of<KingsSkull>().FirstOrDefault() is not { } skull) return;
        var st = Bones.Of(skull);
        if (_skull.IsDown(st)) return;
        int turn = _clock % (FireTime + FireRest);
        _skull.SetMouth(st, turn < FireTime);
        if (turn == FireTime) Call(BonesOfFire);
        if (turn < FireTime && turn > 30)
        {
            if (turn % 20 == 0) Game.Sound.PlayEffect(SoundEffect.FireRod);
            if (turn % (IsAngry ? 3 : 4) == 0)
            {
                double way = Math.Abs((turn - 30) / (double)(FireTime - 30) * 2 - 1);    // (to one side and back)
                bool isOther = _clock / (FireTime + FireRest) % 2 == 1;
                double angle = Math.PI * (0.1 + 0.8 * (isOther ? 1 - way : way));
                _crypt.Shots.Shoot(Shot.Ember, skull.X, skull.Y + 6, angle, IsAngry ? 48 : 40);
            }
        }
        if (_clock % CallEvery != 30) return;
        var guests = Bones.All.Where(s => Bones.Of(s).IsGuest).ToList();
        if (guests.Count >= s_graves.Length) return;
        var (x, y) = s_graves.MaxBy(at => guests.Count == 0 ? Random.Shared.NextDouble() : guests.Min(s => Math.Abs(s.X - X(at.X)) + Math.Abs(s.Y - Y(at.Y))));
        _crypt.Call(X(x), Y(y));
    }

    /// <summary>Bones that Link throws fly into his skull.</summary>
    public bool IsHit(Sprite bones)
    {
        if (_stage != Stage.Fire || Of<KingsSkull>().FirstOrDefault() is not { } skull || _skull.IsDown(Bones.Of(skull))) return false;
        if (!new Box(skull.X - 24, skull.Y - 34, 64, 86).Overlaps(new Box(bones.X, bones.Y, 16, 16))) return false;
        skull.PlaySound(SoundEffect.BossHit);
        _flash = 20;
        if (++_hits < (IsGrim ? HeapsIfGrim : HeapsToSlump)) return true;
        _hits = 0;
        _bones.Clear();
        _skull.Slump(skull);
        return true;
    }

    /// <summary>He rises from the edge of his grave again.</summary>
    public void Risen(Sprite skull, bool isHurt)
    {
        _clock = FireTime;    // (he takes breath first)
        if (!isHurt || ++_slumps < Slumps) return;
        foreach (var s in Bones.All.Where(s => Bones.Of(s).IsGuest).ToList())
        {
            Bones.LetGo(s);
            s.PlaySound(SoundEffect.Shatter);
            s.Remove();
        }
        Next(Stage.Skull);
        Game.Effects.Tremor();
        Game.Sound.PlayEffect(SoundEffect.Crash);
        foreach (var rib in _ribs) rib.Begin();
        _skull.Leave(skull);
    }

    // ---- the end

    /// <summary>The skull has fallen into the grave.</summary>
    public void Buried(Sprite skull)
    {
        Next(Stage.Ends);
        _skull.Sink(skull, X(Middle) - 8, Y(Edge) - 20);
        foreach (var rib in _ribs) rib.Begin();
        Game.Sound.PlayEffect(SoundEffect.BossDefeated);
    }

    private void End()
    {
        var skull = Of<KingsSkull>().FirstOrDefault();
        _shown = Math.Max(0, 1 - _clock / (double)EndTime);
        if (skull != null && _clock % 10 == 0 && _clock < EndTime - 20) Game.Effects.BossExplosion(skull);
        if (_clock < EndTime) return;
        skull?.Remove();
        _stage = Stage.Gone;
        Watch(false);
        Game.Sound.PlayMusic(MusicTrack.DarkWorldDungeon);
        _crypt.Trial.GiveHeart(X(Middle) - 8, Y(17));
    }

    // ---- what is seen

    private double Left()
    {
        double left = 1;
        if (_stage == Stage.Hands) left -= OfHands / 2 * (2 - Of<KingsHand>().Sum(s => _hand.LeftOf(Bones.Of(s))));
        else if (_stage != Stage.Rises) left -= OfHands;
        var skull = Of<KingsSkull>().FirstOrDefault();
        if (_stage == Stage.Fire) left -= OfFire / Slumps * (_slumps + (skull == null ? 0 : _skull.HurtOf(Bones.Of(skull))));
        if (_stage == Stage.Skull) left = skull == null ? 0 : (1 - OfHands - OfFire) * _skull.LeftOf(Bones.Of(skull));
        return _stage == Stage.Ends ? 0 : Math.Clamp(left, 0, 1);
    }

    public void DrawBar(UiPainter p)
    {
        if (!IsFighting || Game.World.Module == GameModule.GameOver) return;
        BossFights.DrawBar(p, Name, _stage == Stage.Rises ? _shown : Left(), IsAngry ? 1 : 0, Math.Max(0, (Patience - _frames + Second - 1) / Second));
    }

    public void Draw()
    {
        if (!IsFighting || _shown <= 0) return;
        _bones.Draw();
        bool isWhole = _stage is not (Stage.Skull or Stage.Ends);
        if (!isWhole) return;
        var body = _crypt.Pictures.KingsBody;
        int bottom = Y(Edge), sway = (int)Math.Round(Math.Sin(_clock / 40.0) * 2);
        int top = bottom - body.Height + 6 + sway;
        Game.Graphics.DrawWorld(body, 0, X(Middle) - body.Width / 2, top, new PictureStyle { Stands = true, FootY = bottom - top - 8, Opacity = _shown, Flash = _flash % 4 > 1 });
        if (_stage == Stage.Rises)
            Game.Graphics.DrawWorld(_crypt.Pictures.KingsSkull, 0, X(Middle) - _crypt.Pictures.KingsSkull.FrameWidth / 2, bottom - 112, new PictureStyle { Stands = true, FootY = 110, Opacity = _shown });
        // the arms: from the shoulders to where the hands are
        foreach (var s in Of<KingsHand>())
        {
            var st = Bones.Of(s);
            if (st.Mode != BonesMode.Fights) continue;
            int fromX = X(Middle) + (st.Color == 0 ? -68 : 68), fromY = top + 64, toX = s.X + 8, toY = s.Y - 38 - s.Z, out_ = st.Color == 0 ? -1 : 1;
            for (int i = 0; i <= Joints; i++)
            {
                double at = i / (double)Joints, bend = Math.Sin(at * Math.PI), sag = bend * -10;
                int x = (int)(fromX + (toX - fromX) * at + bend * 14 * out_), y = (int)(fromY + (toY - fromY) * at + sag);
                Game.Graphics.DrawWorldStanding(_crypt.Pictures.KingsArm, i == Joints / 2 ? 1 : 0, x - 12, y - 12, Math.Max(bottom - 4, s.Y));
            }
        }
    }

    public double Shown => _shown;
    public bool IsFlashing => _flash % 4 > 1;
}

/// <summary>An open coffin beside the king's grave, for one of his hands. Only as long as the fight.</summary>
internal sealed class HandCoffin(Crypt crypt, King king, int x, int y) : Coffin(crypt, null, new Area(x, y, 2, 2), null)
{
    private bool _isShut;

    public override bool IsShut => _isShut;
    public override bool Takes(Sprite s) => !_isShut && s.ModType is KingsHand && king.IsFighting;

    public void Open()
    {
        _isShut = false;
        Begin();
    }

    public override void Shut()
    {
        _isShut = true;
        Game.Sound.PlayEffect(SoundEffect.HeavyPush);
    }
}

/// <summary>One of the king's ribs, in the floor once he has fallen apart: it stops Link and the skull.</summary>
internal sealed class Rib(Crypt crypt, King king, int x, int y) : Fixture(new Area(x, y, 1, 1))
{
    public override bool IsSolid => king.RibsStand;

    protected override void Settle() => Behave(Area, IsSolid ? TileBehavior.Solid : TileBehavior.Floor);

    public override void Draw()
    {
        if (IsSolid && IsOnScreen) Game.Graphics.DrawWorldStanding(crypt.Pictures.KingsRib, 0, Left - 4, Top - 24, Top + 14);
    }
}
