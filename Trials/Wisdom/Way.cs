using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>What keeps a way shut.</summary>
internal enum Lock { None, SmallKey, BigKey, Bars }

/// <summary>A way out of a room of the trial: where it is, what shuts it, and the way of the other room it leads to.</summary>
internal sealed class Way(TrialRoom room, int x, int y, Facing side, Lock shut = Lock.None, string deed = null)
{
    public const int Width = 32;

    public TrialRoom Room { get; } = room;

    /// <summary>Its left and top, room pixels: 32 wide, 32 high.</summary>
    public int X { get; } = x;
    public int Y { get; } = y;

    /// <summary>Up: in a wall before Link. Down: at the foot of the room.</summary>
    public Facing Side { get; } = side;
    public Lock Lock { get; } = shut;

    /// <summary>What is kept once it was unlocked.</summary>
    public string Deed { get; } = deed;

    public Way To { get; private set; }

    /// <summary>Bars: whether they are up now.</summary>
    public bool IsRaised { get; set; } = true;

    /// <summary>Where Link stands as he comes in by it: room pixels, his top left.</summary>
    public (int X, int Y) Inside => _inside ?? (Side == Facing.Up ? (X + 8, Y + 10) : (X + 8, Y - 30));

    private (int, int)? _inside;

    /// <summary>He comes in somewhere else: by a stair in the floor.</summary>
    public Way ComesInAt(int left, int top)
    {
        _inside = (left, top);
        return this;
    }

    /// <summary>Link walking into this leaves by it.</summary>
    public RoomArea Threshold => Side == Facing.Up ? new RoomArea(X, Y, Width, 8) : new RoomArea(X, Y + 16, Width, 8);

    public static void Join(Way one, Way other) => (one.To, other.To) = (other, one);
}
