using Triforge.Api;

namespace NewGamePlus.Power;

/// <summary>The dark of some rooms: Link sees as far as his lamp shines. Braziers, and whoever burns there, light more of it.</summary>
internal sealed class CryptDark(Treasury treasury, ModImage light, ModImage dark)
{
    private const double PerFrame = 1 / 20.0, ByFire = 0.35;
    private const int LightInPicture = 64, Far = 1024, NoLamp = 26, Lamp = 46, GreenLamp = 84;

    private readonly PictureStyle _circle = new() { Priority = 3, InFront = true, PivotX = 0, PivotY = 0 };
    private readonly PictureStyle _around = new() { Priority = 3, InFront = true, PivotX = 0, PivotY = 0 };
    private double _shown;

    /// <summary>Link comes to another floor: it is as dark there as it is, at once.</summary>
    public void Begin(double darkness) => _shown = darkness;

    /// <param name="darkness">0: bright; 1: nothing is seen but by the lamp.</param>
    public void Draw(double darkness)
    {
        double wanted = darkness > ByFire && Game.Actors.OfType<Sprite>().Any(s => s.State == SpriteState.Burning) ? ByFire : darkness;
        _shown += Math.Clamp(wanted - _shown, -PerFrame, PerFrame);
        if (_shown <= 0) return;
        int radius = treasury[Treasure.Lamp] > 0 ? GreenLamp : Game.File[FileField.Lamp] != 0 ? Lamp : NoLamp;
        double scale = radius / (double)LightInPicture;
        int size = (int)Math.Round(light.Width * scale), left = Game.Link.X + 8 - size / 2, top = Game.Link.Y + 10 - size / 2;
        (_circle.Scale, _circle.Opacity, _around.Opacity) = (size / (double)light.Width, _shown, _shown);
        Game.Graphics.DrawWorld(light, 0, left, top, _circle);
        Around(left - Far, top - Far, size + 2 * Far, Far);
        Around(left - Far, top + size, size + 2 * Far, Far);
        Around(left - Far, top, Far, size);
        Around(left + size, top, Far, size);
    }

    private void Around(int x, int y, int width, int height)
    {
        (_around.ScaleX, _around.ScaleY) = (width / (double)dark.Width, height / (double)dark.Height);
        Game.Graphics.DrawWorld(dark, 0, x, y, _around);
    }
}
