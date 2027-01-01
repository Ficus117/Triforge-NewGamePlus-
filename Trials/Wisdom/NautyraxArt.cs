using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>Nautyrax as it is painted: a great nautilus, its shell a spiral that closes on itself.</summary>
internal static class NautyraxArt
{
    public const int Width = 72, Height = 56, Shut = 48, Turns = 8;
    private const double Grows = .138, InnerWhorl = .42, Radius = 23;    // (each turn of the shell is so much smaller than the one around it)

    private static readonly uint s_line = Canvas.Rgb(49, 24, 33), s_cream = Canvas.Rgb(247, 231, 198), s_sand = Canvas.Rgb(214, 181, 140), s_shade = Canvas.Rgb(156, 115, 99),
        s_rust = Canvas.Rgb(181, 66, 41), s_rustDark = Canvas.Rgb(115, 33, 41), s_flesh = Canvas.Rgb(239, 148, 156), s_fleshLight = Canvas.Rgb(255, 198, 189), s_fleshDark = Canvas.Rgb(165, 74, 107);

    /// <summary>In the water: the shell, the eye and the arms over it, two beats.</summary>
    public static readonly ModImage Swims = Strip(Width, Height, 2, (canvas, frame) =>
    {
        PaintArms(canvas, 46, 38, frame, lively: true);
        PaintShell(canvas, 29, 26, .35);
        PaintEye(canvas, 47, 31, isOpen: true);
        PaintSurface(canvas, 42, frame);
    });

    /// <summary>Taking aim: the eye glows.</summary>
    public static readonly ModImage Aims = Strip(Width, Height, 2, (canvas, frame) =>
    {
        PaintArms(canvas, 46, 38, frame, lively: false);
        PaintShell(canvas, 29, 26, .35);
        PaintEye(canvas, 47, 31, isOpen: true, glows: frame == 0);
        PaintSurface(canvas, 42, frame);
    });

    /// <summary>On dry ground: it has fallen on its side and the soft body lies open, two beats.</summary>
    public static readonly ModImage Lies = Strip(Width, Height, 2, (canvas, frame) =>
    {
        PaintArms(canvas, 46, 44, frame, lively: true, lies: true);
        PaintShell(canvas, 27, 30, .1);
        PaintBody(canvas, 50, 42, frame);
        PaintEye(canvas, 51, 38, isOpen: frame == 0);
    });

    /// <summary>Drawn into the shell, by eighths of a turn.</summary>
    public static readonly ModImage Shell = Strip(Shut, Shut, Turns, (canvas, turn) => PaintShell(canvas, 24, 24, .35 + turn * Math.Tau / Turns));

    public static readonly ModImage Ink = Strip(12, 12, 2, (canvas, frame) => canvas.Each(0, 0, 12, 12, (x, y, _) =>
    {
        double dx = x - 5.5, dy = y - 5.5, edge = 5.3 - .8 * Math.Sin(3 * Math.Atan2(dy, dx) + frame * Math.PI), from = Math.Sqrt(dx * dx + dy * dy);
        return from > edge ? 0 : from > edge - 1.3 ? Canvas.Rgb(107, 66, 165) : x + y < 8 ? Canvas.Rgb(74, 49, 123) : Canvas.Rgb(24, 16, 49);
    }));

    /// <summary>Ink in the eyes: laid over the picture around Link.</summary>
    public static readonly ModImage Blot = Strip(128, 112, 1, (canvas, _) => canvas.Each(0, 0, 128, 112, (x, y, _) =>
    {
        double dx = (x - 63.5) / 62, dy = (y - 55.5) / 54, turn = Math.Atan2(dy, dx);
        double edge = .8 + .1 * Math.Sin(turn * 5) + .08 * Math.Sin(turn * 9 + 1), from = Math.Sqrt(dx * dx + dy * dy);
        return from > edge ? 0 : Canvas.WithAlpha(Canvas.Rgb(16, 8, 33), from > edge - .08 ? 150 : 250);
    }));

    private static ModImage Strip(int width, int height, int frames, Action<Canvas, int> paint)
    {
        var all = new Canvas(width, height * frames);
        for (int i = 0; i < frames; i++)
        {
            var one = new Canvas(width, height);
            paint(one, i);
            int top = i * height;
            all.Each(0, top, width, height, (x, y, _) => one[x, y - top]);
        }
        return all.Picture(width, height);
    }

    // The shell's edge comes nearer to its middle all the way around; what is inside the last turn is the same, smaller.
    private static void PaintShell(Canvas canvas, int cx, int cy, double mouth) => canvas.Each(0, 0, canvas.Width, canvas.Height, (x, y, old) =>
    {
        double dx = x - cx, dy = y - cy, from = Math.Sqrt(dx * dx + dy * dy);
        double turn = (mouth - Math.Atan2(dy, dx) + Math.Tau * 2) % Math.Tau, edge = Radius * Math.Exp(-Grows * turn);
        if (from > edge) return old;
        if (from > edge - 1.3) return s_line;
        double part = from / edge;
        for (int whorl = 0; whorl < 2 && part < InnerWhorl; whorl++)
        {
            part /= InnerWhorl;
            if (part > .9) return s_line;
        }
        if (part is > InnerWhorl and < InnerWhorl + .05) return s_shade;
        double light = -(dx + dy * 1.3) / (Radius * 1.6) + .9 - Math.Abs(part - .72) * 1.2;
        bool isStripe = turn > .9 && Math.Sin(turn * 7 + part * 2.4) > .1 + (part < .62 ? .6 : 0);
        return isStripe ? light > .75 ? s_rust : s_rustDark : light > .95 ? s_cream : light > .45 ? s_sand : s_shade;
    });

    private static void PaintArms(Canvas canvas, int x, int y, int frame, bool lively, bool lies = false)
    {
        for (int arm = 0; arm < 6; arm++)
        {
            double angle = lies ? -.45 + arm * .28 : -.75 + arm * .36, sway = (arm + frame & 1) == 0 ? 1 : -1;
            for (double along = 0; along < (lies ? 21 : 18); along += .5)
            {
                double bend = lively ? sway * Math.Sin(along * .28) * 2.4 : sway * .6, thick = 2.6 - along * .09;
                int u = (int)Math.Round(x + Math.Cos(angle) * along - Math.Sin(angle) * bend), v = (int)Math.Round(y + Math.Sin(angle) * along * .8 + Math.Cos(angle) * bend);
                canvas.Each(u - 2, v - 2, 5, 5, (a, b, old) =>
                {
                    double d = Math.Sqrt((a - u) * (a - u) + (b - v) * (b - v));
                    return d > thick ? old : d > thick - 1 && old != s_flesh && old != s_fleshLight ? s_fleshDark : b < v ? s_fleshLight : s_flesh;
                });
            }
        }
    }

    private static void PaintBody(Canvas canvas, int x, int y, int beat) => canvas.Each(x - 12, y - 11, 24, 22, (u, v, old) =>
    {
        double dx = (u - x) / (11.0 + beat), dy = (v - y) / 9.5, from = dx * dx + dy * dy;
        return from > 1 ? old : from > .82 ? s_fleshDark : dx + dy * 1.4 < -.5 ? s_fleshLight : s_flesh;
    });

    private static void PaintEye(Canvas canvas, int x, int y, bool isOpen, bool glows = false) => canvas.Each(x - 6, y - 6, 13, 13, (u, v, old) =>
    {
        double dx = u - x, dy = v - y, from = Math.Sqrt(dx * dx + dy * dy);
        if (from > 5.6) return old;
        if (from > 4.6) return s_line;
        if (!isOpen) return Math.Abs(dy) < 1 ? s_line : s_flesh;
        return Math.Abs(dx - 1) < 1.1 && Math.Abs(dy) < 3.2 ? s_line : glows ? Canvas.Rgb(255, 90, 66) : Canvas.Rgb(255, 222, 74);
    });

    // What is under the water's surface is hardly seen; foam runs along it.
    private static void PaintSurface(Canvas canvas, int line, int frame)
    {
        canvas.Each(0, line - 6, canvas.Width, canvas.Height - line + 6, (x, y, old) =>
        {
            double side = (x - canvas.Width / 2.0) / (canvas.Width / 2.0), surface = line - 1 + 6 * Math.Sqrt(Math.Max(0, 1 - side * side)) - 3;
            if (y < surface) return old;
            if (old == 0) return 0;
            return y < surface + 2 ? (x + frame * 4) % 9 < 6 ? Canvas.White : Canvas.Rgb(165, 189, 231) : Canvas.WithAlpha(Canvas.Mix(old, Canvas.Rgb(57, 66, 148), .7), y < surface + 9 ? 190 : 90);
        });
    }
}
