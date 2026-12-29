using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// Bombs that run: ahead of Link, until they meet an enemy (and go off at once), a cracked floor or a wall (and go off a moment
/// later). One that stops beside Link is a bomb like any other: it burns as long, and he can lift it and throw it, over a rail for
/// example. The bomb button pressed again sets the running one off where it is.
/// </summary>
internal sealed class Bombchus
{
    private const int Speed = 40;            // (1/16 pixel a frame)
    private const int WaitThere = 30, LongestRun = 240, Reach = 7;
    private const int LongFuse = 0xA0;       // (the game's own for a bomb)
    private const int Beside = 40;           // pixels from Link's middle: so near that he can lift it, or that its blast would throw him back
    private const int CrackedFloor = 0x62;

    private readonly Treasury _treasury;
    private readonly ModImage _picture;
    private readonly List<Ancilla> _stopped = new();
    private Ancilla _running;
    private Facing _way;
    private int _left;       // frames it may still run

    public Bombchus(Treasury treasury, ModImage picture)
    {
        (_treasury, _picture) = (treasury, picture);
        Game.Ancillas[AncillaId.Bomb].Spawned.Subscribe(e => LaidDown((Ancilla)e.Actor));
    }

    private void LaidDown(Ancilla bomb)
    {
        if (_treasury[Treasure.Bombs] == 0) return;
        Game.Effects.SetBombLook(bomb, _picture, (int)Game.Link.Facing);
        (_running, _way, _left) = (bomb, Game.Link.Facing, LongestRun);
    }

    /// <summary>The bomb's button, while one runs: it goes off, and no other is laid.</summary>
    public bool Using()
    {
        if (_running is not { Exists: true }) return false;
        Stop(1);
        return true;
    }

    public void Update()
    {
        _stopped.RemoveAll(bomb => !bomb.Exists || HasBurnt(bomb) || TakenUp(bomb));
        if (_running == null) return;
        if (!_running.Exists || TakenUp(_running)) { _running = null; return; }
        if (!Game.World.IsPlaying) return;
        SetFuse(_running, LongFuse);
        if (MeetsEnemy() || --_left == 0) Stop(1);
        else if (IsOnCrackedFloor || !Advance()) Stop(IsBesideLink ? LongFuse : WaitThere);
    }

    public void Forget()
    {
        _running = null;
        _stopped.Clear();
    }

    // Link lifts it: from then on it is a bomb like any other, with all its time to be carried and thrown.
    private static bool TakenUp(Ancilla bomb)
    {
        if (Game.Memory.ancilla_K[bomb.Slot] == 0) return false;
        if (!HasBurnt(bomb)) SetFuse(bomb, LongFuse);
        return true;
    }

    private static bool HasBurnt(Ancilla bomb) => Game.Memory.ancilla_item_to_link[bomb.Slot] != 0;

    private static void SetFuse(Ancilla bomb, int frames) => Game.Memory.ancilla_arr3[bomb.Slot] = (byte)frames;

    private void Stop(int frames)
    {
        SetFuse(_running, frames);
        _stopped.Add(_running);
        _running = null;
    }

    private (int X, int Y) Step => _way switch { Facing.Up => (0, -1), Facing.Down => (0, 1), Facing.Left => (-1, 0), _ => (1, 0) };

    // (A bomb's place is its middle.) False: something stands in its way. Where Link can walk, it can run: sideways it is
    // as high in his row as he laid it.
    private bool Advance()
    {
        var (x, y) = Step;
        int top = _running.Y - _way switch { Facing.Up => 8, Facing.Down => 15, _ => 12 };
        if (!Game.Link.CanStandAt(_running.X - 8 + 3 * x, top + 3 * y)) return false;
        (_running.VelocityX, _running.VelocityY) = (Speed * x, Speed * y);
        _running.Move();
        (_running.VelocityX, _running.VelocityY) = (0, 0);
        return true;
    }

    // Well on it: the floor under its rear half, in the middle or at one of its sides, gives way to a blast.
    private bool IsOnCrackedFloor
    {
        get
        {
            if (!Game.World.IsIndoors) return false;
            var (x, y) = Step;
            for (int side = -Reach; side <= Reach; side += Reach)
                if ((int?)Game.World.Tiles.BehaviorAt(_running.X - 5 * x + side * y, _running.Y - 5 * y + side * x) == CrackedFloor) return true;
            return false;
        }
    }

    private bool IsBesideLink =>
        Math.Abs(_running.X - (Game.Link.X + 8)) <= Beside && Math.Abs(_running.Y - (Game.Link.Y + 12)) <= Beside;

    private bool MeetsEnemy()
    {
        var body = new Box(_running.X - Reach, _running.Y - Reach, 2 * Reach, 2 * Reach);
        return Foes.All.Any(foe => foe.Floor == _running.Floor && foe.HitBox.Overlaps(body));
    }
}
