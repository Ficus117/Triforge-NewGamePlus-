using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>A room with a flat floor: a back wall, and ways in it and at its foot.</summary>
internal abstract class PlainRoom(Temple temple, RoomId id, int width, int height, int wall, int top = 16) : TrialRoom(temple, id, width, height)
{
    /// <summary>Where the back wall begins.</summary>
    protected int Top { get; } = top;

    /// <summary>Where the back wall ends and the floor begins.</summary>
    protected int Floor { get; } = wall;

    /// <summary>A way in the back wall.</summary>
    protected Way AddDoor(int x, Lock shut = Lock.None, string deed = null) => AddWay(x, Floor - 32, Facing.Up, shut, deed);

    /// <summary>The way at the foot of the room.</summary>
    protected Way AddFoot(Lock shut = Lock.None) => AddWay(Width / 2 - Way.Width / 2, Height - Foot, Facing.Down, shut);

    protected override void Lay() => Set(Side, Floor, Width - 2 * Side, Height - Foot - Floor, TileBehavior.Floor);

    protected override void Paint(Canvas picture)
    {
        PaintWalls(picture, Top, Floor);
        foreach (var way in Ways) PaintWay(picture, way);
    }
}
