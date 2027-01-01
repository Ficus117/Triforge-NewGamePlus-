using Triforge.Api;

namespace NewGamePlus.Power;

/// <summary>The crypt's ordinary skeletons: they jump back from the sword, the red ones throw bones, the archers stay at their place and shoot.</summary>
internal sealed class Skeleton(Crypt crypt, ModImage standing, ModImage heap, ModImage bow) : Bones
{
    public const int Pale = 0, Red = 1, Archer = 2;

    private const int Waits = 0, Walks = 1, Leaps = 2, Aims = 3;
    private const int Hearts = 40;

    public override string Id => "Skeleton";
    public override ActorKind Kind => ActorKind.Enemy;
    protected override ModImage Heap => heap;
    protected override int HeapFrame(BonesState st) => st.Color == Red ? 1 : 0;
    protected override int HeapTime => crypt.HeapTime;
    protected override int Strength(BonesState st) => Hearts * (1 + crypt.Hardness) / 2;
    protected override int Felt(Sprite s, BonesState st, DamageArgs hit) => s.Z > 8 ? 0 : hit.Amount;

    public Sprite Raise(int x, int y, int chamber, int color)
    {
        var s = Raise(x, y, chamber);
        if (s != null)
        {
            Of(s).Color = color;
            Of(s).Clock = 20 + 17 * (x + y) / 16 % 40;
        }
        return s;
    }

    protected override void Fight(Sprite s, BonesState st)
    {
        if (st.Color == Archer) { Shoot(s, st); return; }
        if (st.Clock > 0) st.Clock--;
        switch (st.Step)
        {
            case Leaps:
                Walk(s);
                s.MoveZ();
                if (s.Z > 0 || s.VelocityZ > 0) return;
                s.Z = 0;
                s.Stop();
                (st.Step, st.Clock) = (Waits, 14);
                if (st.Color == Red) Throw(s);
                return;
            case Waits:
                Face(s);
                if (Dodges(s, st) || st.Clock > 0) return;
                Head(s, 11 + 2 * Math.Min(crypt.Hardness, 4), (Random.Shared.NextDouble() - 0.5) * 1.4);
                s.FaceMovement();
                (st.Step, st.Clock) = (Walks, 30 + Random.Shared.Next(40));
                return;
            default:
                if (Dodges(s, st)) return;
                if (Walk(s) && st.Clock > 0) return;
                (st.Step, st.Clock) = (Waits, 10 + Random.Shared.Next(20));
                if (st.Color == Red && Distance(s) < 120 && Random.Shared.Next(2) == 0) Throw(s);
                return;
        }
    }

    // Away from a sword that is drawn near it, in a leap.
    private static bool Dodges(Sprite s, BonesState st)
    {
        if (!Game.Link.IsSwingingSword || Distance(s) > 38 || Random.Shared.Next(3) == 0 && st.Clock != 0) return false;
        Head(s, -26);
        (s.VelocityZ, st.Step) = (26, Leaps);
        s.PlaySound(SoundEffect.Swish);
        return true;
    }

    private void Throw(Sprite s)
    {
        Face(s);
        crypt.Shots.Shoot(Shot.Bone, s.X, s.Y - 4, Math.Atan2(Game.Link.Y - s.Y, Game.Link.X - s.X), 26);
        s.PlaySound(SoundEffect.EnemyThrow);
    }

    // Down or up its column while Link is in front of it, else straight ahead now and then.
    private void Shoot(Sprite s, BonesState st)
    {
        s.Facing = st.Turn > 0 ? Facing.Down : Facing.Up;
        if (st.Clock > 0) { st.Clock--; if (st.Clock != 0) return; }
        if (st.Step == Waits)
        {
            if (Math.Abs(Game.Link.X - s.X) > 72) { st.Clock = 10; return; }
            (st.Step, st.Clock) = (Aims, 24);
            return;
        }
        crypt.Shots.Shoot(Shot.Arrow, s.X, s.Y - 2, st.Turn > 0 ? Math.PI / 2 : -Math.PI / 2, 44);
        s.PlaySound(SoundEffect.ArrowShoot);
        (st.Step, st.Clock) = (Waits, 50 + Random.Shared.Next(40));
    }

    protected override void DrawStanding(Sprite s, BonesState st)
    {
        int step = st.Step == Walks ? Game.World.FrameCounter / 8 % 2 : 0;
        int way = s.Facing switch { Facing.Down => 0, Facing.Up => 1, _ => 2 };
        int frame = st.Color * 9 + way * 3 + (st.Step is Leaps or Aims ? 2 : step);
        if (s.Z > 0) Game.Graphics.DrawShadow(s.X + 8, s.Y + 14);
        int left = s.X + 8 - standing.FrameWidth / 2, top = s.Y + 16 - standing.FrameHeight - s.Z;
        Game.Graphics.DrawWorld(standing, frame, left, top, new PictureStyle
        {
            Stands = true, FootY = s.Y + 15 - top, FlipX = s.Facing == Facing.Left, Flash = s.HitFlash > 0 && s.HitFlash % 4 < 2,
        });
        if (st.Color == Archer)
            Game.Graphics.DrawWorld(bow, st.Step == Aims ? 1 : 0, s.X, s.Y + (st.Turn > 0 ? 4 : -12),
                new PictureStyle { Stands = true, FootY = st.Turn > 0 ? 14 : 20, FlipY = st.Turn < 0 });
    }
}
