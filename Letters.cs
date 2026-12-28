using Triforge.Api;

namespace NewGamePlus;

/// <summary>Letters the game's own texts lack: + and %.</summary>
internal static class Letters
{
    private const int Width = 8, Height = 16;
    private const byte Edge = 1, Body = 2;    // (the colors of the game's own letters)

    private static readonly string[] s_plus =
    [
        "        ", "        ", "        ", "        ", "        ",
        "   #    ", "   #    ", " #####  ", "   #    ", "   #    ",
        "        ", "        ", "        ", "        ", "        ", "        ",
    ];

    private static readonly string[] s_percent =
    [
        "        ", "        ", "        ",
        " ##   # ", " ##   # ", "     #  ", "    #   ", "    #   ", "   #    ", "  #     ", " #   ## ", " #   ## ",
        "        ", "        ", "        ", "        ",
    ];

    public static void Add()
    {
        Add('+', s_plus, 7);
        Add('%', s_percent, 8);
    }

    private static void Add(char letter, string[] rows, int width)
    {
        bool IsBody(int x, int y) => x is >= 0 and < Width && y is >= 0 and < Height && rows[y][x] == '#';
        var pixels = new byte[Width * Height];
        for (int i = 0; i < pixels.Length; i++)
        {
            int x = i % Width, y = i / Width;
            bool isEdge = Enumerable.Range(0, 9).Any(n => IsBody(x + n % 3 - 1, y + n / 3 - 1));
            pixels[i] = IsBody(x, y) ? Body : isEdge ? Edge : (byte)0;
        }
        Game.Texts.AddLetter(letter, pixels, width);
    }
}
