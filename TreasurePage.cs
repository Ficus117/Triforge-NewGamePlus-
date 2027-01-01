using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace NewGamePlus;

/// <summary>A page of the item menu in New Game +: every treasure Link has, its level and what the level does.</summary>
internal sealed class TreasurePage(Adventure adventure, Treasury treasury) : InventoryPage
{
    private const int MenuWaits = 4, MenuCloses = 5;    // the item menu's steps
    private const int Columns = 2;
    private const float SmallestText = 0.75f;           // (a long line is drawn smaller first, and only then cut)

    private static readonly Treasure[] s_all = Enum.GetValues<Treasure>();

    public override string Title => "Treasures";
    public override bool IsShown => adventure.IsPlus;

    // Start closes the menu from here too: the engine shows the game the press one frame before the game reads it, and a mod's page misses it.
    public override void Update(Buttons pressed, Buttons held)
    {
        if ((held & Buttons.Start) == 0 || Game.Memory.overworld_map_state != MenuWaits) return;
        Game.Memory.overworld_map_state = MenuCloses;
        Game.Memory.sound_effect_2 = 18;    // the menu's own sound
    }

    public override void Draw(UiPainter p, Rectangle area)
    {
        float heading = p.LineHeight(UiTextSize.Normal), small = p.LineHeight(UiTextSize.Small);
        p.Text(adventure.Name, area.X, area.Y, UiTheme.Gold);
        p.TextRight("What you find again gains a level", area.Right, area.Y + (heading - small) / 2, UiTheme.Dim, UiTextSize.Small);
        int rows = (s_all.Length + Columns - 1) / Columns;
        float top = area.Y + heading + 4 * p.S, row = (area.Bottom - top) / rows, gap = 20 * p.S, width = (area.Width - gap * (Columns - 1)) / Columns;
        for (int i = 0; i < s_all.Length; i++)
            DrawTreasure(p, s_all[i], new Rectangle((int)(area.X + i / rows * (width + gap)), (int)(top + i % rows * row), (int)width, (int)row));
    }

    private readonly Dictionary<(Treasure, ReceiptId, bool IsRaised), (int Width, int Height, uint[] Pixels)> _pictures = new();

    private (int Width, int Height, uint[] Pixels) PictureOf(Treasure treasure, ReceiptId receipt, int level)
    {
        if (!_pictures.TryGetValue((treasure, receipt, level > 0), out var picture))
            _pictures[(treasure, receipt, level > 0)] = picture = GreenItems.PictureOf(treasure, receipt, level) is { } icon ? (icon.Width, icon.Height, icon.GetPixels()) : default;
        return picture;
    }

    private void DrawTreasure(UiPainter p, Treasure treasure, Rectangle at)
    {
        int level = treasury[treasure];
        var shown = treasure switch
        {
            Treasure.Bombs => ReceiptId.Bomb,
            Treasure.Bottles => Game.Items.Bottles.Any(b => b.Content != BottleContent.None) ? ReceiptId.Bottle : null,
            Treasure.KingsGrip => level > 0 ? ReceiptId.TitansMitt : null,
            _ => Gift.BestOf(treasure)?.Receipt,
        };
        int icon = (int)Math.Min(at.Height * 0.9f, 46 * p.S);
        if (shown is { } receipt && PictureOf(treasure, receipt, level) is { Pixels: not null } picture)
            p.Pixels(picture.Width, picture.Height, picture.Pixels, new Rectangle(at.X, at.Center.Y - icon / 2, icon, icon));
        float x = at.X + icon + 8 * p.S, normal = p.LineHeight(UiTextSize.Normal), small = p.LineHeight(UiTextSize.Small), rowZoom = Math.Min(1, at.Height / (normal + small)), zoom = rowZoom;
        float y = at.Center.Y - (normal + small) * zoom / 2;
        p.Text(Might.NameOf(treasure, level), x, y, shown == null ? UiTheme.Faint : UiTheme.Text, UiTextSize.Normal, zoom);
        string mark = level == 0 ? "" : $"+{level}";
        p.Text(mark, at.Right - p.Measure(mark, UiTextSize.Normal).X * zoom, y, level == Treasury.HighestOf(treasure) ? UiTheme.Gold : UiTheme.Teal, UiTextSize.Normal, zoom);
        string does = shown == null ? "Not found yet" : level == 0 ? "As it always was" : Might.Tell(treasure, level);
        zoom *= Math.Clamp((at.Right - x) / (p.Measure(does, UiTextSize.Small).X * zoom), SmallestText, 1);
        p.Text(p.Ellipsis(does, (at.Right - x) / zoom, UiTextSize.Small), x, y + normal * rowZoom, UiTheme.Dim, UiTextSize.Small, zoom);
    }
}
