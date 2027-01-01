using Triforge.Api;

namespace NewGamePlus;

/// <summary>What the ground of the room Link is in does, changed while he is there: a crate comes to rest, a gate opens.</summary>
internal static class Ground
{
    private const int Tiles = 64;

    /// <summary>A rectangle in tiles of 8 pixels from the room's top left.</summary>
    public static void Set(int x, int y, int width, int height, TileBehavior behavior)
    {
        for (int ty = Math.Max(0, y); ty < Math.Min(Tiles, y + height); ty++)
        for (int tx = Math.Max(0, x); tx < Math.Min(Tiles, x + width); tx++)
            Game.Memory.Set_dung_bg2_attr_table(ty * Tiles + tx, (byte)behavior);
    }

    /// <summary>It is again as the room's map has it.</summary>
    public static void Restore(SkyMap map, int x, int y, int width, int height)
    {
        for (int ty = y; ty < y + height; ty++)
        for (int tx = x; tx < x + width; tx++) Set(tx, ty, 1, 1, Of(map, tx, ty));
    }

    public static TileBehavior Of(SkyMap map, int x, int y) =>
        map.IsBoulder(x / 2, y / 2) ? TileBehavior.Solid : map.IsLand(x / 2, y / 2) ? TileBehavior.Floor : TileBehavior.Pit;

    public static bool IsSolid(int x, int y) => Game.Memory.Get_dung_bg2_attr_table((y >> 3 & 63) * Tiles + (x >> 3 & 63)) == (byte)TileBehavior.Solid;

    public static bool IsPit(int x, int y) => Game.Memory.Get_dung_bg2_attr_table((y >> 3 & 63) * Tiles + (x >> 3 & 63)) == (byte)TileBehavior.Pit;
}
