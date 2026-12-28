using Triforge.Api;

namespace NewGamePlus;

/// <summary>Those Link fights, as his treasures look for them.</summary>
internal static class Foes
{
    /// <summary>Every enemy and boss there now, without their shots.</summary>
    public static IEnumerable<Sprite> All => Game.Actors.OfType<Sprite>()
        .Where(s => s.Kind is ActorKind.Enemy or ActorKind.Boss && s.IsAlive && !s.IsShot && !s.IsLookout);

    /// <summary>One step the way someone faces.</summary>
    public static (int X, int Y) Step(this Facing facing) => facing switch
    {
        Facing.Up => (0, -1), Facing.Down => (0, 1), Facing.Left => (-1, 0), _ => (1, 0),
    };
}
