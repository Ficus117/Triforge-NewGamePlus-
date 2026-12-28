using System.Collections;
using System.Reflection;
using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The hearts at the top of the screen past the 20th. Triforge draws them itself, in rows below the game's two, among the
/// mods' pictures of a frame. The modding API has no call to have them elsewhere: they are looked up by the engine's names.
/// </summary>
internal static class HeartRows
{
    /// <summary>Where the first heart is, in pixels of the HUD, and how many there are in a row.</summary>
    public readonly record struct Place(int X, int Y, int PerRow);

    private const int FirstRow = 24, Tile = 8;
    private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    private static readonly FieldInfo s_firstTile = Engine("ZeldaGame.Hud")?.GetField("ExtHeartsX", Any), s_perRow = Engine("ZeldaGame.Hud")?.GetField("ExtHeartsPerRow", Any);
    private static readonly FieldInfo s_hearts = typeof(LinkLimits).GetField("s_hearts", Any), s_queue = typeof(GraphicsRegistry).GetField("s_queue", Any);
    private static readonly FieldInfo s_pixels = typeof(ModImage).GetField("Pixels", Any);

    private static Type Engine(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(one => one.GetType($"Triforge.{name}")).FirstOrDefault(type => type != null);

    /// <summary>Takes them out of this frame's pictures. Null: there are none, or this Triforge keeps them elsewhere.</summary>
    public static Place? LeaveOutThoseBelow()
    {
        if (s_firstTile == null || s_perRow == null || s_pixels == null || s_queue?.GetValue(Game.Graphics) is not IList queue) return null;
        if (s_hearts?.GetValue(Game.Link.Limits) is not ModImage[] images) return null;
        var hearts = images.Select(s_pixels.GetValue).ToArray();
        bool any = false;
        // they were put in last, but for what the mods have drawn since
        for (int i = queue.Count - 1; i >= 0; i--)
        {
            object entry = queue[i];
            var pictureField = entry.GetType().GetField("Item3");
            object picture = pictureField.GetValue(entry);
            if (!hearts.Contains(picture.GetType().GetField("Image").GetValue(picture)))
            {
                if (any) break;
                continue;
            }
            any = true;
            picture.GetType().GetField("Height").SetValue(picture, 0);
            pictureField.SetValue(entry, picture);
            queue[i] = entry;
        }
        return any ? new((int)s_firstTile.GetValue(null) * Tile, FirstRow - (short)Game.Memory.BG3VOFS_copy2 & 0xFF, (int)s_perRow.GetValue(null)) : null;
    }
}
