using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The stone on the islet of the Ether Tablet, atop Death Mountain, in a New Game +. It lifts whoever bears the Pendant of
/// Courage to the islands in the sky.
/// </summary>
internal sealed class WindStone(Trial trial, Adventure adventure)
{
    public const AreaId Area = (AreaId)0x03;
    public const int TileX = 17, TileY = 7;    // where Link comes back to
    private const int StoneX = 17, StoneY = 5, Lifts = 70;

    private readonly ModImage _stone = Draw(), _whirl = Whirl();
    private int _lift;

    private static int Left => ((int)Area & 7) * 512 + StoneX * 16;
    private static int Foot => ((int)Area >> 3) * 512 + StoneY * 16 + 16;

    public void Update()
    {
        if (Game.World.IsIndoors || Game.World.Area != Area || !adventure.IsPlus || Game.World.Module is not (GameModule.Overworld or GameModule.Interface)) { _lift = 0; return; }
        Game.Graphics.DrawWorldStanding(_stone, 0, Left - 2, Foot - _stone.Height, Foot);
        int dx = Game.Link.X - Left, dy = Game.Link.Y + 24 - Foot;
        bool isNear = Math.Abs(dx) < 15 && dy is > -14 and < 16;
        if (_lift == 0)
        {
            if (!Game.World.IsPlaying) return;
            if (isNear) KeepOut(dx, dy);
            bool isBefore = Math.Abs(dx) < 16 && dy is >= 8 and < 24 && Game.Link.Facing == Facing.Up;
            if (isBefore) Game.Link.TellAction(LinkAction.Read);
            if (!isBefore || !ButtonA.IsPressed) return;
            if (!trial.IsOpen)
            {
                Words.Say("The wind carries only the one who bears Courage.");
                return;
            }
            _lift = 1;
            Game.Sound.PlayEffect(SoundEffect.Whirlpool);
            return;
        }
        _lift++;
        Game.Link.Z = Math.Min(200, _lift * _lift / 14);
        Game.Link.Facing = (Facing)(_lift / 4 % 4);
        for (int i = 0; i < 5; i++)
            Game.Graphics.DrawWorld(_whirl, 0, Game.Link.X - 8 + Math.Sin(_lift * 0.3 + i) * 5, Game.Link.Y + 14 - i * 9 - Game.Link.Z * 0.8,
                new PictureStyle { ScaleX = 0.7 + i * 0.18, FlipX = (_lift / 3 + i) % 2 == 0, Opacity = 0.75, InFront = true, Priority = 3 });
        if (_lift < Lifts) return;
        _lift = 0;
        Game.Link.Z = 0;
        trial.Enter();
    }

    // It is solid: a stone that is no tile of the land.
    private static void KeepOut(int dx, int dy)
    {
        int outX = 15 - Math.Abs(dx), outY = dy > 0 ? 16 - dy : 14 + dy;
        if (outX < outY) Game.Link.X += Math.Sign(dx == 0 ? -1 : dx) * outX;
        else Game.Link.Y += (dy > 0 ? 1 : -1) * outY;
    }

    private static ModImage Draw()
    {
        uint stone = Recolor.Rgb(120, 144, 152), light = Recolor.Rgb(184, 208, 208), deep = Recolor.Rgb(72, 88, 104), green = Recolor.Rgb(96, 232, 152);
        var pen = new Pen(20, 30).Shape(stone, (4, 28), (2, 9), (8, 1), (14, 1), (18, 9), (16, 28)).Shape(light, (4, 27), (3, 9), (8, 2), (10, 2), (6, 10), (7, 27)).Shape(deep, (13, 27), (15, 9), (17, 9), (16, 27));
        for (double t = 0; t < 9; t += 0.1) pen.Dot(10 + Math.Cos(t) * t * 0.5, 13 + Math.Sin(t) * t * 0.5, green);
        return pen.Outline().Done();
    }

    private static ModImage Whirl()
    {
        var pen = new Pen(32, 10);
        for (double t = 0; t < Math.PI * 2; t += 0.04)
            pen.Dot(16 + Math.Cos(t) * 15, 5 + Math.Sin(t) * 4, t < 4 ? Recolor.Rgb(248, 248, 255) : Recolor.Rgb(160, 208, 248)).Dot(16 + Math.Cos(t) * 12, 5 + Math.Sin(t) * 3, Recolor.Rgb(208, 232, 255));
        return pen.Done();
    }
}
