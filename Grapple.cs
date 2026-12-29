using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The grappling hook: an enemy of Link's size or smaller comes back with it, and he goes to a bigger one. Either way
/// he strikes with his sword as soon as they are near.
/// </summary>
internal sealed class Grapple(Treasury treasury)
{
    private const int LargestCaught = 24;                        // (pixels: the body of one that comes with the hook)
    private const int Near = 10, StandsBefore = 15;              // (pixels from Link's middle to its body: where it is put; where he stops)
    private const int Stunned = 60, WaitsToStrike = 30, StrikeLasts = 20;
    private const int ThrownInAFrame = 8;
    private const byte Pulls = 1;
    private const int NoSword = 0;

    // Their bodies are no bigger, but they are.
    private static readonly HashSet<SpriteId> s_heavy = [SpriteId.Hinox, SpriteId.Lynel, SpriteId.StalfosKnight, SpriteId.Freezor,
        SpriteId.GreenEyegore, SpriteId.RedEyegore, SpriteId.ArmosStatue, SpriteId.ChainChomp];

    private Ancilla _hook;
    private Sprite _foe;
    private Sprite _held;      // the one that came, before Link
    private Sprite _puff;      // one of Arrghus's that the game itself pulls off him
    private bool _comes;       // the enemy comes to Link; else he goes to it
    private int _toStrike;     // frames in which he may still strike
    private int _strikes;      // frames his strike lasts
    private int? _beamFrom;    // the sword from which on a beam flies, but for this strike

    /// <summary>The strike Link follows the hook with.</summary>
    public bool IsStriking => _strikes > 0;

    private static bool IsHeavy(Sprite foe) => foe.Kind == ActorKind.Boss || foe.IsBossPart || s_heavy.Contains(foe.GameType) || foe.ActiveScale > 1 ||
        foe.HitBox.Width > LargestCaught || foe.HitBox.Height > LargestCaught;

    /// <summary>After each frame: the hook has caught somebody, or brings him, or Link.</summary>
    public void Update()
    {
        if (_toStrike > 0) _toStrike--;
        if (_strikes > 0 && --_strikes == 0) LetBeamFly();
        // it stays before Link until the sword has struck it
        if (_held is { IsAlive: true, HitFlash: 0, PendingDamage: 0 } && _toStrike + _strikes > 0) Hold(_held, PlaceBefore(_held));
        else _held = null;
        if (treasury[Treasure.Hookshot] == 0) return;
        if (_hook is not { Exists: true }) _hook = Game.Actors.OfType<Ancilla>().FirstOrDefault(a => a.Id == AncillaId.Hookshot);
        if (_foe is { IsAlive: false }) _foe = null;    // (it was too weak for the hook, or fell into a pit on its way)
        if (_foe == null)
        {
            if (PullsPuff()) return;
            if (_hook != null && Game.Memory.related_to_hookshot == 0) Catch();
            return;
        }
        if (_comes) Bring();
        else GoTo();
    }

    // Arrghus is behind his puffs, and the hook takes them off him one by one: the game's own way, and then the strike.
    private bool PullsPuff()
    {
        if (_puff == null && _hook != null)
            _puff = Game.Actors.OfType<Sprite>().FirstOrDefault(s => IsPuff(s) && Game.Memory.Get_sprite_B(s.Slot) == _hook.Slot + 1);
        if (_puff == null) return false;
        if (_hook is { Exists: true }) return true;
        if (_puff.IsAlive) Arrive();
        _puff = null;
        return false;
    }

    private static bool IsPuff(Sprite one) => one.GameType == (SpriteId)BossId.Arrghi;

    private static bool IsBehindPuffs(Sprite foe) => foe.GameType == (SpriteId)BossId.Arrghus && Foes.All.Any(IsPuff);

    private void Catch()
    {
        // (to the game, two side by side touch too; and one it has just struck is thrown a few pixels away before the frame is over)
        Box touched = Around(_hook.HitBox, 1), struck = Around(_hook.HitBox, ThrownInAFrame);
        _foe = Foes.All.FirstOrDefault(f => f.Floor == _hook.Floor && !f.IgnoresProjectiles && !IsPuff(f) && !IsBehindPuffs(f) &&
            f.HitBox.Overlaps(f.RecoilTimer > 0 || f.State == SpriteState.Stunned ? struck : touched));
        if (_foe == null) return;
        _comes = !IsHeavy(_foe);
        if (!_comes)
        {
            // the game's own pull, as to a post: it takes him there over pits and water
            Game.Memory.related_to_hookshot = Pulls;
            Game.Memory.hookshot_effect_index = (byte)_hook.Slot;
            return;
        }
        if (_hook.Step != 0) return;
        _hook.Step = 1;
        (_hook.VelocityX, _hook.VelocityY) = (-_hook.VelocityX, -_hook.VelocityY);
    }

    private static Box Around(Box box, int pixels) => new(box.X - pixels, box.Y - pixels, box.Width + 2 * pixels, box.Height + 2 * pixels);

    private void Bring()
    {
        var (stepX, stepY) = Game.Link.Facing.Step();
        var (x, y) = MiddleOf(_foe);
        var (hereX, hereY) = PlaceBefore(_foe);
        // (how far it still is, the way it comes)
        bool isHere = _hook is not { Exists: true } || (x - hereX) * stepX + (y - hereY) * stepY <= 0;
        // the hook's own blow is over: else it throws the enemy back, and its stun takes the place of the sword's harm
        (_foe.RecoilTimer, _foe.RecoilX, _foe.RecoilY, _foe.HitFlash, _foe.PendingDamage) = (0, 0, 0, 0, 0);
        Hold(_foe, isHere ? (hereX, hereY) : (_hook.X + 4, _hook.Y + 4));
        if (!isHere) return;
        _held = _foe;
        Arrive();
    }

    // Stunned, with its body's middle at a place.
    private static void Hold(Sprite foe, (int X, int Y) to)
    {
        (foe.State, foe.StunTimer, foe.Timer) = (SpriteState.Stunned, Stunned, 0);    // (the timer: the sword passes through it as long as that runs)
        var (x, y) = MiddleOf(foe);
        (foe.X, foe.Y) = (foe.X + to.X - x, foe.Y + to.Y - y);
        foe.Stop();
    }

    private static (int X, int Y) MiddleOf(Sprite foe) => (foe.HitBox.X + foe.HitBox.Width / 2, foe.HitBox.Y + foe.HitBox.Height / 2);

    // Where Link's sword reaches it.
    private static (int X, int Y) PlaceBefore(Sprite foe)
    {
        var (stepX, stepY) = Game.Link.Facing.Step();
        int near = Near + (stepX != 0 ? foe.HitBox.Width : foe.HitBox.Height) / 2;
        return (Game.Link.X + 8 + stepX * near, Game.Link.Y + 12 + stepY * near);
    }

    private void GoTo()
    {
        var (stepX, stepY) = Game.Link.Facing.Step();
        var body = _foe.HitBox;
        // what is left between him and its body, the way he goes
        int gap = Game.Link.Facing switch
        {
            Facing.Up => Game.Link.Y + 8 - body.Bottom, Facing.Down => body.Y - Game.Link.Y - 8,
            Facing.Left => Game.Link.X + 8 - body.Right, _ => body.X - Game.Link.X - 8,
        };
        if (_hook is { Exists: true } && Game.Memory.related_to_hookshot != 0 && gap > StandsBefore) return;
        if (_hook is { Exists: true }) Game.Memory.ancilla_item_to_link[_hook.Slot] = 0;    // (the pull ends in the next frame)
        Arrive();
    }

    private void Arrive()
    {
        _foe = null;
        _toStrike = WaitsToStrike;
    }

    /// <summary>Before a frame: he has the hook back, and strikes.</summary>
    public void InputRead(InputArgs e)
    {
        if (_toStrike == 0 || Game.Link.State != LinkState.Ground || !Game.World.IsPlaying || _hook is { Exists: true }) return;
        // no beam flies ahead of the blade: it would strike first, and far less hard
        if (_strikes == 0) _beamFrom = Game.Items.Functions.SwordBeamFrom;
        Game.Items.Functions.SwordBeamFrom = NoSword;
        (_toStrike, _strikes) = (0, StrikeLasts);
        e.Held |= Buttons.B;
    }

    private void LetBeamFly() => Game.Items.Functions.SwordBeamFrom = _beamFrom;

    public void Forget()
    {
        if (_strikes > 0) LetBeamFly();
        (_hook, _foe, _held, _puff, _toStrike, _strikes) = (null, null, null, null, 0, 0);
    }
}
