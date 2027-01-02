using Triforge.Api;

namespace NewGamePlus.Power;

/// <summary>A skeleton's place in a room.</summary>
/// <param name="X">In tiles of 16 pixels from the room's top left.</param>
/// <param name="Color">One of <see cref="Skeleton"/>'s kinds.</param>
/// <param name="Turn">An archer's: 1 shoots down, -1 up.</param>
internal readonly record struct Stand(double X, double Y, int Color = Skeleton.Pale, int Turn = 0);

/// <summary>An enemy of the original game and its place, from the room's top left.</summary>
internal readonly record struct Foe(EnemyId Kind, double X, double Y);

/// <summary>A trap of the original game and its place, from the room's top left.</summary>
internal readonly record struct Trap(HazardId Kind, double X, double Y);

/// <summary>The way of a block of spikes, to and fro, from the room's top left.</summary>
internal readonly record struct Track(double X1, double Y1, double X2, double Y2, double Speed);

/// <summary>A room of the crypt and who waits in it.</summary>
/// <param name="Name">For what is kept of it.</param>
/// <param name="Area">Its floor.</param>
/// <param name="Skeletons">They stand there each time Link comes in.</param>
internal sealed record Chamber(string Name, Area Area, params Stand[] Skeletons)
{
    /// <summary>The original game's enemies that come with them.</summary>
    public Foe[] Foes { get; init; } = [];

    /// <summary>They are there each time Link comes in, also when the room is cleared; nobody has to beat them.</summary>
    public Trap[] Traps { get; init; } = [];
    public Track[] Tracks { get; init; } = [];

    /// <summary>In a room to clear, those who come from New Game +2 on when all the others are beaten.</summary>
    public Foe[] Second { get; init; } = [];

    /// <summary>One that a bomb or a hole has ended is back at its place after a while: the room's puzzle needs it.</summary>
    public bool IsReplaced { get; init; }

    /// <summary>It opens for good when nobody in the room stands any more; the room is empty from then on.</summary>
    public Gate Opens { get; init; }

    /// <summary>What was done here for good, after which nobody is in it any more; null: they always come.</summary>
    public string EmptyOnce { get; init; }

    /// <summary>Link sees as far as his lamp shines, and more with each of its braziers that burns.</summary>
    public bool IsDark { get; init; }

    /// <summary>World pixels of a place in it.</summary>
    public int WorldX(double x) => CryptPlan.Left + (int)((Area.X + x) * CryptPlan.Tile);
    public int WorldY(double y) => CryptPlan.Top + (int)((Area.Y + y) * CryptPlan.Tile);

    /// <summary>A world pixel is in it.</summary>
    public bool Contains(int x, int y) => Area.Contains((x - CryptPlan.Left) / (double)CryptPlan.Tile, (y - CryptPlan.Top) / (double)CryptPlan.Tile);
}
