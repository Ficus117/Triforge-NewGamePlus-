using Triforge.Api;

namespace NewGamePlus;

/// <summary>A shield with a level sends back the shots it stops: they fly at the one who shot them, or back the way they came.</summary>
internal sealed class Parry(Treasury treasury)
{
    private const int HarmPerLevel = 12, Speed = 40, LongestFlight = 180;

    private readonly List<(Sprite Shot, int Left)> _returning = new();
    private readonly List<Action> _stopped = new();

    /// <summary>
    /// The shield stopped a shot, which is gone. The one that flies back comes with the end of the frame: the game still
    /// breaks the stopped arrow after this event, and it would be the new one, in the same slot.
    /// </summary>
    public void ShieldStopped(SpriteArgs e)
    {
        var shot = e.Sprite;
        if (treasury[Treasure.Shield] == 0 || shot.VelocityX == 0 && shot.VelocityY == 0) return;
        var (x, y, speedX, speedY, facing, shooter) = (shot.X, shot.Y, -shot.VelocityX, -shot.VelocityY, shot.Facing, shot.Maker);
        var type = Game.Sprites[shot.GameType];
        _stopped.Add(() => type.SpawnAnyway(x, y, back =>
        {
            back.Harmless = true;
            back.BlockedByShield = false;
            if (shooter is { IsAlive: true }) back.SetVelocityToward(shooter, Speed);
            else (back.VelocityX, back.VelocityY) = (speedX, speedY);
            back.Facing = Opposite(facing);
            _returning.Add((back, LongestFlight));
        }));
    }

    private static Facing Opposite(Facing facing) => facing switch
    {
        Facing.Up => Facing.Down, Facing.Down => Facing.Up, Facing.Left => Facing.Right, _ => Facing.Left,
    };

    public void Update()
    {
        foreach (var sendBack in _stopped) sendBack();
        _stopped.Clear();
        for (int i = _returning.Count - 1; i >= 0; i--)
        {
            var (shot, left) = _returning[i];
            var hit = shot.Exists ? Game.Actors.OfType<Sprite>().FirstOrDefault(s =>
                s.Kind == ActorKind.Enemy && !s.IsShot && !s.IsLookout && s.IsAlive && s.Touches(shot)) : null;    // (not a boss: see SmithHammer)
            hit?.HurtBy(HarmPerLevel * treasury[Treasure.Shield], shot);
            if (hit != null || left == 0) shot.Remove();
            if (hit != null || left == 0 || !shot.Exists) _returning.RemoveAt(i);
            else _returning[i] = (shot, left - 1);
        }
    }

    public void Forget()
    {
        _returning.Clear();
        _stopped.Clear();
    }
}
