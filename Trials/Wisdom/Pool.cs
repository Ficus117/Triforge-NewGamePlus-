namespace NewGamePlus.Wisdom;

/// <summary>A body of water in a <see cref="PoolRoom"/>: where it is, how high it can be and how high it is.</summary>
internal sealed class Pool(int x, int width, int cap, Func<int> level, Func<int?> ice)
{
    public int X { get; } = x;
    public int Width { get; } = width;
    public int Cap { get; } = cap;
    public int Level => level();
    public int? Ice => ice();

    /// <summary>Where Link is on it: on its ice, else on its water, else on its floor (0).</summary>
    public int Surface => Ice ?? Level;

    /// <summary>The surface as it is seen: between two heights while water runs.</summary>
    public double Shown { get; set; }

    /// <summary>The same for the water under a sheet of ice.</summary>
    public double ShownLevel { get; set; }

    public WaterPicture Picture { get; } = new(width);

    public bool Has(int x) => x >= X && x < X + Width;
}
