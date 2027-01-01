using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>A picture to paint on, in the colors of the dam: all scenery of the trial is drawn here, none is taken from the game.</summary>
internal sealed class Canvas
{
    public static readonly uint Ink = Rgb(24, 24, 41), Deep = Rgb(57, 49, 90), Stone = Rgb(82, 74, 123), Pale = Rgb(115, 107, 148), Light = Rgb(165, 156, 198);
    public static readonly uint FloorDark = Rgb(49, 74, 90), Floor = Rgb(74, 99, 115), FloorLight = Rgb(90, 115, 123);
    public static readonly uint Earth = Rgb(107, 74, 57), Gold = Rgb(222, 173, 57), GoldDark = Rgb(140, 90, 33), White = Rgb(248, 248, 248);

    private static readonly string[] s_slab =
    [
        "1111111111111111",
        "1222211233333321",
        "1233221323222231",
        "1222211322222223",
        "1111112222322222",
        "1223212222222322",
        "1322212322222222",
        "1222212222223222",
        "1223211222222221",
        "1222221122222211",
        "1111111111111111",
        "2112222112233211",
        "3212333212322212",
        "2212322212222212",
        "2211222211221112",
        "1111111111111111",
    ];

    private readonly uint[] _pixels;

    public Canvas(int width, int height)
    {
        (Width, Height) = (width, height);
        _pixels = new uint[width * height];
    }

    public int Width { get; }
    public int Height { get; }

    public static uint Rgb(int r, int g, int b) => 0xFF000000u | (uint)Math.Clamp(r, 0, 255) | (uint)Math.Clamp(g, 0, 255) << 8 | (uint)Math.Clamp(b, 0, 255) << 16;
    public static uint WithAlpha(uint color, int alpha) => color & 0xFFFFFF | (uint)alpha << 24;

    public static uint Mix(uint a, uint b, double part)
    {
        uint Of(int shift) => (uint)Math.Round((a >> shift & 255) + ((int)(b >> shift & 255) - (int)(a >> shift & 255)) * part) << shift;
        return Of(0) | Of(8) | Of(16) | Of(24);
    }

    public uint this[int x, int y]
    {
        get => x >= 0 && y >= 0 && x < Width && y < Height ? _pixels[y * Width + x] : 0;
        set { if (x >= 0 && y >= 0 && x < Width && y < Height) _pixels[y * Width + x] = value; }
    }

    public ModImage Picture(int frameWidth = 0, int frameHeight = 0) => new(Width, Height, _pixels, frameWidth, frameHeight);

    public void Fill(int x, int y, int width, int height, uint color)
    {
        for (int v = y; v < y + height; v++)
            for (int u = x; u < x + width; u++) this[u, v] = color;
    }

    public void Each(int x, int y, int width, int height, Func<int, int, uint, uint> color)
    {
        for (int v = y; v < y + height; v++)
            for (int u = x; u < x + width; u++) this[u, v] = color(u, v, this[u, v]);
    }

    /// <summary>A drawing in letters: each is a color of the table, a point leaves what is there.</summary>
    public void Letters(int x, int y, string[] rows, Func<char, uint> color, bool flip = false)
    {
        for (int v = 0; v < rows.Length; v++)
            for (int u = 0; u < rows[v].Length; u++)
                if (rows[v][flip ? rows[v].Length - 1 - u : u] is not ('.' or ' ') and var letter) this[x + u, y + v] = color(letter);
    }

    /// <summary>The floor of the dam: green slabs, 16 x 16.</summary>
    public void Slabs(int x, int y, int width, int height) =>
        Each(x, y, width, height, (u, v, _) => s_slab[v & 15][(u + (v >> 4 & 1) * 8) & 15] switch { '1' => FloorDark, '2' => Floor, _ => FloorLight });

    /// <summary>A wall seen from the front: courses of bricks, 8 pixels high.</summary>
    public void Bricks(int x, int y, int width, int height, uint dark, uint face, uint edge) =>
        Each(x, y, width, height, (u, v, _) =>
        {
            int row = v >> 3, inRow = v & 7, along = (u + (row & 1) * 12) % 24;
            if (inRow == 7 || along == 23) return Ink;
            if (inRow == 0 || along == 0) return edge;
            return inRow == 6 || along == 22 ? dark : face;
        });

    /// <summary>The top of a wall, seen from above.</summary>
    public void Ceiling(int x, int y, int width, int height) =>
        Each(x, y, width, height, (u, v, _) => (u & 15) == 4 && (v & 15) == 4 || (u & 15) == 12 && (v & 15) == 12 ? Stone : Pale);

    /// <summary>A beam of light stone, lit from above.</summary>
    public void Beam(int x, int y, int width, int height)
    {
        Fill(x, y, width, height, Stone);
        Fill(x, y, width, 1, Light);
        Fill(x, y + 1, width, 1, Pale);
        Fill(x, y + height - 1, width, 1, Ink);
    }

    /// <summary>A post of light stone, lit from the left.</summary>
    public void Post(int x, int y, int width, int height)
    {
        Each(x, y, width, height, (u, _, _) => ((u - x) * 8 / width) switch { 0 => Ink, 1 => Stone, 2 => Light, 3 or 4 => Pale, 5 or 6 => Stone, _ => Ink });
    }
}
