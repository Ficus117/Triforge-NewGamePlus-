using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// Blind has no health that counts: the game gives it back at each strike, and takes a head off at every third one, whatever
/// struck. In New Game + a head comes off after more of them, fewer with a stronger sword, and the health bar goes by that.
/// </summary>
internal sealed class BlindsHeads
{
    private const int Heads = 3, StrikesPerHead = 3;
    private const int Counting = 11, LastStrike = StrikesPerHead - 1;    // (the frame of his start at which the game counts the strike)
    private const double Nearly = 0.001;

    private readonly Might _might;
    private bool _isCounted;

    public BlindsHeads(Might might) => _might = might;

    /// <summary>After each frame: when the game is about to count a strike, it is told whether that is the head's last one.</summary>
    /// <param name="taken">What this head has taken, in strikes without an upgrade.</param>
    /// <returns>What it has taken now.</returns>
    public double Strike(Sprite blind, double taken, double tougher)
    {
        var memory = Game.Memory;
        int slot = blind.Slot;
        // The time he can't be struck in goes down once more before the game looks at it.
        bool isCounting = memory.sprite_F[slot] == Counting && memory.sprite_delay_aux4[slot] <= 1;
        if (!isCounting || _isCounted)
        {
            _isCounted = isCounting;
            return taken;
        }
        _isCounted = true;
        taken += _might.OfSword;
        bool isLast = taken >= StrikesPerHead * tougher - Nearly;
        memory.sprite_z_subpos[slot] = (byte)(isLast ? LastStrike : 0);
        return isLast ? 0 : taken;
    }

    /// <summary>What is left of him, 0 to 1.</summary>
    public float Left(double taken, double tougher) =>
        (float)Math.Clamp((Heads - Game.Memory.sprite_limit_instance - taken / (StrikesPerHead * tougher)) / Heads, 0, 1);
}
