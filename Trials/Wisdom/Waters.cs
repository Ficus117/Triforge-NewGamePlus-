using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>The three basins of the Trial of Wisdom, which share one fixed amount of water.</summary>
internal enum Basin { West, North, East }

/// <summary>
/// The water of the trial: how much each basin holds, and the one sheet of ice there can be. It is kept in the game file.
/// The rules are those of basins.py (the checker of the puzzle): change a number only after it has run again.
/// </summary>
/// <param name="adventure">The number of the adventure played: each begins with the water as it was at first.</param>
internal sealed class Waters(ModFileData file, Func<int> adventure)
{
    private const string Key = "Wisdom.Water";
    private static readonly int[] s_caps = [5, 3, 4], s_start = [0, 3, 3], s_asked = [3, 2, 1];

    private int[] _now;    // the three levels, the basin with ice (-1: none), the height of the sheet

    /// <summary>Water ran from one basin into another: how much.</summary>
    public event Action<Basin, Basin, int> Poured;

    /// <summary>The levels or the ice changed.</summary>
    public event Action Changed;

    private int[] Now => _now ??= file.Get<int[]>(Key) is { Length: 6 } kept && kept[5] == adventure() ? kept[..5] : [.. s_start, -1, 0];

    public static int CapOf(Basin basin) => s_caps[(int)basin];
    public static int AskedOf(Basin basin) => s_asked[(int)basin];

    public int this[Basin basin] => Now[(int)basin];

    /// <summary>The height of the ice in a basin; null: it has none.</summary>
    public int? IceIn(Basin basin) => Now[3] == (int)basin ? Now[4] : null;

    /// <summary>Where Link is in a basin: on its ice, else on its water, else on its floor (0).</summary>
    public int SurfaceOf(Basin basin) => IceIn(basin) ?? this[basin];

    /// <summary>The water the seal in the hall asks for, and no ice anywhere.</summary>
    public bool FitsTheSeal => Now[3] < 0 && Now[0] == s_asked[0] && Now[1] == s_asked[1] && Now[2] == s_asked[2];

    public bool AreAtStart => Now[3] < 0 && Now[0] == s_start[0] && Now[1] == s_start[1] && Now[2] == s_start[2];

    /// <summary>Read from the game file again (another file, a saved state).</summary>
    public void Forget() => _now = null;

    /// <summary>A lever: water runs until the one is empty or the other full. A sheet of ice is a lid. False: nothing could run.</summary>
    public bool Pour(Basin from, Basin into)
    {
        int amount = Math.Min(this[from], (IceIn(into) ?? CapOf(into)) - this[into]);
        if (amount <= 0) return false;
        Now[(int)from] -= amount;
        Now[(int)into] += amount;
        Keep();
        Poured?.Invoke(from, into, amount);
        return true;
    }

    /// <summary>The surface of a basin freezes where it is; the sheet there was elsewhere melts. False: no water, or ice already.</summary>
    public bool Freeze(Basin basin)
    {
        if (this[basin] == 0 || IceIn(basin) != null) return false;
        (Now[3], Now[4]) = ((int)basin, this[basin]);
        Keep();
        return true;
    }

    /// <summary>The sheet of a basin melts. What is left is the water under it.</summary>
    public bool Melt(Basin basin)
    {
        if (IceIn(basin) == null) return false;
        (Now[3], Now[4]) = (-1, 0);
        Keep();
        return true;
    }

    /// <summary>The bell: everything as it was at first.</summary>
    public void Reset()
    {
        _now = [.. s_start, -1, 0];
        Keep();
    }

    private void Keep()
    {
        file.Set(Key, (int[])[.. Now, adventure()]);
        Changed?.Invoke();
    }
}
