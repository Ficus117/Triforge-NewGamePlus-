using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The enemies that came in where one of their kind was a frame before, as Link goes from one place to another: for
/// Triforge these are still the ones before them, and it raises no Spawned event.
/// </summary>
internal sealed class Newcomers
{
    private const int NoStep = 32;    // (pixels: farther than anyone moves in one frame)

    private readonly record struct Seen(Sprite Sprite, int Health, int X, int Y);

    private readonly Dictionary<int, Seen> _seen = new();    // by slot, a frame ago
    private (bool, RoomId?, int) _place;
    private bool _onTheWay;

    /// <summary>Each frame: is Link on his way.</summary>
    public void Update()
    {
        var world = Game.World;
        var place = (world.IsIndoors, world.Room, (int)Game.Memory.overworld_area_index);
        bool moves = place != _place || world.Module is not (GameModule.Dungeon or GameModule.Overworld or GameModule.OverworldSpecial or GameModule.Interface);
        _place = place;
        IsLinkOnTheWay = _onTheWay | (_onTheWay = !world.IsPlaying && (moves || _onTheWay));    // (the last frame of the way too)
    }

    public bool IsLinkOnTheWay { get; private set; }

    /// <summary>This one is another than the one of its kind there was.</summary>
    public bool IsNew(Sprite enemy) => IsLinkOnTheWay && _seen.TryGetValue(enemy.Slot, out var before) && before.Sprite == enemy &&
        (before.Health != enemy.Health || Math.Abs(before.X - enemy.X) > NoStep || Math.Abs(before.Y - enemy.Y) > NoStep);

    /// <summary>It is there, at the end of this frame.</summary>
    public void Remember(Sprite enemy) => _seen[enemy.Slot] = new(enemy, enemy.Health, enemy.X, enemy.Y);

    public void Forget() => _seen.Clear();
}
