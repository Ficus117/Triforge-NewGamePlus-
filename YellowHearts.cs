using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The heart containers of New Game + and the hearts they give are yellow. From the 21st on, each heart lies over one of
/// the first twenty at the top of the screen, from the first again: what is lost of it shows the red one below.
/// </summary>
internal sealed class YellowHearts(Adventure adventure)
{
    private const int Eighths = 8, Half = 4, Reds = 20, Tile = 8;

    private readonly Tint _tint = new(Yellow);
    private ModImage _whole, _half;

    /// <summary>A heart container, or a piece of one, is about to be held up.</summary>
    public void Giving(ItemGivingArgs e)
    {
        if (!adventure.IsPlus || e.Picture != null || e.ModItem != null) return;
        if (e.Item is ReceiptId.HeartContainer or ReceiptId.HeartContainerNoAnimation or ReceiptId.BossHeartContainer or ReceiptId.PieceOfHeart)
            e.Picture = Game.Items.ReceiptIcon(e.Item)?.Recolor(Yellow);
    }

    public void Update()
    {
        if (!adventure.IsPlus) return;
        _tint.Mix();
        foreach (var heart in Game.Actors.OfType<Sprite>())
            if (heart.GameType is SpriteId.HeartContainer or SpriteId.HeartPiece) _tint.PutOn(heart);
        LayOver();
    }

    /// <summary>Another adventure, or another file.</summary>
    public void Forget() => _tint.TakeOff();

    // The game's reds as yellows, the light ones lighter; its white and its black stay.
    private static uint Yellow(uint color)
    {
        int r = Recolor.Red(color), g = Recolor.Green(color), b = Recolor.Blue(color);
        return r > g + 24 && r > b + 24 ? Recolor.Rgb(Math.Min(255, r + 24), Math.Max(g, r * 21 / 25), b / 2) : color;
    }

    // Triforge draws the hearts that its first two rows have no room for in rows below them: these are left out.
    private void LayOver()
    {
        if (HeartRows.LeaveOutThoseBelow() is not { } rows) return;
        _whole ??= Game.Items.HeartIcon(HeartColor.Yellow, fromGameData: true);
        _half ??= _whole?.Crop(0, 0, Tile / 2, Tile);
        int filled = Game.Link.Health + 3 & ~3, more = (Game.Link.MaxHealth + Eighths - 1) / Eighths - Reds;
        for (int i = 0; i < more; i++)
        {
            int left = filled - (Reds + i) * Eighths;
            if (left <= 0) break;
            Game.Graphics.DrawHud(left > Half ? _whole : _half, 0, rows.X + i % rows.PerRow * Tile, rows.Y + i / rows.PerRow * Tile);
        }
    }
}
