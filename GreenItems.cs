using System.Reflection;
using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The lamp and the boomerang are green from their first level on: as Link holds them up, in the item box and in every menu.
/// The modding API has no call for the box's and the menus' pictures: they are the game's own table, by the engine's names.
/// </summary>
internal sealed class GreenItems
{
    private const int PaletteBits = 0x1C00, GreenPalette = 7 << 10;    // (of a tile of the box; the green potion's colors)

    private static readonly Type s_hud = AppDomain.CurrentDomain.GetAssemblies()
        .Select(one => one.GetType("Triforge.ZeldaGame.Hud")).FirstOrDefault(type => type != null);

    private readonly Treasury _treasury;
    private readonly (Treasure Treasure, BoxPictures Pictures)[] _boxes = [(Treasure.Lamp, new("kHudItemTorch")), (Treasure.Boomerang, new("kHudItemBoomerang"))];

    public GreenItems(Treasury treasury, Action<string> log)
    {
        _treasury = treasury;
        if (_boxes.Any(box => !box.Pictures.AreThere)) log("this version of Triforge keeps the item box's pictures elsewhere: the green lantern and boomerang show in their old colors there");
        treasury.Changed += Apply;
    }

    /// <summary>The picture of a treasure held up or listed, as it looks at a level.</summary>
    public static ModImage PictureOf(Treasure treasure, ReceiptId receipt, int level)
    {
        var picture = Game.Items.ReceiptIcon(receipt);
        if (treasure == Treasure.KingsGrip) return picture?.Recolor(Bone);
        return level > 0 && treasure is Treasure.Lamp or Treasure.Boomerang ? picture?.Recolor(Greener) : picture;
    }

    /// <summary>The game's reds and blues in green, as light as they are.</summary>
    public static uint Greener(uint color)
    {
        int r = Recolor.Red(color), g = Recolor.Green(color), b = Recolor.Blue(color), most = Math.Max(r, Math.Max(g, b)), least = Math.Min(r, Math.Min(g, b));
        return most - least < 40 ? color : Recolor.Rgb(least / 2 + most / 8, most, least / 2 + most / 6);
    }

    // The king's: the mitts in the color of bones.
    private static uint Bone(uint color)
    {
        int light = (3 * Recolor.Red(color) + 5 * Recolor.Green(color) + Recolor.Blue(color)) / 9;
        return light < 40 ? color : Recolor.Rgb(Math.Min(255, light + 70), Math.Min(255, light + 55), Math.Min(255, light + 30));
    }

    private void Apply()
    {
        bool isOther = false;
        foreach (var (treasure, pictures) in _boxes) isOther |= pictures.Show(_treasury[treasure] > 0);
        // The box is drawn anew as the game goes on from a menu, a door or a text: at once, while Link is about.
        if (isOther && Game.World.Module is GameModule.Overworld or GameModule.Dungeon) s_hud.GetMethod("Rebuild", Type.EmptyTypes)?.Invoke(null, null);
    }

    /// <summary>An item's pictures in the game's table: four tiles for each of its kinds, the first for none.</summary>
    private sealed class BoxPictures
    {
        private readonly Array _table;
        private readonly object[] _old, _green;
        private bool _isGreen;

        public BoxPictures(string name)
        {
            _table = s_hud?.GetField(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as Array;
            var tiles = _table?.GetType().GetElementType()!.GetFields(BindingFlags.Public | BindingFlags.Instance).Where(f => f.FieldType == typeof(ushort)).ToList() ?? [];
            if (tiles.Count == 0) return;
            _old = _table.Cast<object>().ToArray();
            _green = _table.Cast<object>().ToArray();
            foreach (object picture in _green.Skip(1))
                foreach (var tile in tiles) tile.SetValue(picture, (ushort)((ushort)tile.GetValue(picture)! & ~PaletteBits | GreenPalette));
        }

        public bool AreThere => _green != null;

        /// <summary>In green, or as the game has them. True: they were not so before.</summary>
        public bool Show(bool isGreen)
        {
            if (!AreThere || isGreen == _isGreen) return false;
            _isGreen = isGreen;
            var shown = isGreen ? _green : _old;
            for (int i = 1; i < shown.Length; i++) _table.SetValue(shown[i], i);
            return true;
        }
    }
}
