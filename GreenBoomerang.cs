using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The boomerang turns green, stuns those it bounced off before, and all for longer. From an enemy it hits it flies on
/// to another one before it comes back: to one more with each level.
/// </summary>
internal sealed class GreenBoomerang
{
    private const int GameStun = 128, StunPerLevel = 48, LongestStun = 255;    // (every other frame one less)
    private const int Reach = 144, HighestFlyer = 40;    // (pixels from one enemy to the next; one higher up is out of reach)
    private const int Speed = 48, LongestFlight = 100;   // (1/16 pixel a frame: that of the Magical Boomerang; frames to the next enemy)
    private const byte ByBoomerang = (byte)AncillaId.Boomerang;

    private readonly Treasury _treasury;
    private readonly Recolor _look = new(GreenItems.Greener);

    private readonly HashSet<Sprite> _hit = new();    // in this throw
    private Ancilla _thrown;
    private Sprite _next;         // the enemy it flies on to
    private int _floor, _flights;
    private bool _comesBack;

    public GreenBoomerang(Treasury treasury)
    {
        _treasury = treasury;
        treasury.Changed += () =>
        {
            var type = Game.Ancillas[AncillaId.Boomerang];
            if (treasury[Treasure.Boomerang] > 0) type.Look ??= _look;
            else if (type.Look == _look) type.Look = null;
        };
    }

    /// <summary>After each frame.</summary>
    public void Update()
    {
        if (_treasury[Treasure.Boomerang] is not (> 0 and var level)) return;
        var boomerang = Game.Actors.OfType<Ancilla>().FirstOrDefault(a => a.Id == AncillaId.Boomerang);
        if (boomerang != _thrown)
        {
            Forget();
            _thrown = boomerang;
        }
        if (boomerang == null || !Game.World.IsPlaying) return;
        Stun(Math.Min(LongestStun, GameStun + StunPerLevel * level));
        if (!_comesBack) Fly(level);
        // the game marks what it hits: nothing is marked as the next frame begins
        foreach (var sprite in Game.Actors.OfType<Sprite>().Where(IsMarked)) Game.Memory.Set_sprite_unk2(sprite.Slot, 0);
    }

    private static bool IsMarked(Sprite one) => Game.Memory.Get_sprite_unk2(one.Slot) == ByBoomerang;

    private void Fly(int level)
    {
        if (!HasTurned) _floor = _thrown.Floor;    // (one that comes back is on Link's floor)
        else if (!FliesOn(level)) return;
        if (_next != null) Steer();
    }

    public void Forget()
    {
        _hit.Clear();
        (_thrown, _next, _flights, _comesBack) = (null, null, 0, false);
    }

    private bool HasTurned
    {
        get => Game.Memory.ancilla_item_to_link[_thrown.Slot] != 0;
        set => Game.Memory.ancilla_item_to_link[_thrown.Slot] = (byte)(value ? 1 : 0);
    }

    // Those it touches: the game's own stun lasts longer, and those it does nothing to are stunned too.
    private void Stun(int time)
    {
        foreach (var foe in Foes.All.Where(f => f.Kind == ActorKind.Enemy && !f.IsBossPart &&
                                                !f.IgnoresProjectiles && f.Floor == _thrown.Floor && f.Touches(_thrown)).ToList())
        {
            if (foe.State == SpriteState.Active)
            {
                (foe.State, foe.Timer) = (SpriteState.Stunned, 0);    // (the timer: the sword passes through it as long as that runs)
                foe.Stop();
                foe.PlaySound(SoundEffect.EnemyHit);
            }
            if (foe.State == SpriteState.Stunned) foe.StunTimer = Math.Max(foe.StunTimer, time);
        }
    }

    // The game has turned it back in this frame: at something it hit, a wall, the picture's edge or the end of its way.
    private bool FliesOn(int level)
    {
        var met = Game.Actors.OfType<Sprite>().FirstOrDefault(IsMarked);
        bool isNothing = met is { IsLookout: true };    // (what a soldier looks around with: unseen, and the game has it stop a boomerang)
        if (met == null) _next = null;
        else if (isNothing) { }
        else if (_next == null ? met.Kind is ActorKind.Enemy or ActorKind.Boss && !met.IsShot : met == _next)
        {
            _hit.Add(met);
            _next = _flights < level ? NextFrom(_thrown) : null;
            if (_next != null) _flights++;
        }
        // (else: something on its way, or still the one it comes from)
        _comesBack = _next == null && !isNothing;
        if (_comesBack) return false;
        HasTurned = false;
        _thrown.Floor = _floor;
        if (!isNothing) _thrown.Step = LongestFlight;
        return true;
    }

    private void Steer()
    {
        if (!CanBeNext(_next)) _next = NextFrom(_thrown);    // (beaten, or gone into the ground or the water)
        if (_next == null)
        {
            HasTurned = _comesBack = true;
            return;
        }
        var ((x, y), (toX, toY)) = (MiddleOf(_thrown.HitBox), MiddleOf(_next.HitBox));
        double far = Math.Max(1, Distance(_thrown, _next));
        (_thrown.VelocityX, _thrown.VelocityY) = ((int)(Speed * (toX - x) / far), (int)(Speed * (toY - y) / far));
        _thrown.Facing = Math.Abs(toX - x) > Math.Abs(toY - y) ? toX < x ? Facing.Left : Facing.Right : toY < y ? Facing.Up : Facing.Down;
        Game.Memory.Set_ancilla_K(_thrown.Slot, 0);    // (what slows it down at the end of its way)
        Game.Memory.hookshot_effect_index = 0;         // (the edges of the picture it turns back at)
    }

    private Sprite NextFrom(Ancilla boomerang) => Foes.All
        .Where(f => CanBeNext(f) && f.State == SpriteState.Active && Distance(boomerang, f) <= Reach && f.CanSee(boomerang))
        .MinBy(f => Distance(boomerang, f));

    private bool CanBeNext(Sprite foe) => foe.IsAlive && foe.Kind == ActorKind.Enemy && !foe.IsBossPart && !_hit.Contains(foe) && foe.Floor == _floor &&
        !foe.IgnoresProjectiles && !foe.IsOffScreen && foe.Z <= HighestFlyer && !IsStatue(foe);

    // An Armos that has not woken up yet.
    private static bool IsStatue(Sprite foe) => foe.GameType == SpriteId.ArmosStatue && foe.AiState == 0;

    private static double Distance(Ancilla boomerang, Sprite foe)
    {
        var ((x, y), (toX, toY)) = (MiddleOf(boomerang.HitBox), MiddleOf(foe.HitBox));
        return Math.Sqrt((toX - x) * (toX - x) + (toY - y) * (toY - y));
    }

    private static (int X, int Y) MiddleOf(Box box) => (box.X + box.Width / 2, box.Y + box.Height / 2);
}
