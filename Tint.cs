using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// Sprites in other colors, drawn by the game itself: each keeps its place in front of and behind the others. (A look's
/// pictures are laid over the game's by where they stand: Ganon's fire bats flew in front of him, and were drawn behind.)
/// One tint can have several dyes, each its own change of the colors.
/// </summary>
internal sealed class Tint(params Func<uint, uint>[] dyes)
{
    private const int Palettes = 8, Colors = 15, FirstSpriteColor = 128;

    private readonly int[] _seen = new int[Palettes * Colors];
    private readonly int[][][] _tinted = dyes.Select(_ => Enumerable.Range(0, Palettes).Select(_ => new int[Colors]).ToArray()).ToArray();    // (by dye)
    private readonly Dictionary<Sprite, (int Dye, int Mix)> _worn = new();    // (which mix of which colors each one has)
    private int _mix;

    /// <summary>Each frame, first: the colors loaded now, mixed again when they have changed (a fade, another place) or the tint itself has.</summary>
    public void Mix(bool anew = false)
    {
        foreach (var gone in _worn.Keys.Where(sprite => !sprite.Exists).ToList()) TakeOff(gone);
        for (int i = 0; i < _seen.Length; i++)
        {
            int now = Game.Memory.main_palette_buffer[FirstSpriteColor + i / Colors * 16 + 1 + i % Colors];
            anew |= _seen[i] != now;
            _seen[i] = now;
        }
        if (!anew) return;
        _mix++;
        for (int dye = 0; dye < dyes.Length; dye++)
        for (int i = 0; i < _seen.Length; i++)
        {
            uint mixed = dyes[dye](Recolor.Rgb(Wide(_seen[i]), Wide(_seen[i] >> 5), Wide(_seen[i] >> 10)));
            _tinted[dye][i / Colors][i % Colors] = Game.Graphics.SpritePalettes.Bgr555(Recolor.Red(mixed), Recolor.Green(mixed), Recolor.Blue(mixed));
        }
    }

    /// <summary>This one wears them, in this dye.</summary>
    public void PutOn(Sprite sprite, int dye = 0)
    {
        if (_worn.TryGetValue(sprite, out var worn) && worn == (dye, _mix)) return;
        _worn[sprite] = (dye, _mix);
        for (int palette = 0; palette < Palettes; palette++) Game.Graphics.SpritePalettes.SetColors(sprite, palette, _tinted[dye][palette]);
    }

    /// <summary>All in the game's colors again.</summary>
    public void TakeOff()
    {
        foreach (var sprite in _worn.Keys.ToList()) TakeOff(sprite);
    }

    // (The colors stay with the sprite's place in the game's list: the next one there would have them.)
    private void TakeOff(Sprite sprite)
    {
        _worn.Remove(sprite);
        for (int palette = 0; palette < Palettes; palette++) Game.Graphics.SpritePalettes.SetColors(sprite, palette, null);
    }

    private static int Wide(int fiveBits) => (fiveBits & 31) << 3 | (fiveBits & 31) >> 2;
}
