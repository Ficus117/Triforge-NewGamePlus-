using Triforge.Api;

namespace NewGamePlus;

/// <summary>What some bosses do otherwise in New Game +, so that their fights are ones.</summary>
internal sealed class Tactics
{
    private const int Casting = 3;                                  // (Agahnim's state from his coming to his going)
    private const int Shown = 239, Charging = 192, Shooting = 112, Going = 16;    // (what he does at these times of it, which count down)
    private const int Again = 152;                                  // (the time it goes back to for his second shot)
    private const int Fuse = 32;                                    // (the time a new shot takes to burst, if it is of that kind)
    private const int BeforeLightning = 4;                          // (his next shot is lightning: with the splinters of this one still in
                                                                    // the air, the game runs out of places for their trails and stops)
    private const int UntilCapeAgain = 32;

    private bool _hasShotTwice;

    /// <summary>
    /// Moldorm's touch throws Link back, and off his tower: the danger of the fight. It ends what protects Link from it, the
    /// cape or the ring of the cane of Byrna, and the game's own touch does the rest.
    /// </summary>
    public static void Uncover(Sprite moldorm)
    {
        var memory = Game.Memory;
        if (memory.link_disable_sprite_damage == 0 || moldorm.Floor != Game.Link.Floor || !moldorm.HitBox.Overlaps(Game.Link.HitBox)) return;
        EndCharms();
    }

    /// <summary>The cape and the ring of Byrna end at once.</summary>
    public static void EndCharms()
    {
        var memory = Game.Memory;
        var ring = Game.Actors.OfType<Ancilla>().FirstOrDefault(a => a.Id == AncillaId.ByrnaSpark);
        if (ring == null && !Game.Link.IsCapeOn) return;
        ring?.Remove();
        memory.link_cape_mode = 0;
        memory.link_electrocute_on_touch = 0;
        memory.link_disable_sprite_damage = 0;
        memory.link_bunny_transform_timer = UntilCapeAgain;
        Game.Sound.PlayEffect(SoundEffect.Poof);
    }

    /// <summary>
    /// Agahnim in the castle waits half as long before he shoots, shoots twice most times he comes, and does not stay once his
    /// shots are gone: sent back to him, or lost. The times at which he does something are never passed over.
    /// </summary>
    public void Hurry(Sprite agahnim)
    {
        var memory = Game.Memory;
        if (agahnim.AiState != Casting)
        {
            _hasShotTwice = false;
            return;
        }
        int time = memory.sprite_delay_main[agahnim.Slot];
        if (time is < Shooting and > Going && !_hasShotTwice)
        {
            _hasShotTwice = true;
            if (memory.sprite_subtype[agahnim.Slot] == BeforeLightning) return;
            memory.sprite_delay_main[agahnim.Slot] = Again;
            return;
        }
        if (time == Shooting && _hasShotTwice) KeepWhole();
        bool isWaiting = time is < Shown and > Charging + 2 or < Charging - 1 and > Again ||
            time is < Shooting and > Going + 2 && !Game.Actors.OfType<Sprite>().Any(shot => shot.IsAlive && shot.GameType == SpriteId.AgahnimBalls);
        if (isWaiting) memory.sprite_delay_main[agahnim.Slot] = (byte)(time - 1);
    }

    // The second shot never bursts: one of the two can always be sent back.
    private static void KeepWhole()
    {
        var memory = Game.Memory;
        foreach (var shot in Game.Actors.OfType<Sprite>())
        {
            if (!shot.IsAlive || shot.GameType != SpriteId.AgahnimBalls || memory.sprite_B[shot.Slot] != 1 || memory.sprite_delay_main[shot.Slot] != Fuse) continue;
            memory.sprite_B[shot.Slot] = 0;
            memory.sprite_delay_main[shot.Slot] = 0;
        }
    }
}
