using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The Moon Pearl keeps the Dark World from changing Link. Upgraded, it keeps other magic from him: the beam that makes a
/// bunny of him, the touch of anti-fairies and magic enemies that takes his magic, half the harm of magic shots, and half the time of
/// what enemies put on him: fire, cold, shocks and poison.
/// </summary>
internal sealed class WardingPearl(Treasury treasury)
{
    private const int Drained = 8, JustDrained = 16;    // (an anti-fairy takes this much, and then waits so many frames)
    private const byte DrainSound = 0x1D;

    // Those whose shots are magic; the game counts most shots as the one who sent them.
    private static readonly HashSet<SpriteId> s_magic =
    [
        SpriteId.Wizzrobe, SpriteId.FireballZora, SpriteId.AgahnimBalls, SpriteId.HelmasaurFireball, SpriteId.KodongoFire, SpriteId.MothulaBeam, SpriteId.Beamos,
        SpriteId.LaserEyeLeft, SpriteId.LaserEyeRight, SpriteId.LaserEyeTop, SpriteId.LaserEyeBottom, SpriteId.VitreousLightning, SpriteId.BunnyBeam,
    ];

    private int _magic;    // Link's, before the frame

    private bool Wards => treasury[Treasure.MoonPearl] > 0;

    public void FrameStarting() => _magic = Game.Link.Magic;

    /// <summary>An enemy hurts Link.</summary>
    public void Struck(DamageArgs hit)
    {
        if (Wards && hit.Attacker is { } attacker && s_magic.Contains(attacker.GameType)) hit.Amount = (hit.Amount + 1) / 2;
    }

    /// <summary>An enemy is about to set Link on fire, slow him, shock him or poison him.</summary>
    public void Giving(StatusArgs e)
    {
        if (Wards && e.Who == Game.Link && e.From is Sprite) e.Frames = (e.Frames + 1) / 2;
    }

    /// <summary>After each frame.</summary>
    public void Update()
    {
        if (!Wards) return;
        var memory = Game.Memory;
        memory.link_timer_tempbunny = 0;    // (the beam has just struck him: he would change with his next step)
        if (Game.Link.Magic >= _magic || !Game.Actors.OfType<Sprite>().Any(HasJustDrained)) return;
        Game.Link.Magic += Math.Min(Drained, _magic - Game.Link.Magic);
        if (memory.sound_effect_2 == DrainSound) memory.sound_effect_2 = 0;
    }

    private static bool HasJustDrained(Sprite sprite) =>
        sprite.GameType is SpriteId.AntiFairy or SpriteId.AntiFairy2 && sprite.State == SpriteState.Active && sprite.Timer == JustDrained;
}
