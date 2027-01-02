using Microsoft.Xna.Framework;
using Triforge.Api;

namespace NewGamePlus.Power;

/// <summary>
/// The crypt's map, opened with X as the game's dungeons open theirs: its five floors as they are built. It shows the rooms Link
/// has been in, with the crypt's map the others too (but not what is hidden), and with the compass the king and the chests left.
/// </summary>
internal sealed class CryptMap(Crypt crypt) : ModScreen
{
    private const int Left = 64, Top = 40, Right = 20, Bottom = 44, Blink = 16, Wall = 1, LargestScale = 2;
    private static readonly Color s_seen = new(200, 192, 160), s_known = new(88, 88, 104), s_pit = new(24, 16, 32), s_wall = new(104, 72, 64);

    private readonly Level _here = CryptPlan.LevelOf(Game.World.LoadedRoom);
    private Level[] _levels;
    private int _shown, _time;

    private static ModDungeon Dungeon => Game.World.Dungeons.CurrentMod;

    private Level[] Levels
    {
        get
        {
            if (_levels != null) return _levels;
            _levels = [.. CryptPlan.Levels.Where(level => level == _here || Dungeon.HasMap || CryptPlan.Floors.Any(area => IsOn(level, area) && crypt.HasSeen(area)))];
            _shown = Math.Max(0, Array.IndexOf(_levels, _here));
            return _levels;
        }
    }

    private static bool IsOn(Level level, Area area) => CryptPlan.LevelAt(area.X, area.Y) == level;

    public override void Update(ScreenInput input)
    {
        _time = input.Frame;
        if (input.IsPressed(Buttons.X | Buttons.B | Buttons.A | Buttons.Start)) Close();
        if (input.IsRepeated(Buttons.Up)) _shown = Math.Max(0, _shown - 1);
        if (input.IsRepeated(Buttons.Down)) _shown = Math.Min(Levels.Length - 1, _shown + 1);
    }

    public override void Draw(Canvas c)
    {
        int x0 = (c.Width - 256) / 2;
        c.FillRect(0, 0, c.Width, c.Height, Canvas.Black);
        c.DrawBox(x0 + 8, 8, 30, (c.Height - 16) / 8, Canvas.Gold);
        c.DrawText(x0 + 24, 20, Dungeon.Name.ToUpperInvariant(), Canvas.Gold);
        var levels = Levels;
        for (int i = 0; i < levels.Length; i++)
        {
            int y = 44 + i * 14;
            if (i == _shown) c.FillRect(x0 + 20, y - 3, 28, 13, Canvas.Grey);
            c.DrawText(x0 + 24, y, "B" + levels[i].Number, levels[i] == _here ? Canvas.Gold : Canvas.White);
        }
        DrawFloor(c, levels[_shown], x0 + Left, Top, 256 - Left - Right, c.Height - Top - Bottom);
        int under = c.Height - 36;
        c.DrawText(x0 + 24, under, $"KEYS {Dungeon.Keys}", Canvas.White);
        c.DrawText(x0 + 80, under, Dungeon.HasBigKey ? "BIG KEY" : "", Canvas.Gold);
        c.DrawText(x0 + 144, under, Dungeon.HasMap ? "MAP" : "", Canvas.White);
        c.DrawText(x0 + 176, under, Dungeon.HasCompass ? "COMPASS" : "", Canvas.White);
    }

    private void DrawFloor(Canvas c, Level level, int x, int y, int width, int height)
    {
        // (the whole floor sets the scale, so that the picture stays as it is while more of it is found)
        var all = CryptPlan.Floors.Where(area => IsOn(level, area)).ToList();
        int left = all.Min(one => one.X), top = all.Min(one => one.Y), right = all.Max(one => one.Right), bottom = all.Max(one => one.Bottom);
        int scale = Math.Clamp(Math.Min(width / (right - left), height / (bottom - top)), 1, LargestScale);
        int ox = x + (width - (right - left) * scale) / 2, oy = y + (height - (bottom - top) * scale) / 2;
        bool isMirrored = Game.Camera.IsMirrored;
        void Fill(double tx, double ty, double w, double h, int more, Color color)
        {
            int px = (int)((tx - left) * scale), wide = (int)(w * scale);
            if (isMirrored) px = (right - left) * scale - px - wide;
            c.FillRect(ox + px - more, oy + (int)((ty - top) * scale) - more, wide + 2 * more, (int)(h * scale) + 2 * more, color);
        }

        var rooms = all.Where(area => crypt.HasSeen(area) || Dungeon.HasMap && area != CryptPlan.FairyRoom && area != CryptPlan.FairyWay).ToList();
        foreach (var area in rooms) Fill(area.X, area.Y, area.Width, area.Height, Wall, s_wall);
        foreach (var area in rooms) Fill(area.X, area.Y, area.Width, area.Height, 0, crypt.HasSeen(area) ? s_seen : s_known);
        foreach (var line in CryptPlan.Cuts.Where(cut => rooms.Any(area => area.Contains(cut.X, cut.Y))).SelectMany(cut => cut.Lines(1))) Fill(line.X, line.Y, line.Width, line.Height, 0, s_wall);
        foreach (var pit in CryptPlan.Pits.Where(pit => pit != CryptPlan.Grave && rooms.Any(area => area.Contains(pit.X, pit.Y)))) Fill(pit.X, pit.Y, pit.Width, pit.Height, 0, s_pit);
        foreach (var island in CryptPlan.Islands.Where(one => rooms.Any(area => area.Contains(one.X, one.Y)))) Fill(island.X, island.Y, island.Width, island.Height, 0, s_seen);

        bool isOn = _time / Blink % 2 == 0;
        if (Dungeon.HasCompass)
        {
            foreach (var chest in CryptRooms.Chests.Where(one => IsOn(level, one.Area) && !one.IsOpen)) Fill(chest.Area.X, chest.Area.Y, 1, 1, 1, Canvas.Gold);
            if (isOn && IsOn(level, CryptPlan.Grave) && !crypt.Trial.IsWon) Fill(CryptPlan.Grave.X + 4, CryptPlan.Grave.Y, 4, 4, 0, Canvas.Red);
        }
        if (isOn && level == _here)
            Fill((Game.Link.X + 8 - CryptPlan.Left) / (double)CryptPlan.Tile, (Game.Link.Y + 12 - CryptPlan.Top) / (double)CryptPlan.Tile, 1, 1, 1, Canvas.Green);
    }
}
