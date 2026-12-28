using Triforge.Api;

namespace NewGamePlus;

/// <summary>The boomerang turns green, and stuns those it bounced off before.</summary>
internal sealed class GreenBoomerang
{
    private const int StunPerLevel = 90;    // (frames)

    private readonly Treasury _treasury;
    private readonly Recolor _look = new(Greener);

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

    /// <summary>After each frame: whom it touches and the game has not stunned.</summary>
    public void Update()
    {
        if (_treasury[Treasure.Boomerang] is not (> 0 and var level)) return;
        foreach (var boomerang in Game.Actors.OfType<Ancilla>().Where(a => a.Id == AncillaId.Boomerang))
            foreach (var foe in Foes.All.Where(f => f.Kind == ActorKind.Enemy && !f.IsBossPart && f.State == SpriteState.Active &&
                                                    f.Floor == boomerang.Floor && f.Touches(boomerang)).ToList())
            {
                (foe.State, foe.StunTimer, foe.Timer) = (SpriteState.Stunned, Math.Min(255, StunPerLevel * level), 0);    // (the timer: the sword passes through it as long as that runs)
                foe.Stop();
                foe.PlaySound(SoundEffect.EnemyHit);
            }
    }

    // The game's reds and blues in green, as light as they are.
    private static uint Greener(uint color)
    {
        int r = Recolor.Red(color), g = Recolor.Green(color), b = Recolor.Blue(color), most = Math.Max(r, Math.Max(g, b)), least = Math.Min(r, Math.Min(g, b));
        return most - least < 40 ? color : Recolor.Rgb(least / 2 + most / 8, most, least / 2 + most / 6);
    }
}
