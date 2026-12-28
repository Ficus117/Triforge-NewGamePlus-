using Triforge.Api;

namespace NewGamePlus;

/// <summary>What an angry boss does more of: it moves faster, or it shoots more often.</summary>
internal sealed class Rage
{
    private const int GameSpeed = 100;

    // Trinexx' last part, inside the walls of its room.
    private const int Left = 16, Right = 224, Top = 24, Bottom = 240, Room = 256;

    private readonly List<BossType> _quickened = new();

    /// <summary>The bosses are this angry, 1 to 3.</summary>
    public void Rise(int rage)
    {
        foreach (var type in Game.Bosses)
        {
            // Blind and his heads turn at exact places, which they would pass over with longer steps, and leave the room.
            if (type.Id == (SpriteId)BossId.Blind) continue;
            if (!_quickened.Contains(type))
            {
                if (type.Speed != GameSpeed) continue;    // (another mod's)
                _quickened.Add(type);
            }
            type.Speed = GameSpeed + 25 + 25 * rage;
        }
    }

    /// <summary>The fight is over.</summary>
    public void Calm()
    {
        foreach (var type in _quickened) type.Speed = GameSpeed;
        _quickened.Clear();
    }

    /// <summary>Each frame of the rage.</summary>
    public void Update(int rage)
    {
        foreach (var boss in Game.Actors.Bosses)
        {
            if (boss.GameType == (SpriteId)BossId.Blind) ShootSooner(boss, rage);
            else if (boss.GameType == (SpriteId)BossId.TrinexxRockHead && IsSnake) KeepInside(boss);
        }
    }

    // The time before Blind's next laser goes by faster.
    private static void ShootSooner(Sprite blind, int rage)
    {
        int wait = Game.Memory.sprite_stunned[blind.Slot];
        if (wait > rage) Game.Memory.sprite_stunned[blind.Slot] = (byte)(wait - rage);
    }

    // Trinexx without its shell goes after Link through the walls: at its own speed it hardly gets there.
    private static bool IsSnake => Game.Memory.overlord_x_hi[0] != 0;

    private static void KeepInside(Sprite snake)
    {
        int left = Game.Link.X / Room * Room, top = Game.Link.Y / Room * Room;    // (the part of the room Link is in)
        int x = Math.Clamp(snake.X, left + Left, left + Right), y = Math.Clamp(snake.Y, top + Top, top + Bottom);
        if (x != snake.X) snake.X = x;
        if (y != snake.Y) snake.Y = y;
    }
}
