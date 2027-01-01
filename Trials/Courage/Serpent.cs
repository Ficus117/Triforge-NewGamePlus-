using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// Galemaw's body: a head that goes its way, and all of it that follows exactly where the head has been. Places are in the
/// room's pixels; along the body they are measured from the head, across it from its middle, to the right positive.
/// </summary>
internal sealed class Serpent
{
    public const int Length = 460;
    private const int Kept = Length + 60, Taper = 90, Ring = 7, Picture = 60;
    private static readonly ModImage s_ring = DrawRing(0), s_ringLit = DrawRing(1), s_left = DrawGlow(-1), s_right = DrawGlow(1), s_bolt = DrawBolt(), s_shadow = DrawShadow();
    private static readonly ModImage s_head = DrawHead(false, false), s_headOpen = DrawHead(true, false), s_headHurt = DrawHead(false, true);

    private readonly List<(double X, double Y)> _way = [];    // one place a pixel, the oldest first
    private double _rest;

    public double X { get; private set; }
    public double Y { get; private set; }

    /// <summary>The way it looks, in radians: 0 to the right, clockwise.</summary>
    public double Heading { get; set; }

    /// <summary>Half as wide as its back.</summary>
    public double Half { get; set; } = 24;

    /// <summary>It is there, all of it stretched out behind it.</summary>
    public void Put(double x, double y, double heading)
    {
        (X, Y, Heading, _rest) = (x, y, heading, 0);
        _way.Clear();
        for (int i = Kept; i >= 0; i--) _way.Add((x - Math.Cos(heading) * i, y - Math.Sin(heading) * i));
    }

    public void MoveTo(double x, double y, bool turns = true)
    {
        double far = Math.Sqrt((x - X) * (x - X) + (y - Y) * (y - Y));
        if (far < 0.0001) return;
        if (turns) Heading = Math.Atan2(y - Y, x - X);
        double gone = 1 - _rest;
        for (; gone <= far; gone += 1) _way.Add((X + (x - X) * gone / far, Y + (y - Y) * gone / far));
        _rest = far - (gone - 1);
        (X, Y) = (x, y);
        if (_way.Count > Kept * 2) _way.RemoveRange(0, _way.Count - Kept - 1);
    }

    /// <summary>Swims toward a place, turning no more than so much a frame. True once it is near.</summary>
    public bool SwimTo(double x, double y, double speed, double turn)
    {
        // (near the place it turns on the spot if need be, or it would circle around it for ever)
        turn = Math.Max(turn, 2 * speed / Math.Max(1, Math.Sqrt((X - x) * (X - x) + (Y - y) * (Y - y))));
        double want = Math.Atan2(y - Y, x - X) - Heading;
        want = Math.Atan2(Math.Sin(want), Math.Cos(want));
        double heading = Heading + Math.Clamp(want, -turn, turn);
        MoveTo(X + Math.Cos(heading) * speed, Y + Math.Sin(heading) * speed);
        return (X - x) * (X - x) + (Y - y) * (Y - y) < speed * speed * 9;
    }

    public (double X, double Y) At(double along)
    {
        if (along <= _rest && _rest > 0)
        {
            var (lx, ly) = _way[^1];
            return (X + (lx - X) * along / _rest, Y + (ly - Y) * along / _rest);
        }
        double back = Math.Clamp(along - _rest, 0, _way.Count - 2);
        int i = _way.Count - 1 - (int)back;
        double part = back - (int)back;
        var (a, b) = (_way[i], _way[Math.Max(0, i - 1)]);
        return (a.X + (b.X - a.X) * part, a.Y + (b.Y - a.Y) * part);
    }

    private double HeadingAt(double along)
    {
        if (along < 3) return Heading;
        var (a, b) = (At(along - 3), At(along + 3));
        return Math.Atan2(a.Y - b.Y, a.X - b.X);
    }

    /// <summary>A place on the body.</summary>
    public (double X, double Y) Place(double along, double across)
    {
        var (x, y) = At(along);
        double heading = HeadingAt(along);
        return (x - Math.Sin(heading) * across, y + Math.Cos(heading) * across);
    }

    public double HalfAt(double along) => Half * Math.Clamp((Length - along) / Taper, 0.15, 1);

    /// <summary>Where on the body a place of the room is; null: beside it.</summary>
    public (double Along, double Across)? Under(double x, double y, double spare = 0)
    {
        double best = double.MaxValue;
        int at = 0;
        for (int i = 0; i < Length; i += 3)
        {
            var (px, py) = At(i);
            double far = (px - x) * (px - x) + (py - y) * (py - y);
            if (far < best) (best, at) = (far, i);
        }
        double along = at, heading = HeadingAt(at);
        var (cx, cy) = At(at);
        along -= (x - cx) * Math.Cos(heading) + (y - cy) * Math.Sin(heading);
        if (along < -Half * 0.6 || along > Length) return null;
        along = Math.Max(0, along);
        double across = -(x - cx) * Math.Sin(heading) + (y - cy) * Math.Cos(heading);
        return Math.Sqrt(best) < HalfAt(along) + spare + 3 && Math.Abs(across) < HalfAt(along) + spare ? (along, across) : null;
    }

    /// <summary>Draws it, the tail first. <paramref name="glow"/>: the half that a bolt is about to run down; bolts: how far they are.</summary>
    public void Draw(SkyRoom room, bool isOpen, bool isHurt, int glow, IEnumerable<(double Along, int Side)> bolts, int time)
    {
        double size = Half / 24;
        // all of it lies on the ground, each piece over the one behind it, whichever is lower in the picture
        double order = 0;
        double FootY(double top) => -1000 + (order += 0.05) - top;
        void Show(ModImage picture, double along, double wide, double opacity = 1, double dx = 0, double dy = 0)
        {
            var (x, y) = At(along);
            double top = y + dy - picture.Height / 2.0;
            Game.Graphics.DrawWorld(picture, 0, room.WorldX(0) + x + dx - picture.Width / 2.0, room.WorldY(0) + top,
                new PictureStyle { Angle = HeadingAt(along) * 180 / Math.PI + 90, ScaleX = wide, ScaleY = size, Opacity = opacity, Priority = 2, FootY = FootY(top) });
        }
        for (double along = Length - 4; along > 0; along -= 26) Show(s_shadow, along, HalfAt(along) / 24, 0.35, 10, 26);
        int count = (int)((Length - 4) / (Ring * size));
        for (int i = count; i > 0; i--)
        {
            double along = i * Ring * size, wide = HalfAt(along) / 24;
            Show((i + time / 6) % 9 == 0 ? s_ringLit : s_ring, along, wide);
            if (glow != 0 && along > 20 && time % 8 < 5) Show(glow < 0 ? s_left : s_right, along, wide, 0.75);
        }
        foreach (var (along, side) in bolts)
        {
            if (along < 0 || along > Length) continue;
            var (x, y) = Place(along, side * HalfAt(along) / 2);
            double top = y - s_bolt.Height / 2.0;
            Game.Graphics.DrawWorld(s_bolt, 0, room.WorldX(0) + x - s_bolt.Width / 2.0, room.WorldY(0) + top,
                new PictureStyle { Angle = HeadingAt(along) * 180 / Math.PI + 90, FlipX = time % 6 < 3, Priority = 2, FootY = FootY(top), Scale = size });
        }
        Show(isHurt ? s_headHurt : isOpen ? s_headOpen : s_head, 0, size);
    }

    // Each looks up: to where the head is.
    private static ModImage DrawRing(int lit)
    {
        uint[] blues = [Recolor.Rgb(40, 56, 112), Recolor.Rgb(64, 96, 176), Recolor.Rgb(88, 128, 208), Recolor.Rgb(128, 168, 232)];
        if (lit > 0) blues = [Recolor.Rgb(48, 72, 136), Recolor.Rgb(88, 128, 208), Recolor.Rgb(128, 168, 232), Recolor.Rgb(184, 216, 248)];
        var pen = new Pen(Picture, 20);
        for (int x = 0; x < Picture; x++)
        for (int y = 0; y < 20; y++)
        {
            double across = Math.Abs(x + 0.5 - Picture / 2) / 24;
            if (across > 1) continue;
            double scale = y - 4 - 5 * across * across + Math.Abs((x + 60) % 12 - 6) * 0.35;    // (the scales' lower edges)
            if (scale is < 0 or > 12) continue;
            int tone = across > 0.86 ? 0 : across > 0.62 ? 1 : 2;
            if (scale > 9) tone = Math.Max(0, tone - 1);
            else if (scale < 3 && across < 0.7) tone++;
            pen.Dot(x, y, across > 0.94 ? Pen.Dark : across < 0.1 && scale < 8 ? Recolor.Rgb(232, 240, 255) : blues[tone]);
        }
        return pen.Done();
    }

    private static ModImage DrawGlow(int side)
    {
        var pen = new Pen(Picture, 20);
        for (int i = 2; i < 23; i++) pen.Box(Picture / 2 + (side > 0 ? i : -i - 1), 4, 1, 10, i % 4 == 0 ? Recolor.Rgb(255, 248, 176) : Recolor.Rgb(248, 200, 48));
        return pen.Done();
    }

    private static ModImage DrawBolt()
    {
        var pen = new Pen(26, 30);
        pen.Line(2, 15, 8, 8, 5, Recolor.Rgb(248, 152, 32)).Line(8, 8, 14, 21, 5, Recolor.Rgb(248, 152, 32)).Line(14, 21, 23, 12, 5, Recolor.Rgb(248, 152, 32))
            .Line(2, 15, 8, 8, 3, Recolor.Rgb(255, 232, 96)).Line(8, 8, 14, 21, 3, Recolor.Rgb(255, 232, 96)).Line(14, 21, 23, 12, 3, Recolor.Rgb(255, 232, 96))
            .Line(2, 15, 8, 8, 1, Recolor.Rgb(255, 255, 255)).Line(8, 8, 14, 21, 1, Recolor.Rgb(255, 255, 255)).Line(14, 21, 23, 12, 1, Recolor.Rgb(255, 255, 255));
        return pen.Done();
    }

    private static ModImage DrawShadow() => new Pen(Picture, 34).Round(Picture / 2, 17, 24, 16, Recolor.Rgb(24, 40, 88)).Done();

    private static ModImage DrawHead(bool isOpen, bool isHurt)
    {
        uint blue = Recolor.Rgb(88, 128, 208), light = Recolor.Rgb(136, 176, 240), pale = Recolor.Rgb(200, 224, 255), deep = Recolor.Rgb(48, 72, 136), horn = Recolor.Rgb(240, 224, 176), hornDeep = Recolor.Rgb(184, 152, 96),
            crest = isHurt ? Recolor.Rgb(255, 255, 255) : Recolor.Rgb(232, 56, 64), crestLight = isHurt ? Recolor.Rgb(255, 255, 255) : Recolor.Rgb(255, 160, 136), eye = Recolor.Rgb(255, 232, 80);
        const int Wide = 84, High = 92, C = Wide / 2;
        var pen = new Pen(Wide, High);
        foreach (int s in new[] { -1, 1 })
            pen.Shape(hornDeep, (C + s * 14, 54), (C + s * 38, 84), (C + s * 26, 50)).Shape(horn, (C + s * 15, 52), (C + s * 37, 82), (C + s * 22, 49))
                .Shape(deep, (C + s * 20, 44), (C + s * 38, 52), (C + s * 22, 56)).Shape(pale, (C + s * 20, 44), (C + s * 34, 50), (C + s * 21, 52));
        if (isOpen)    // the mouth, seen from above: the lower jaw reaches out, the throat between
            pen.Shape(deep, (C - 20, 30), (C - 14, 4), (C + 14, 4), (C + 20, 30)).Shape(Recolor.Rgb(120, 24, 56), (C - 15, 30), (C - 10, 8), (C + 10, 8), (C + 15, 30)).Shape(Recolor.Rgb(40, 8, 32), (C - 10, 30), (C - 6, 16), (C + 6, 16), (C + 10, 30))
                .Shape(pale, (C - 13, 10), (C - 9, 6), (C - 8, 16)).Shape(pale, (C + 13, 10), (C + 9, 6), (C + 8, 16));
        pen.Shape(blue, (C - 18, 70), (C - 25, 52), (C - 21, 32), (C - 12, isOpen ? 24 : 12), (C, isOpen ? 20 : 6), (C + 12, isOpen ? 24 : 12), (C + 21, 32), (C + 25, 52), (C + 18, 70))
            .Shape(deep, (C + 12, 70), (C + 20, 50), (C + 17, 32), (C + 21, 32), (C + 25, 52), (C + 18, 70)).Shape(deep, (C - 12, 70), (C - 20, 50), (C - 17, 32), (C - 21, 32), (C - 25, 52), (C - 18, 70))
            .Shape(light, (C - 9, 64), (C - 12, 46), (C - 8, 30), (C, isOpen ? 24 : 12), (C + 8, 30), (C + 12, 46), (C + 9, 64));
        if (!isOpen) pen.Shape(pale, (C - 5, 24), (C, 10), (C + 5, 24)).Box(C - 6, 12, 2, 3, Pen.Dark).Box(C + 4, 12, 2, 3, Pen.Dark);
        foreach (int s in new[] { -1, 1 })
            pen.Shape(Pen.Dark, (C + s * 10, 38), (C + s * 20, 32), (C + s * 21, 43), (C + s * 12, 46)).Shape(eye, (C + s * 12, 39), (C + s * 19, 35), (C + s * 19, 42), (C + s * 13, 44)).Box(C + s * 15 - (s < 0 ? 1 : 0), 37, 2, 6, Pen.Dark);
        pen.Shape(crest, (C, 42), (C + 9, 58), (C, 78), (C - 9, 58)).Shape(crestLight, (C, 46), (C + 3, 58), (C, 68), (C - 4, 57));
        return pen.Outline().Done();
    }
}
