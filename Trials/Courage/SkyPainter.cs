using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// Draws the islands of a room from its map of letters. The ground, the cliffs and the rocks are cut from the player's own game
/// (Death Mountain); their edges, the bridges, the clouds' floor and the sky behind are drawn here.
/// </summary>
internal sealed class SkyPainter
{
    public const int Size = 512, Cell = 16;
    private const int Cliff = 30, Rim = 3, Corner = 7;

    // Death Mountain's own tiles (16 x 16, by their place in the area): grass, grass with a tuft, the cliff's three rows, the boulder's
    // four quarters. And the floor of the Tower of Hera's top, for the stone courts.
    private static readonly (int X, int Y) s_grass = (18, 8), s_tuft = (37, 12), s_cliff = (10, 10), s_boulder = (8, 6);

    private static uint[] s_area;
    private static int s_areaWidth;

    private static uint Area(int tileX, int tileY, int x, int y) => s_area[(tileY * Cell + y) * s_areaWidth + tileX * Cell + x];

    private static void Read()
    {
        if (s_area != null) return;
        var area = Game.Graphics.AreaPicture(AreaId.DeathMountainWest, 0, 0, 40, 16);
        (s_area, s_areaWidth) = (area.GetPixels(), area.Width);
    }

    private readonly SkyMap _map;
    private readonly uint[] _pixels = new uint[Size * Size];
    private readonly bool[] _isTop = new bool[Size * Size];

    private SkyPainter(SkyMap map) => _map = map;

    public static ModImage Paint(SkyMap map)
    {
        Read();
        var painter = new SkyPainter(map);
        painter.Shape();
        painter.Tops();
        painter.Cliffs();
        painter.Boulders();
        return new ModImage(Size, Size, painter._pixels);
    }

    // Always the same for the same place: the picture is made again at each start.
    private static int Chance(int x, int y, int of)
    {
        uint h = (uint)(x * 374761393 + y * 668265263);
        h = (h ^ h >> 13) * 1274126177;
        return (int)((h ^ h >> 16) % (uint)of);
    }

    private bool IsLand(int cellX, int cellY) => _map.IsLand(cellX, cellY);

    // The ground's outline: the cells with their free corners rounded and their free sides a little uneven.
    private void Shape()
    {
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            int cx = x / Cell, cy = y / Cell, px = x % Cell, py = y % Cell;
            if (!IsLand(cx, cy)) continue;
            if (_map.IsBridge(cx, cy)) { _isTop[y * Size + x] = true; continue; }
            int sx = px < Cell / 2 ? -1 : 1, sy = py < Cell / 2 ? -1 : 1;
            int toX = sx < 0 ? px : Cell - 1 - px, toY = sy < 0 ? py : Cell - 1 - py;
            bool freeX = !IsLand(cx + sx, cy), freeY = !IsLand(cx, cy + sy);
            if (freeX && toX < Chance(x / 64 * 7 + sx, y / 5, 3)) continue;
            if (freeY && toY < Chance(x / 5, y / 64 * 7 + sy, 3)) continue;
            if (freeX && freeY && toX < Corner && toY < Corner && Math.Pow(Corner - toX, 2) + Math.Pow(Corner - toY, 2) > Corner * Corner) continue;
            _isTop[y * Size + x] = true;
        }
    }

    private bool IsTop(int x, int y)
    {
        // (past the room's side the ground goes on, where a way leads there)
        if (x < 0 || x >= Size || y < 0 || y >= Size)
            return IsLand(Math.Clamp(x, 0, Size - 1) / Cell, Math.Clamp(y, 0, Size - 1) / Cell);
        return _isTop[y * Size + x];
    }

    private void Tops()
    {
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            if (!_isTop[y * Size + x]) continue;
            int cx = x / Cell, cy = y / Cell, px = x % Cell, py = y % Cell;
            char kind = _map.Kind(cx, cy);
            _pixels[y * Size + x] = kind switch
            {
                SkyMap.Across => Plank(px, py, x, true),
                SkyMap.Down => Plank(py, px, y, false),
                SkyMap.Cloud => CloudFloor(x, y),
                SkyMap.Stone => Stone(x, y),
                _ => Grass(cx, cy, px, py),
            };
            if (kind is SkyMap.Across or SkyMap.Down) continue;
            int edge = ToEdge(x, y);
            if (edge <= Rim + 2) _pixels[y * Size + x] = Edge(kind, edge, _pixels[y * Size + x], x, y);
        }
    }

    private int ToEdge(int x, int y)
    {
        for (int far = 1; far <= Rim + 2; far++)
            if (!IsTop(x - far, y) || !IsTop(x + far, y) || !IsTop(x, y - far) || !IsTop(x, y + far)) return far;
        return Rim + 3;
    }

    private static uint Edge(char kind, int edge, uint color, int x, int y)
    {
        if (kind == SkyMap.Cloud) return edge == 1 ? Recolor.Rgb(168, 176, 232) : edge <= 3 ? Recolor.Rgb(208, 208, 248) : color;
        if (edge == 1) return Recolor.Rgb(40, 24, 16);
        if (edge <= Rim) return kind == SkyMap.Stone ? Recolor.Rgb(184, 168, 112) : Chance(x / 2, y / 2, 4) == 0 ? Recolor.Rgb(112, 72, 40) : Recolor.Rgb(144, 104, 56);
        return Recolor.Rgb(Recolor.Red(color) * 3 / 4, Recolor.Green(color) * 3 / 4, Recolor.Blue(color) * 3 / 4);
    }

    private static uint Grass(int cx, int cy, int px, int py)
    {
        var tile = Chance(cx, cy, 11) == 0 ? s_tuft : s_grass;
        return Area(tile.X, tile.Y, px, py);
    }

    // Flagstones, two cells wide, each row moved by half a stone.
    private static uint Stone(int x, int y)
    {
        int row = y / 16, sx = (x + row % 2 * 16) % 32, sy = y % 16, shade = Chance((x + row % 2 * 16) / 32, row, 3) * 6;
        if (sx == 0 || sy == 0) return Recolor.Rgb(96, 88, 72);
        if (sx == 1 || sy == 1) return Recolor.Rgb(200, 192, 152);
        if (sx == 31 || sy == 15) return Recolor.Rgb(136, 128, 96);
        return Chance(x / 2, y / 2, 23) == 0 ? Recolor.Rgb(144, 136, 104) : Recolor.Rgb(168 - shade, 160 - shade, 120 - shade);
    }

    private static uint CloudFloor(int x, int y)
    {
        double wave = Math.Sin(x * 0.049 + Math.Sin(y * 0.098) * 1.4) + Math.Sin(y * 0.123 + Math.Sin(x * 0.0736) * 1.7);
        return wave > 0.9 ? Recolor.Rgb(248, 248, 248) : wave > -0.5 ? Recolor.Rgb(232, 232, 248) : Recolor.Rgb(216, 216, 248);
    }

    // along: the way the bridge goes; the ropes at its sides.
    private uint Plank(int along, int side, int place, bool isAcross)
    {
        int at = place % 8;
        if (at == 7) return 0;    // (the sky between two planks)
        bool dark = at == 6, light = at == 0;
        int grain = Chance(place / 8, side / 3, 5);
        var wood = dark ? (64, 40, 24) : light ? (176, 120, 72) : grain == 0 ? (120, 80, 48) : (144, 96, 56);
        return Recolor.Rgb(wood.Item1, wood.Item2, wood.Item3);
    }

    // Under the ground's lower edge hangs the cliff, longer in the middle of an island than at its ends, ragged below.
    private void Cliffs()
    {
        for (int x = 0; x < Size; x++)
        {
            int ends = 0;
            for (int y = 1; y < Size; y++)
            {
                if (_isTop[y * Size + x] || !_isTop[(y - 1) * Size + x]) continue;
                char kind = _map.Kind(x / Cell, (y - 1) / Cell);
                if (kind is SkyMap.Across or SkyMap.Down)
                {
                    for (int d = 0; d < 3 && y + d < Size; d++) Under(x, y + d, Recolor.Rgb(56, 36, 24));
                    continue;
                }
                ends = ToEnd(x, y - 1);
                int depth = Math.Min(Cliff, 9 + ends) - Chance(x / 3, y, 5);
                for (int d = 0; d < depth && y + d < Size; d++) Under(x, y + d, CliffAt(kind, x, d, depth));
            }
        }
    }

    private void Under(int x, int y, uint color)
    {
        if (!_isTop[y * Size + x]) _pixels[y * Size + x] = color;
    }

    private int ToEnd(int x, int y)
    {
        for (int far = 1; far < Cliff; far++)
            if (!IsTop(x - far, y) || !IsTop(x + far, y)) return far;
        return Cliff;
    }

    private static uint CliffAt(char kind, int x, int d, int depth)
    {
        if (kind == SkyMap.Cloud)
            return d > depth - 4 ? Recolor.Rgb(152, 160, 224) : d > depth / 2 ? Recolor.Rgb(184, 192, 240) : Recolor.Rgb(208, 208, 248);
        if (d >= depth - 2) return Recolor.Rgb(32, 20, 16);
        return Area(s_cliff.X, s_cliff.Y + d / Cell, x % Cell, d % Cell);
    }

    // Without the grass around the rock in the game's picture, or it would lie over the island's rim as a square.
    private void Boulders()
    {
        const int Size2 = 2 * Cell;
        var grass = new HashSet<uint>();
        for (int y = 0; y < Cell; y++)
        for (int x = 0; x < Cell; x++) grass.Add(Area(s_grass.X, s_grass.Y, x, y));
        uint At(int x, int y) => Area(s_boulder.X + x / Cell, s_boulder.Y + y / Cell, x % Cell, y % Cell);
        var isAround = new bool[Size2, Size2];
        var open = new Stack<(int X, int Y)>();
        for (int i = 0; i < Size2; i++)
            foreach (var place in new[] { (i, 0), (i, Size2 - 1), (0, i), (Size2 - 1, i) }) open.Push(place);
        while (open.TryPop(out var at))
        {
            if (at.X < 0 || at.Y < 0 || at.X >= Size2 || at.Y >= Size2 || isAround[at.X, at.Y] || !grass.Contains(At(at.X, at.Y))) continue;
            isAround[at.X, at.Y] = true;
            foreach (var (x, y) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) open.Push((at.X + x, at.Y + y));
        }
        foreach (var (cx, cy) in _map.Boulders)
            for (int y = 0; y < Size2; y++)
            for (int x = 0; x < Size2; x++)
                if (!isAround[x, y]) _pixels[(cy * Cell + y) * Size + cx * Cell + x] = At(x, y);
    }
}
