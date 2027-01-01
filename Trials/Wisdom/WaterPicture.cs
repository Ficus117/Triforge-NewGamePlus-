using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>Water and ice laid over a part of a room, under Link: to any height, pixel by pixel.</summary>
internal sealed class WaterPicture
{
    private const int Row = 8, Rows = 4, Frames = 4, FrameTime = 14;    // the pattern repeats after Rows rows

    // Behind all that stands in the room: as if it stood far behind it.
    private static readonly PictureStyle s_under = new() { Stands = true, FootY = -512 }, s_thin = new() { Stands = true, FootY = -512, Opacity = .7 };

    private readonly ModImage[,] _water = new ModImage[Rows, Row + 1], _ice = new ModImage[Rows, Row + 1];
    private readonly ModImage _foam, _rim;

    /// <summary>The frames since the game began, for what moves.</summary>
    public static int Beat { get; set; }

    public WaterPicture(int width)
    {
        for (int row = 0; row < Rows; row++)
            for (int height = 1; height <= Row; height++)
            {
                int top = row * Row;
                var water = new Canvas(width, height * Frames);
                water.Each(0, 0, width, height * Frames, (x, y, _) => WaterAt(x, top + y % height, y / height));
                _water[row, height] = water.Picture(width, height);
                var ice = new Canvas(width, height);
                ice.Each(0, 0, width, height, (x, y, _) => IceAt(x, top + y));
                _ice[row, height] = ice.Picture();
            }
        var foam = new Canvas(width, 3 * Frames);
        foam.Each(0, 0, width, 3 * Frames, (x, y, _) => FoamAt(x, y % 3, y / 3));
        _foam = foam.Picture(width, 3);
        var rim = new Canvas(width, 4);
        rim.Each(0, 0, width, 4, (x, y, _) => y switch { 0 => Canvas.White, 3 => Canvas.Rgb(123, 173, 222), _ => x % 23 == 7 ? Canvas.White : Canvas.Rgb(189, 222, 248) });
        _rim = rim.Picture();
    }

    private static uint WaterAt(int x, int y, int frame)
    {
        const double turn = Math.Tau / 32;
        double phase = Math.Tau * frame / Frames;
        double wave = Math.Sin((x + 2 * y) * turn + phase) + Math.Sin((x * 2 - y * 3) * turn - phase) + Math.Sin((x * 3 + y * 5) * turn + phase * 2) * .6;
        var color = wave > 1.55 ? Canvas.Rgb(123, 148, 206) : wave > .6 ? Canvas.Rgb(74, 90, 165) : wave > -.6 ? Canvas.Rgb(57, 66, 148) : Canvas.Rgb(41, 49, 123);
        return Canvas.WithAlpha(color, 205);
    }

    private static uint FoamAt(int x, int y, int frame)
    {
        int at = (x + frame * 3) % 16;
        if (y == 0) return at < 10 ? Canvas.White : Canvas.Rgb(165, 189, 231);
        if (y == 1) return at is > 2 and < 8 ? Canvas.Rgb(165, 189, 231) : Canvas.Rgb(90, 115, 189);
        return at is > 3 and < 7 ? Canvas.Rgb(90, 115, 189) : 0;
    }

    private static uint IceAt(int x, int y)
    {
        int line = (x + y) & 31, other = (x * 3 - y + 96) % 41;
        var color = line is 3 or 4 || line == 9 && (y & 7) < 5 ? Canvas.White : other == 0 ? Canvas.Rgb(140, 189, 231) : (y & 31) == 31 || ((x + (y >> 5) * 16) & 31) == 31 ? Canvas.Rgb(132, 181, 222) : Canvas.Rgb(173, 214, 239);
        return Canvas.WithAlpha(color, 228);
    }

    /// <summary>Water (or ice) from one line down to another, world pixels.</summary>
    public void Draw(bool ice, int x, int top, int bottom, double opacity)
    {
        var style = opacity < 1 ? s_thin : s_under;
        int frame = ice ? 0 : Beat / FrameTime % Frames;
        for (int y = top, row = 0; y < bottom; y += Row, row++)
            Game.Graphics.DrawWorld((ice ? _ice : _water)[row % Rows, Math.Min(Row, bottom - y)], frame, x, y, style);
        Game.Graphics.DrawWorld(ice ? _rim : _foam, frame, x, top, style);
    }
}
