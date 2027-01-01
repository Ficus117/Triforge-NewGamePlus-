using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The king's grip, of the big chest in the Trial of Power: Link lifts a foe that the boomerang or the hook has stunned, and
/// throws him. He strikes whom he meets, and is hurt himself as he comes down. (A frozen one the game itself lets him lift.)
/// </summary>
internal sealed class KingsGrip(Treasury treasury)
{
    private const int Lifting = 16, InHand = 0x50, AfterThrow = 0x48, Unk4Stunned = (int)SpriteState.Stunned;
    private const int SpeedOfThrow = 24;
    private const int More = 24;              // (health, beside what a thrown pot does)
    private const Weapon Blow = (Weapon)3;    // (the class of what the game throws)

    private Sprite _held;
    private bool _flies;
    private readonly HashSet<Sprite> _met = [];

    public void Forget() => _held = null;

    public void Update()
    {
        if (_held != null) Follow();
        if (_held != null || treasury[Treasure.KingsGrip] == 0 || !Game.World.IsPlaying || Game.Link.IsDashing) return;
        var memory = Game.Memory;
        var (dx, dy) = Game.Link.Facing.Step();
        var hands = new Box(Game.Link.X + 2 + 9 * dx, Game.Link.Y + 10 + 9 * dy, 12, 12);
        foreach (var foe in Foes.All)
        {
            if (foe.State != SpriteState.Stunned || foe.IsFrozen || foe.ModType != null || Grapple.IsHeavy(foe) || foe.Floor != Game.Link.Floor ||
                !hands.Overlaps(new Box(foe.X, foe.Y, 16, 16))) continue;
            if (memory.flag_is_sprite_to_pick_up_cached != foe.Slot + 1)
            {
                if (Game.Link.IsCarrying) continue;
                memory.flag_is_sprite_to_pick_up = (byte)(foe.Slot + 1);
                return;
            }
            memory.flag_is_sprite_to_pick_up_cached = 0;
            (foe[SpriteField.Unk3], foe[SpriteField.Unk4]) = (0, Unk4Stunned);
            (foe.State, foe.Timer, foe.StunTimer) = (SpriteState.Carried, Lifting, InHand);
            foe.PlaySound(SoundEffect.Lift);
            (_held, _flies) = (foe, false);
            _met.Clear();
            return;
        }
    }

    // In his hands the foe does not come to; thrown, he flies as the game's things do, and he strikes.
    private void Follow()
    {
        var foe = _held;
        if (!foe.IsAlive || foe.State is not (SpriteState.Carried or SpriteState.Stunned)) { _held = null; return; }
        if (foe.State == SpriteState.Carried)
        {
            foe.StunTimer = InHand;
            return;
        }
        if (!_flies) (_flies, foe.StunTimer) = (true, AfterThrow);
        if (Math.Abs(foe.VelocityX) + Math.Abs(foe.VelocityY) >= SpeedOfThrow)
            foreach (var other in Foes.All.Where(one => one != foe && one.HitBox.Overlaps(new Box(foe.X, foe.Y, 16, 16)) && _met.Add(one)).ToList()) Strike(other);
        if (foe.Z > 1) return;
        _held = null;
        Strike(foe);
    }

    private static void Strike(Sprite foe)
    {
        foe.Hurt(Blow);
        if (!Grapple.IsHeavy(foe)) foe.Damage(More);
    }
}
