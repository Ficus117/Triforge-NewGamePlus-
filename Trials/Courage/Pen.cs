using Triforge.Api;

namespace NewGamePlus;

/// <summary>A small drawing made pixel by pixel: the things of the sky islands that the game has no picture of.</summary>
internal sealed class Pen(int width, int height)
{
    public static readonly uint Dark = Recolor.Rgb(32, 24, 32);

    private readonly uint[] _pixels = new uint[width * height];

    public Pen Dot(double x, double y, uint color)
    {
        int px = (int)Math.Floor(x), py = (int)Math.Floor(y);
        if (px >= 0 && py >= 0 && px < width && py < height) _pixels[py * width + px] = color;
        return this;
    }

    public Pen Box(int x, int y, int w, int h, uint color)
    {
        for (int j = 0; j < h; j++)
        for (int i = 0; i < w; i++) Dot(x + i, y + j, color);
        return this;
    }

    public Pen Round(double cx, double cy, double rx, double ry, uint color)
    {
        for (int y = (int)(cy - ry); y <= cy + ry; y++)
        for (int x = (int)(cx - rx); x <= cx + rx; x++)
            if (Math.Pow((x + 0.5 - cx) / rx, 2) + Math.Pow((y + 0.5 - cy) / ry, 2) <= 1) Dot(x, y, color);
        return this;
    }

    public Pen Line(double x0, double y0, double x1, double y1, double thick, uint color)
    {
        int steps = (int)(Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)) * 2) + 1;
        for (int i = 0; i <= steps; i++)
        {
            double x = x0 + (x1 - x0) * i / steps, y = y0 + (y1 - y0) * i / steps;
            if (thick <= 1) Dot(x, y, color);
            else Round(x, y, thick / 2, thick / 2, color);
        }
        return this;
    }

    /// <summary>A filled shape with these corners.</summary>
    public Pen Shape(uint color, params (double X, double Y)[] corners)
    {
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            bool isIn = false;
            for (int i = 0, j = corners.Length - 1; i < corners.Length; j = i++)
            {
                var (a, b) = (corners[i], corners[j]);
                if (a.Y > y + 0.5 != b.Y > y + 0.5 && x + 0.5 < (b.X - a.X) * (y + 0.5 - a.Y) / (b.Y - a.Y) + a.X) isIn = !isIn;
            }
            if (isIn) Dot(x, y, color);
        }
        return this;
    }

    /// <summary>A dark line around all that is drawn so far.</summary>
    public Pen Outline(uint? color = null)
    {
        var was = (uint[])_pixels.Clone();
        bool Has(int x, int y) => x >= 0 && y >= 0 && x < width && y < height && was[y * width + x] != 0;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            if (!Has(x, y) && (Has(x - 1, y) || Has(x + 1, y) || Has(x, y - 1) || Has(x, y + 1))) _pixels[y * width + x] = color ?? Dark;
        return this;
    }

    public ModImage Done() => new(width, height, _pixels);
}
