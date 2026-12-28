using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// Bombs that run: ahead of Link, until they meet an enemy (and go off at once) or a wall (and go off a moment later).
/// The bomb button pressed again sets the running one off where it is: on a cracked floor, beside a switch...
/// </summary>
internal sealed class Bombchus
{
    private const int Speed = 40;            // (1/16 pixel a frame)
    private const int WaitAtWall = 30, LongestRun = 240, Reach = 7;
    private const int BombInHand = 1;        // (the game's number of the item on Y)
    private const int LongFuse = 0xA0;
    private const int StillHeld = 8;         // (frames: the game asks again and again as long as the button is down)

    private readonly Treasury _treasury;
    private readonly ModImage _picture;
    private Ancilla _running;
    private Facing _way;
    private int _left;       // frames it may still run
    private int _held;       // frames the press that set one off may still last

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
    public void ItemUsing(ItemUsingArgs e)
    {
        if (Game.Memory.current_item_y != BombInHand) return;
        bool isRunning = _running is { Exists: true };
        if (!isRunning && _held == 0) return;
        e.Cancel = true;
        _held = StillHeld;
        if (isRunning) Light(1);
    }

    public void Update()
    {
        if (_held > 0) _held--;
        if (_running == null) return;
        if (!_running.Exists || IsLifted) { _running = null; return; }
        if (!Game.World.IsPlaying) return;
        SetFuse(LongFuse);
        if (MeetsEnemy()) Light(1);
        else if (--_left == 0) Light(1);
        else if (!Advance()) Light(WaitAtWall);
    }

    public void Forget() => _running = null;

    // Link took it over his head: it is a bomb like any other from then on.
    private bool IsLifted => Game.Memory.ancilla_K[_running.Slot] != 0;

    private void SetFuse(int frames) => Game.Memory.ancilla_arr3[_running.Slot] = (byte)frames;

    private void Light(int frames)
    {
        SetFuse(frames);
        _running = null;
    }

    // (A bomb's place is its middle.) False: something stands in its way.
    private bool Advance()
    {
        var (x, y) = _way switch { Facing.Up => (0, -1), Facing.Down => (0, 1), Facing.Left => (-1, 0), _ => (1, 0) };
        if (!Game.Link.CanStandAt(_running.X - 8 + 3 * x, _running.Y - 8 + 3 * y)) return false;
        (_running.VelocityX, _running.VelocityY) = (Speed * x, Speed * y);
        _running.Move();
        (_running.VelocityX, _running.VelocityY) = (0, 0);
        return true;
    }

    private bool MeetsEnemy()
    {
        var body = new Box(_running.X - Reach, _running.Y - Reach, 2 * Reach, 2 * Reach);
        return Foes.All.Any(foe => foe.Floor == _running.Floor && foe.HitBox.Overlaps(body));
    }
}
