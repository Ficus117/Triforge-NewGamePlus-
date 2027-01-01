using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>The things that stand in the trial's rooms, drawn for it.</summary>
internal static class Props
{
    private static readonly string[] s_lever =
    [
        "..oooooooooooo..",
        ".oLLLLLLLLLLLLo.",
        ".oLPPPPPPPPPPSo.",
        ".oooooooooooooo.",
        "...oPooooooPo...",
        "...oPo.oo.oPo...",
        "...oSo.oo.oSo...",
        "......oGGo......",
        "......oGgo......",
        "......oGgo......",
        "......oGgo......",
        "....oooGgooo....",
        "...oGGGGGGGgo...",
        "...oGggggggdo...",
        "....oooooooo....",
    ];

    private static readonly string[] s_chest =
    [
        "..oooooooooooo..",
        ".oGGGGGGGGGGGGo.",
        "oGBBBBBBBBBBBBGo",
        "oGBbbbbbbbbbbBGo",
        "oGBbbbbbbbbbbBGo",
        "oGBBBBBBBBBBBBGo",
        "oGGGGGoooGGGGGGo",
        "oooooooGGooooooo",
        "oGggggoGGogggggo",
        "oGBbbboooobbbBGo",
        "oGBbbbbbbbbbbBGo",
        "oGBbbbbbbbbbbBGo",
        "oGBBBBBBBBBBBBGo",
        "oGGGGGGGGGGGGGGo",
        ".oooooooooooooo.",
    ];

    public static uint ColorOf(char letter) => letter switch
    {
        'o' => Canvas.Ink, 'L' => Canvas.Light, 'P' => Canvas.Pale, 'S' => Canvas.Stone, 'D' => Canvas.Deep,
        'G' => Canvas.Gold, 'g' => Canvas.Rgb(181, 132, 41), 'd' => Canvas.GoldDark, 'B' => Canvas.Rgb(57, 90, 181), 'b' => Canvas.Rgb(41, 66, 140),
        'W' => Canvas.White, 'i' => Canvas.Rgb(173, 222, 248), 'c' => Canvas.Rgb(99, 165, 222), 'R' => Canvas.Rgb(214, 41, 41), 'r' => Canvas.Rgb(140, 24, 41), _ => 0,
    };

    public static void Lever(Canvas picture, int x, int y) => picture.Letters(x, y, s_lever, ColorOf);
    public static void Chest(Canvas picture, int x, int y) => picture.Letters(x, y, s_chest, ColorOf);

    private static readonly string[] s_open =
    [
        "..oooooooooooo..",
        ".oGGGGGGGGGGGGo.",
        "oGooooooooooooGo",
        "oGoDDDDDDDDDDoGo",
        "oGoDDDDDDDDDDoGo",
        "oGooooooooooooGo",
        "oGGGGGGGGGGGGGGo",
        "oooooooooooooooo",
        "oGggggggggggggGo",
        "oGBbbbbbbbbbbBGo",
        "oGBbbbbbbbbbbBGo",
        "oGBbbbbbbbbbbBGo",
        "oGBBBBBBBBBBBBGo",
        "oGGGGGGGGGGGGGGo",
        ".oooooooooooooo.",
    ];

    private static readonly string[] s_brazier =
    [
        "...oooooooooo...",
        ".ooLLLLLLLLLLoo.",
        "oLPooooooooooPLo",
        "oPoDDDDDDDDDDoPo",
        "oPoDSDDSSDDSDoPo",
        "oLPooooooooooPSo",
        ".oPPPPPPPPPPSSo.",
        ".ooSSSSSSSSSSoo.",
        "...ooSSSSSSoo...",
        ".....oPSSSo.....",
        ".....oPSSSo.....",
        "....oPPSSSSo....",
        "...oLPPSSSSSo...",
        "...oooooooooo...",
    ];

    private static readonly string[] s_crystals =
    [
        ".......oo.......",
        "......oWio......",
        "...oo.oWio.oo...",
        "..oWiooWicoWio..",
        "..oWicoWicoWio..",
        ".ooWicoWicoWioo.",
        "oWicWicWicWicico",
        "oWicWicWicWicico",
        ".oicicicicicico.",
    ];

    private static readonly string[] s_bell =
    [
        ".......oo.......",
        "......oGGo......",
        ".....ooGGoo.....",
        "....oGGggddo....",
        "...oGWGgggddo...",
        "...oGWGgggddo...",
        "...oGWGgggddo...",
        "..oGGWGggggddo..",
        "..oGGWGggggddo..",
        ".oGGGGGggggdddo.",
        "oGGGGGGgggggdddo",
        "oooooooooooooooo",
        "......oggo......",
        ".......oo.......",
    ];

    private static readonly string[] s_digits =
    [
        "111", "1.1", "1.1", "1.1", "111",
        ".1.", "11.", ".1.", ".1.", "111",
        "111", "..1", "111", "1..", "111",
        "111", "..1", "111", "..1", "111",
        "1.1", "1.1", "111", "..1", "..1",
        "111", "1..", "111", "..1", "111",
    ];

    private static readonly uint[] s_ofBasins = [Canvas.Rgb(222, 74, 57), Canvas.Rgb(82, 189, 90), Canvas.Rgb(239, 189, 66)];

    /// <summary>Each basin has a color: on its door, its gauge and the levers that fill and empty it.</summary>
    public static uint ColorOf(Basin basin) => s_ofBasins[(int)basin];

    private static ModImage Made(int width, int height, Action<Canvas> paint)
    {
        var canvas = new Canvas(width, height);
        paint(canvas);
        return canvas.Picture();
    }

    public static readonly ModImage OpenChest = Made(16, 15, canvas => canvas.Letters(0, 0, s_open, ColorOf));
    public static readonly ModImage ClosedChest = Made(16, 15, canvas => canvas.Letters(0, 0, s_chest, ColorOf));
    public static readonly ModImage Crystals = Made(16, 9, canvas => canvas.Letters(0, 0, s_crystals, ColorOf));
    private static readonly ModImage s_bars = Made(32, 32, PaintBars), s_small = Made(32, 32, canvas => PaintDoor(canvas, false)), s_big = Made(32, 32, canvas => PaintDoor(canvas, true));

    public static ModImage Shut(Lock by) => by switch { Lock.SmallKey => s_small, Lock.BigKey => s_big, _ => s_bars };

    private static void PaintBars(Canvas canvas)
    {
        for (int x = 2; x < 32; x += 8)
        {
            canvas.Fill(x, 0, 5, 32, Canvas.Ink);
            canvas.Fill(x + 1, 0, 1, 31, Canvas.Light);
            canvas.Fill(x + 2, 0, 1, 31, Canvas.Pale);
            canvas.Fill(x + 3, 0, 1, 31, Canvas.Stone);
        }
        canvas.Beam(0, 8, 32, 4);
        canvas.Beam(0, 22, 32, 4);
    }

    private static void PaintDoor(Canvas canvas, bool big)
    {
        canvas.Fill(0, 0, 32, 32, Canvas.Ink);
        canvas.Each(2, 1, 28, 30, (x, _, _) => x is 15 or 16 ? Canvas.Ink : (x & 7) == 1 ? Canvas.Pale : (x & 7) == 0 ? Canvas.Deep : Canvas.Stone);
        canvas.Beam(2, 5, 28, 4);
        canvas.Beam(2, 23, 28, 4);
        uint metal = big ? Canvas.Gold : Canvas.Light, dark = big ? Canvas.GoldDark : Canvas.Pale;
        int size = big ? 7 : 5;
        canvas.Each(16 - size, 15 - size, size * 2, size * 2, (x, y, old) =>
        {
            double from = Math.Sqrt((x - 15.5) * (x - 15.5) + (y - 14.5) * (y - 14.5));
            return from > size ? old : from > size - 1.2 ? Canvas.Ink : x + y < 30 ? metal : dark;
        });
        canvas.Fill(15, 12, 2, 3, Canvas.Ink);
        canvas.Fill(14, 13, 4, 1, Canvas.Ink);
        canvas.Fill(15, 15, 2, 3, Canvas.Ink);
    }

    public static void Brazier(Canvas picture, int x, int y) => picture.Letters(x, y, s_brazier, ColorOf);
    public static void Bell(Canvas picture, int x, int y)
    {
        picture.Post(x - 4, y - 6, 4, 26);
        picture.Post(x + 16, y - 6, 4, 26);
        picture.Beam(x - 6, y - 9, 28, 5);
        picture.Letters(x, y - 4, s_bell, ColorOf);
    }

    /// <summary>A small figure cut into the stone.</summary>
    public static void Number(Canvas picture, int x, int y, int number)
    {
        for (int v = 0; v < 5; v++)
            for (int u = 0; u < 3; u++)
                if (s_digits[number * 5 + v][u] == '1')
                {
                    picture[x + u + 1, y + v + 1] = Canvas.Ink;
                    picture[x + u, y + v] = Canvas.Light;
                }
    }

    /// <summary>A plaque: from the basin of the one color into that of the other.</summary>
    public static void Plaque(Canvas picture, int x, int y, uint from, uint into)
    {
        picture.Fill(x, y, 26, 9, Canvas.Ink);
        picture.Fill(x + 1, y + 1, 24, 7, Canvas.Deep);
        Gem(picture, x + 2, y + 2, from);
        Gem(picture, x + 19, y + 2, into);
        picture.Fill(x + 9, y + 4, 6, 1, Canvas.White);
        picture.Fill(x + 14, y + 3, 1, 3, Canvas.White);
        picture.Fill(x + 15, y + 4, 2, 1, Canvas.White);
    }

    public static void Gem(Canvas picture, int x, int y, uint color)
    {
        picture.Fill(x + 1, y, 3, 5, color);
        picture.Fill(x, y + 1, 5, 3, color);
        picture[x + 1, y + 1] = Canvas.White;
        picture[x + 3, y + 3] = picture[x + 2, y + 4] = Canvas.Mix(color, Canvas.Ink, .4);
    }

    /// <summary>A glass that shows a basin's water.</summary>
    /// <param name="unit">How many pixels high a unit of water is.</param>
    public static ModImage Gauge(Basin basin, int level, int? ice, int width, int unit)
    {
        int cap = Waters.CapOf(basin), height = cap * unit + 4;
        return Made(width, height, canvas =>
        {
            canvas.Fill(0, 0, width, height, Canvas.Ink);
            canvas.Fill(1, 1, width - 2, height - 2, ColorOf(basin));
            canvas.Fill(2, 2, width - 4, height - 4, Canvas.Rgb(20, 20, 36));
            for (int i = 0; i < cap; i++)
            {
                int top = height - 2 - (i + 1) * unit;
                if (i < level) canvas.Each(2, top, width - 4, unit, (_, y, _) => y == top ? Canvas.Rgb(165, 206, 248) : Canvas.Rgb(66, 107, 222));
                else canvas.Fill(2, top, 2, 1, Canvas.Stone);
            }
            if (ice is { } at) canvas.Each(1, height - 3 - at * unit, width - 2, Math.Max(2, unit / 3), (_, _, _) => Canvas.White);
        });
    }

    private static readonly string[] s_sluice =
    [
        "................",
        "................",
        "................",
        "................",
        "..oooooooooooo..",
        ".oLLLLLLLLLLLLo.",
        "oLPoooooooooPPSo",
        "oPPoDDDDDDDoPPSo",
        "oPPPoooooooPPPSo",
        "oPPPPPPPPPPPPSSo",
        "oSSSSSSSSSSSSSSo",
        "oSDDSSSDDSSSDDSo",
        "oSDDSSSDDSSSDDSo",
        "oSSSSSSSSSSSSSSo",
        ".oooooooooooooo.",
    ];

    private static readonly string[] s_handle =
    [
        ".oo.............",
        "oGGo............",
        "oGgdo...........",
        ".oogdo..........",
        "...oLPo.........",
        "....oLPo........",
        ".....oLPo.......",
        "......oPPo......",
        ".......ooo......",
    ];

    /// <summary>The lever of a sluice, standing on the floor. Its handle is drawn apart: to the left, to the right.</summary>
    public static void Sluice(Canvas picture, int x, int y) => picture.Letters(x, y, s_sluice, ColorOf);

    public static readonly ModImage Handle = ModImage.Strip(Made(16, 9, canvas => canvas.Letters(0, 0, s_handle, ColorOf)), Made(16, 9, canvas => canvas.Letters(0, 0, s_handle, ColorOf, flip: true)));

    /// <summary>A tile that speaks when Link stands on it.</summary>
    public static void Star(Canvas picture, int x, int y)
    {
        picture.Fill(x, y, 16, 16, Canvas.Ink);
        picture.Fill(x + 1, y + 1, 14, 14, Canvas.Stone);
        picture.Each(x + 1, y + 1, 14, 14, (u, v, old) =>
        {
            double dx = u - x - 7.5, dy = v - y - 7.5, from = Math.Sqrt(dx * dx + dy * dy), ray = 4.2 + 2.2 * Math.Cos(5 * (Math.Atan2(dy, dx) + Math.PI / 2));
            return from < ray - 1.5 ? Canvas.White : from < ray ? Canvas.Rgb(140, 181, 239) : from > 8.5 ? Canvas.Deep : old;
        });
    }

    /// <summary>A stone post, 16 wide and 32 high.</summary>
    public static void Pillar(Canvas picture, int x, int y)
    {
        picture.Post(x, y + 8, 16, 22);
        picture.Beam(x - 1, y + 26, 18, 6);
        picture.Fill(x, y, 16, 10, Canvas.Ink);
        picture.Fill(x + 1, y + 1, 14, 8, Canvas.Pale);
        picture.Fill(x + 1, y + 1, 14, 1, Canvas.Light);
        picture.Fill(x + 4, y + 3, 8, 4, Canvas.Stone);
    }

    /// <summary>The seal in the floor: asleep, awake, open over its stairs.</summary>
    public static readonly ModImage Seal = ModImage.Strip(Made(48, 48, canvas => PaintSeal(canvas, 0)), Made(48, 48, canvas => PaintSeal(canvas, 1)), Made(48, 48, canvas => PaintSeal(canvas, 2)));

    private static void PaintSeal(Canvas canvas, int state)
    {
        canvas.Each(0, 0, 48, 48, (x, y, _) =>
        {
            double dx = x - 23.5, dy = y - 23.5, from = Math.Sqrt(dx * dx + dy * dy);
            if (from > 23.5) return 0;
            if (from > 22 || from is > 17 and < 18) return Canvas.Ink;
            if (from > 18) return state == 0 ? Canvas.Stone : Canvas.Rgb(90, 148, 231);
            if (state == 2) return Math.Abs(dx) > 12 || Math.Abs(dy) > 12 ? Canvas.Deep : y % 6 == 0 ? Canvas.Ink : Canvas.Mix(Canvas.Pale, Canvas.Ink, Math.Min(.95, (y - 11) / 26.0));
            return dx + dy < -12 ? Canvas.Pale : Canvas.Stone;
        });
        if (state == 2) return;
        // three drops, one for each basin
        for (int i = 0; i < 3; i++)
        {
            double turn = -Math.PI / 2 + (i - 1) * Math.Tau / 3;
            int x = (int)Math.Round(23.5 + 9.5 * Math.Cos(turn)), y = (int)Math.Round(23.5 + 9.5 * Math.Sin(turn));
            uint color = state == 0 ? Canvas.Deep : s_ofBasins[i];
            canvas.Each(x - 5, y - 6, 11, 12, (u, v, old) =>
            {
                double dx = u - x, dy = v - y - 1, wide = dy > 0 ? 4 : 4 + dy * .62;
                return dx * dx + Math.Max(0, dy) * Math.Max(0, dy) <= wide * wide && wide > 0 ? dx * dx + Math.Max(0, dy) * Math.Max(0, dy) > (wide - 1.2) * (wide - 1.2) ? Canvas.Ink : color : old;
            });
        }
    }

    private static readonly string[] s_pot =
    [
        "...oooooooooo...",
        "..oLLLLLLLLPPo..",
        "..oLooooooooPo..",
        "..oPooooooooSo..",
        "...oPPPPPPSSo...",
        "..oLPPPPPPPSSo..",
        ".oLLPPPPPPPPSSo.",
        ".oLPPPPPPPPPSSo.",
        ".oggggggggggddo.",
        ".odgdgdgdgdgddo.",
        ".oggggggggggddo.",
        ".oPPPPPPPPPSSSo.",
        "..oPPPPPPPSSSo..",
        "..oPPPPPPSSSSo..",
        "...oSSSSSSSSo...",
        "....oooooooo....",
    ];

    /// <summary>A pot that Link can lift; it is back when he comes again.</summary>
    public static void Pot(RoomId room, int x, int y, RoomSecretKind holds)
    {
        var floor = new Canvas(16, 16);
        floor.Slabs(0, 0, 16, 16);
        var pot = new Canvas(16, 16);
        pot.Slabs(0, 0, 16, 16);
        pot.Letters(0, 0, s_pot, ColorOf);
        var patch = TilePatch.OfPicture(pot.Picture(), TileBehavior.Solid);
        patch.SetLoose(0, 0, LooseKind.Pot, TilePatch.OfPicture(floor.Picture()));
        patch.Hide(0, 0, holds);
        Game.World.Tiles.SetPatchInRoom(room, x, y, patch);
    }

    public static void Shelf(Canvas picture, int x, int y)
    {
        picture.Fill(x, y, 32, 32, Canvas.Ink);
        picture.Fill(x + 1, y + 1, 30, 30, Canvas.Earth);
        uint[] backs = [Canvas.Rgb(156, 49, 57), Canvas.Rgb(57, 99, 165), Canvas.Rgb(74, 132, 82), Canvas.Gold, Canvas.Light];
        for (int row = 0; row < 2; row++)
        {
            int top = y + 3 + row * 14;
            picture.Fill(x + 3, top, 26, 12, Canvas.Rgb(41, 27, 30));
            for (int i = 0, at = x + 3; at < x + 27; i++)
            {
                int wide = 2 + (i * 7 + row * 3 + x) % 3, high = 8 + (i * 5 + row) % 4;
                if ((i + row * 2 + x / 8) % 6 != 5) picture.Each(at, top + 12 - high, wide, high, (u, _, _) => u == at + wide - 1 ? Canvas.Ink : backs[(i * 3 + row + x / 8) % backs.Length]);
                at += wide;
            }
        }
    }

    public static void Lectern(Canvas picture, int x, int y)
    {
        picture.Post(x + 5, y + 8, 6, 8);
        picture.Fill(x, y, 16, 10, Canvas.Ink);
        picture.Fill(x + 1, y + 1, 14, 8, Canvas.Rgb(231, 222, 189));
        picture.Fill(x + 8, y + 1, 1, 8, Canvas.Earth);
        for (int line = 0; line < 3; line++)
        {
            picture.Fill(x + 2, y + 2 + line * 2, 5, 1, Canvas.Pale);
            picture.Fill(x + 10, y + 2 + line * 2, 4, 1, Canvas.Pale);
        }
    }

    public static readonly ModImage BigChest = ModImage.Strip(Made(32, 24, canvas => PaintBigChest(canvas, false)), Made(32, 24, canvas => PaintBigChest(canvas, true)));

    private static void PaintBigChest(Canvas canvas, bool open)
    {
        canvas.Fill(0, 0, 32, 24, Canvas.Ink);
        canvas.Fill(1, 1, 30, 22, Canvas.Gold);
        canvas.Fill(3, 3, 26, 7, open ? Canvas.Ink : Canvas.Rgb(165, 49, 49));
        canvas.Fill(3, 13, 26, 8, Canvas.Rgb(165, 49, 49));
        canvas.Fill(3, 19, 26, 2, Canvas.Rgb(115, 24, 41));
        canvas.Fill(1, 10, 30, 1, Canvas.Ink);
        canvas.Fill(1, 22, 30, 1, Canvas.GoldDark);
        foreach (int x in (int[])[8, 21]) canvas.Fill(x, 1, 3, 22, Canvas.Gold);
        if (open) return;
        canvas.Fill(13, 7, 6, 8, Canvas.Ink);
        canvas.Fill(14, 8, 4, 6, Canvas.Light);
        canvas.Fill(15, 10, 2, 3, Canvas.Ink);
    }

    /// <summary>The Tide Pearl, 16 x 16.</summary>
    public static readonly ModImage Pearl = Made(16, 16, canvas => canvas.Each(0, 0, 16, 16, (x, y, _) =>
    {
        double dx = x - 7.5, dy = y - 7.5, from = Math.Sqrt(dx * dx + dy * dy), light = Math.Sqrt((x - 5) * (x - 5) + (y - 5) * (y - 5));
        return from > 7.2 ? 0 : from > 6.2 ? Canvas.Ink : light < 1.6 ? Canvas.White : light < 5 ? Canvas.Rgb(165, 231, 239) : light < 8 ? Canvas.Rgb(82, 165, 222) : Canvas.Rgb(49, 90, 173);
    }));

    /// <summary>Stone that stands out of the water, for Link to stand on.</summary>
    public static readonly ModImage Island = Made(48, 40, PaintIsland), WideIsland = Made(64, 48, PaintIsland);

    private static void PaintIsland(Canvas canvas)
    {
        canvas.Slabs(0, 0, canvas.Width, canvas.Height - 8);
        canvas.Bricks(0, canvas.Height - 8, canvas.Width, 8, Canvas.Ink, Canvas.Deep, Canvas.Stone);
        canvas.Beam(0, canvas.Height - 10, canvas.Width, 4);
        canvas.Each(0, 0, canvas.Width, canvas.Height - 9, (x, y, old) => x is 0 or 1 || y is 0 or 1 || x >= canvas.Width - 2 ? x == 0 || y == 0 || x == canvas.Width - 1 ? Canvas.Ink : Canvas.Pale : old);
    }

    /// <summary>Around a lever that something pulls from afar.</summary>
    public static readonly ModImage Glow = Made(24, 24, canvas => canvas.Each(0, 0, 24, 24, (x, y, _) =>
    {
        double from = Math.Sqrt((x - 11.5) * (x - 11.5) + (y - 11.5) * (y - 11.5));
        return from > 12 ? 0 : Canvas.WithAlpha(Canvas.Rgb(198, 99, 255), (int)(210 * (1 - from / 13)));
    }));

    /// <summary>A burst, three steps, 32 x 32.</summary>
    public static readonly ModImage Blast = ModImage.Strip(Made(32, 32, canvas => PaintBlast(canvas, 7)), Made(32, 32, canvas => PaintBlast(canvas, 12)), Made(32, 32, canvas => PaintBlast(canvas, 15)));

    private static void PaintBlast(Canvas canvas, int size) => canvas.Each(0, 0, 32, 32, (x, y, _) =>
    {
        double dx = x - 15.5, dy = y - 15.5, edge = size + Math.Sin(Math.Atan2(dy, dx) * 7) * 1.5, from = Math.Sqrt(dx * dx + dy * dy);
        if (from > edge || size == 15 && from < 9) return 0;
        return from > edge - 2 ? Canvas.Rgb(206, 66, 41) : from > edge - 5 ? Canvas.Rgb(255, 173, 57) : Canvas.Rgb(255, 247, 198);
    });

    /// <summary>The same light along the edges of the pools it joins.</summary>
    public static readonly ModImage Line = Made(56, 3, PaintLine), WideLine = Made(64, 3, PaintLine);

    private static void PaintLine(Canvas canvas) => canvas.Each(0, 0, canvas.Width, 3, (_, y, _) => y == 1 ? Canvas.Rgb(239, 181, 255) : Canvas.Rgb(165, 66, 231));
}
