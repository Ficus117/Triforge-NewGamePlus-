using Triforge.Api;

namespace NewGamePlus;

/// <summary>The sky far below and behind the islands: two layers of clouds, each moving with the wind and with the view at its own pace.</summary>
internal sealed class SkyBackdrop
{
    private const int Size = 256;

    private readonly ModImage _far = Make(7, 26, 15, true), _near = Make(23, 7, 24, false);
    private double _driftX, _driftY;

    /// <summary>Each frame: the clouds go the wind's way, pixels a frame.</summary>
    public void Draw(double windX, double windY)
    {
        (_driftX, _driftY) = ((_driftX + windX + 0.05) % (Size * 20), (_driftY + windY) % (Size * 20));
        int x = Game.Camera.X, y = Game.Camera.Y;
        Game.Graphics.DrawBackdropTiled(_far, 0, (int)(_driftX * 0.3 - x * 0.2), (int)(_driftY * 0.3 - y * 0.2));
        Game.Graphics.DrawBackdropTiled(_near, 0, (int)(_driftX * 0.6 - x * 0.5), (int)(_driftY * 0.6 - y * 0.5));
    }

    // Heaps of round puffs, each heap white above, tinted below, that go on past the picture's sides.
    private static ModImage Make(int seed, int heaps, int puff, bool isSky)
    {
        var random = new Random(seed);
        var pixels = new uint[Size * Size];
        if (isSky) Array.Fill(pixels, Recolor.Rgb(80, 136, 208));
        uint[] tones = isSky
            ? [Recolor.Rgb(104, 152, 216), Recolor.Rgb(120, 168, 224)]
            : [Recolor.Rgb(176, 216, 232), Recolor.Rgb(208, 208, 248), Recolor.Rgb(248, 248, 248)];
        var all = new List<(int X, int Y, int R)>();
        for (int i = 0; i < heaps; i++)
        {
            int cx = random.Next(Size), cy = random.Next(Size), wide = 2 + random.Next(4);
            for (int k = -wide; k <= wide; k++)
                all.Add((cx + k * puff * 2 / 3, cy + random.Next(-3, 4), (int)(puff * (1.05 - 0.75 * Math.Abs(k) / (wide + 0.5)) + random.Next(3))));
        }
        for (int tone = 0; tone < tones.Length; tone++)
            foreach (var (cx, cy, r) in all)
                for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                {
                    if (x * x + y * y > r * r) continue;
                    int px = (cx + x + Size * 4) % Size, py = (cy + y - tone * (r / 4) + Size * 4) % Size;
                    if (tone > 0 && y > r / 2) continue;
                    pixels[py * Size + px] = tones[tone];
                }
        return new ModImage(Size, Size, pixels);
    }
}
