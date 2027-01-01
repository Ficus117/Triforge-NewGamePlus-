using Triforge.Api;

namespace NewGamePlus.Power;

internal sealed class WheelState
{
    public double X1, Y1, X2, Y2, Speed, At;
    public int Way = 1;
}

/// <summary>A wheel of bone and blades that rolls to and fro. Nothing stops it.</summary>
internal sealed class Wheel(ModImage picture) : ModSpriteType
{
    public override string Id => "BoneWheel";
    public override ActorKind Kind => ActorKind.Effect;
    public override SpriteId RulesFrom => SpriteId.StalfosKnight;
    public override int Health => 255;
    public override int ContactDamage => 5;
    public override bool Untouchable => true;
    public override bool StaysOffScreen => true;
    public override Box? Body => new Box(0, 0, 16, 16);

    public void Roll(int x1, int y1, int x2, int y2, double speed) => Spawn(x1, y1, s =>
    {
        var st = s.Data<WheelState>();
        (st.X1, st.Y1, st.X2, st.Y2, st.Speed) = (x1, y1, x2, y2, speed);
        s.Invincible = s.Untouchable = s.NotAnEnemy = s.IgnoresFloor = true;
    });

    public override void Update(Sprite s)
    {
        var st = s.Data<WheelState>();
        double length = Math.Max(1, Math.Abs(st.X2 - st.X1) + Math.Abs(st.Y2 - st.Y1));
        st.At += st.Way * st.Speed / length;
        if (st.At is <= 0 or >= 1) (st.At, st.Way) = (Math.Clamp(st.At, 0, 1), -st.Way);
        (s.X, s.Y) = ((int)(st.X1 + (st.X2 - st.X1) * st.At), (int)(st.Y1 + (st.Y2 - st.Y1) * st.At));
        s.CheckContactWithLink();
    }

    public override void Draw(Sprite s)
    {
        var st = s.Data<WheelState>();
        Game.Graphics.DrawWorld(picture, 0, s.X - 4, s.Y - 4, new PictureStyle { Angle = st.At * 720, Stands = true, FootY = 20 });
    }
}
