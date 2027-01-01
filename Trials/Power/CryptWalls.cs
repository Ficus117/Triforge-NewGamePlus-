using Triforge.Api;

namespace NewGamePlus.Power;

/// <summary>
/// The crypt's floor and walls, made of the tiles of the Skull Woods' rooms as the player's own game has them: three tiles of
/// wall around each floor, a seam along its inside, the rest ceiling.
/// </summary>
internal static class CryptWalls
{
    private const int Thick = 3, FlipX = 0x4000, FlipY = 0x8000, Ceiling = 0x3C15;

    // By the distance from the floor, 1 to 3: pieces along a wall above the floor, along one to its left, where two walls meet
    // around a room's corner, and around the end of a wall.
    private static readonly int[] s_above = [0, 0x08A2, 0x0896, 0x0890], s_beside = [0, 0x08A4, 0x0898, 0x0892],
        s_corner = [0, 0x08A6, 0x089E, 0x0894], s_end = [0, 0x08A7, 0x089F, 0x0895];

    private const int Floor = 0x0CEE, SeamAbove = 0x0CAC, SeamBeside = 0x0CAD, SeamCorner = 0x0CAE, SeamEnd = 0x0CAF;
    private const int Hole = 0x01E9, HoleCorner = 0x09DA, HoleAbove = 0x09DB, HoleBelow = 0x09DD, HoleBelowCorner = 0x09DC, HoleBeside = 0x09DE;

    /// <summary>The tile word at a tile of 8 pixels of the plan.</summary>
    public static int At(int x, int y)
    {
        if (!CryptPlan.IsFloor(x, y)) return Wall(x, y);
        return CryptPlan.IsPit(x, y) ? Pit(x, y) : OnFloor(x, y);
    }

    /// <summary>The floor's own tile, without seams: what is under a door, or a slab.</summary>
    public static int Plain(int x, int y) => Floor + (x & 1) + (y & 1) * 16;

    private static int OnFloor(int x, int y)
    {
        bool IsWall(int dx, int dy) => !CryptPlan.IsFloor(x + dx, y + dy);
        bool up = IsWall(0, -1), down = IsWall(0, 1), left = IsWall(-1, 0), right = IsWall(1, 0);
        if ((up || down) && (left || right)) return SeamCorner | (right ? FlipX : 0) | (down ? FlipY : 0);
        if (up || down) return SeamAbove | ((x & 1) != 0 ? FlipX : 0) | (down ? FlipY : 0);
        if (left || right) return SeamBeside | (right ? FlipX : 0) | ((y & 1) != 0 ? FlipY : 0);
        foreach (int dy in new[] { -1, 1 })
        foreach (int dx in new[] { -1, 1 })
            if (IsWall(dx, dy)) return SeamEnd | (dx > 0 ? FlipX : 0) | (dy > 0 ? FlipY : 0);
        return Plain(x, y);
    }

    private static int Pit(int x, int y)
    {
        bool IsPit(int dx, int dy) => CryptPlan.IsPit(x + dx, y + dy) || !CryptPlan.IsFloor(x + dx, y + dy);
        bool left = !IsPit(-1, 0), right = !IsPit(1, 0);
        int flip = right ? FlipX : 0;
        if (!IsPit(0, -1)) return left || right ? HoleCorner | flip : HoleAbove;
        if (!IsPit(0, 1)) return left || right ? HoleBelowCorner | flip : HoleBelow;
        return left || right ? HoleBeside | flip : Hole;
    }

    private static int Wall(int x, int y)
    {
        int Distance(int dx, int dy)
        {
            for (int i = 1; i <= Thick; i++)
                if (CryptPlan.IsFloor(x + i * dx, y + i * dy)) return i;
            return 0;
        }
        int below = Distance(0, 1), above = Distance(0, -1), right = Distance(1, 0), left = Distance(-1, 0);
        int vertical = Nearer(below, above), horizontal = Nearer(right, left);
        int flip = (horizontal != 0 && left == horizontal ? FlipX : 0) | (vertical != 0 && above == vertical ? FlipY : 0);
        if (vertical != 0 && horizontal != 0)
            return vertical == horizontal ? s_end[vertical] | flip
                : vertical < horizontal ? Along(s_above, vertical, x, flip & FlipY) : Along(s_beside, horizontal, y, flip & FlipX);
        if (vertical != 0) return Along(s_above, vertical, x, flip);
        if (horizontal != 0) return Along(s_beside, horizontal, y, flip);
        // no floor straight ahead: the corner of a room, or nothing at all
        var (best, word) = (Thick + 1, Ceiling);
        foreach (int sy in new[] { 1, -1 })
        foreach (int sx in new[] { 1, -1 })
            for (int dy = 1; dy <= Thick; dy++)
            for (int dx = 1; dx <= Thick; dx++)
            {
                int layer = Math.Max(dx, dy);
                if (layer >= best || !CryptPlan.IsFloor(x + sx * dx, y + sy * dy)) continue;
                int turned = (sx < 0 ? FlipX : 0) | (sy < 0 ? FlipY : 0);
                (best, word) = (layer, dx == dy ? s_corner[layer] | turned
                    : dy > dx ? Along(s_above, layer, x, turned & FlipY) : Along(s_beside, layer, y, turned & FlipX));
            }
        return word;
    }

    private static int Nearer(int one, int other) => one == 0 ? other : other == 0 ? one : Math.Min(one, other);

    private static int Along(int[] pieces, int layer, int place, int flip) => pieces[layer] + (place & 1) | flip;
}
