using Triforge.Api;

namespace NewGamePlus.Power;

/// <summary>
/// Bones that break out of the floor where Link stands, one after another, while the king's hands keep still. The floor
/// cracks first: whoever walks on is not hit. Every third comes up where Link is about to be.
/// </summary>
internal sealed class Eruption(King king, Crypt crypt)
{
    private const int WarningAtFirst = 42, WarningInRage = 32, EveryAtFirst = 26, EveryInRage = 16;
    private const int Rises = 4, Stands = 26, Sinks = 34;    // (frames after the warning)
    private const int Spared = 60;    // (frames until he can be hit again)
    private const int Ground = 41;    // (of the picture: where the floor is)
    private const int Left = 69, Right = 91, Top = 13, Bottom = 25;    // (the king's room, in tiles of the plan)

    private sealed class Burst { public int X, Y, Age, Warning; }

    private readonly List<Burst> _all = [];
    private int _left, _clock, _count, _lastX, _lastY, _spared;
    private double _goesX, _goesY;

    /// <summary>More are to come, or some are not over yet.</summary>
    public bool IsCalled => _left > 0 || _all.Count > 0;

    public void Call(int count) => (_left, _clock, _count) = (count, 20, 0);

    public void Clear()
    {
        _left = 0;
        _all.Clear();
    }

    public void Update()
    {
        if (!Game.World.IsPlaying) return;
        int x = Game.Link.X + 8, y = Game.Link.Y + 16;
        // his way of the last frames, for the one that is ahead of him
        (_goesX, _goesY) = (_goesX * 0.8 + Math.Clamp(x - _lastX, -3, 3) * 0.2, _goesY * 0.8 + Math.Clamp(y - _lastY, -3, 3) * 0.2);
        (_lastX, _lastY) = (x, y);
        if (_left > 0 && --_clock <= 0)
        {
            int warning = king.IsAngry ? WarningInRage : WarningAtFirst - (crypt.IsGrim ? 6 : 0);
            (_left, _clock) = (_left - 1, king.IsAngry ? EveryInRage : EveryAtFirst - (crypt.IsGrim ? 6 : 0));
            bool isAhead = ++_count % (crypt.IsGrim ? 2 : 3) == 0;
            Break(x + (isAhead ? (int)(_goesX * warning) : 0), y + (isAhead ? (int)(_goesY * warning) : 0), warning);
        }
        if (_spared > 0) _spared--;
        foreach (var one in _all)
        {
            int at = ++one.Age - one.Warning;
            if (at == 0) Game.Sound.PlayEffect(SoundEffect.Shatter);
            if (at is < 0 or >= Stands || _spared > 0 || Game.Link.Z > 2 || Math.Abs(x - one.X) >= 15 || Math.Abs(y - one.Y) >= 11) continue;
            _spared = Spared;
            crypt.Hurt(30);
        }
        _all.RemoveAll(one => one.Age >= one.Warning + Sinks);
    }

    private void Break(int x, int y, int warning)
    {
        x = Math.Clamp(x, CryptPlan.Left + Left * CryptPlan.Tile + 12, CryptPlan.Left + Right * CryptPlan.Tile - 12);
        y = Math.Clamp(y, CryptPlan.Top + Top * CryptPlan.Tile + 8, CryptPlan.Top + Bottom * CryptPlan.Tile);
        if (crypt.IsBlocked(x - 8, y - 8)) return;
        _all.Add(new Burst { X = x, Y = y, Warning = warning });
        Game.Sound.PlayEffect(SoundEffect.Rattle);
    }

    public void Draw()
    {
        foreach (var one in _all)
        {
            int at = one.Age - one.Warning;
            int frame = at < 0 ? (one.Age < one.Warning / 2 ? 0 : 1) : at < Rises ? 2 : at < Stands ? (at / 5 % 2 == 0 ? 3 : 4) : 5;
            int shake = at is < 0 and > -12 ? one.Age / 2 % 2 : 0;
            Game.Graphics.DrawWorld(crypt.Pictures.BoneBurst, frame, one.X - 16 + shake, one.Y - Ground, at < 0
                ? new PictureStyle { FootY = -2000 }
                : new PictureStyle { Stands = true, FootY = Ground });
        }
    }
}
