using Triforge.Api;

namespace NewGamePlus;

/// <summary>The blacksmith's hammer: its blow runs on over three spaces in front of Link, and strikes twice as hard.</summary>
internal sealed class SmithHammer
{
    private const int HammerInHand = 2, Struck = 1;    // (the game's: what he swings, and the step at which it comes down)
    private const int Spaces = 3, Space = 16, Harm = 16;
    private const int WeaponClasses = 16, HammerClass = 3;    // (the game's table of what each weapon does to each of its sprites)
    private const int NextSpace = 4;                   // (frames until the blow is at the next space)

    private readonly Treasury _treasury;
    private readonly ParticleSystem _sparks;
    private int _step;
    private (int X, int Y, Facing Way) _blow;
    private int _runs;    // frames the blow still runs on

    public SmithHammer(Treasury treasury, ModImage spark)
    {
        _treasury = treasury;
        _sparks = Game.Graphics.AddParticles(spark);
        (_sparks.Life, _sparks.Speed, _sparks.PullY, _sparks.AnyAngle, _sparks.InFront) = (0.3, 90, 160, true, true);
    }

    public void Update()
    {
        int step = (Game.Memory.link_item_in_hand & HammerInHand) != 0 ? Game.Memory.player_handler_timer : 0;
        if (step == Struck && _step != Struck && _treasury[Treasure.Hammer] > 0) Strike();
        _step = step;
        if (_runs > 0) RunOn();
    }

    private void Strike()
    {
        var link = Game.Link;
        _blow = (link.X + 8, link.Y + 12, link.Facing);
        _runs = Spaces * NextSpace;
    }

    // One space after the other: sparks fly, and who stands there is struck, if the hammer itself has not just done it.
    private void RunOn()
    {
        if (_runs-- % NextSpace != 0) return;
        int i = Spaces - _runs / NextSpace;
        var (stepX, stepY) = _blow.Way.Step();
        int x = _blow.X + stepX * i * Space, y = _blow.Y + stepY * i * Space;
        _sparks.Emit(10, x, y);
        var space = new Box(x - 10, y - 10, 20, 20);
        foreach (var foe in Foes.All.Where(f => FeelsHammer(f) && f.Floor == Game.Link.Floor && f.HitBox.Overlaps(space)).ToList())
            foe.HurtBy((int)(Harm * Might.HammerHarm(_treasury[Treasure.Hammer])), Game.Link);
    }

    // Whom the hammer does nothing to in the game, the ground's shaking does not hurt either. A boss feels the hammer itself
    // only: some of its parts are not there to be struck, and its fight goes wrong without them (Vitreous' eyes in the slime).
    private static bool FeelsHammer(Sprite foe) => foe.Kind == ActorKind.Enemy &&
        Game.Memory.enemy_damage_data[(int)Game.Sprites[foe.GameType].HurtLike * WeaponClasses + HammerClass] != 0;

    public void Forget() => _runs = 0;
}
