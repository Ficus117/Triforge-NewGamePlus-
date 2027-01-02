using Triforge.Api;

namespace NewGamePlus.Power;

/// <summary>The crypt's ordinary skeletons: they jump back from the sword, the red ones throw bones, the archers stay at their place and shoot.</summary>
internal sealed class Skeleton(Crypt crypt, ModImage standing, ModImage heap, ModImage bow) : Bones
{
    public const int Pale = 0, Red = 1, Archer = 2;

    private const int Waits = 0, Walks = 1, Leaps = 2, Aims = 3, Crouches = 4;
    private const int Hearts = 130, Springs = 56, CrouchTime = 18;    // (hearts: in New Game +2, five strikes of a Golden Sword with all its levels)

    private const int Between = 80;    // (frames from one leap at Link to the next, of whichever skeleton)
    private int _lastSpring = -Between - 1;

    public override string Id => "Skeleton";
    public override ActorKind Kind => ActorKind.Enemy;
    protected override ModImage Heap => heap;
    protected override int HeapFrame(BonesState st) => st.Color == Red ? 1 : 0;
    protected override int HeapTime => crypt.HeapTime;
    protected override int Strength(BonesState st) => Hearts * (3 + crypt.Hardness) / (st.IsGuest ? 20 : 5);    // (the king's guests: two strikes, Link needs their bones)
    protected override int Felt(Sprite s, BonesState st, DamageArgs hit) => s.Z > 8 ? 0 : IsStrike(hit) ? hit.Amount : Math.Min(hit.Amount, Strength(st) / 3);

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
            case Crouches:    // its leap at Link: to where he stood as it crouched down
                if (st.Clock > 0) return;
                (s.VelocityZ, st.Step) = (24, Leaps);
                s.PlaySound(SoundEffect.Swish);
                return;
            case Waits:
                Face(s);
                if (Dodges(s, st) || st.Clock > 0) return;
                if (crypt.IsGrim && Distance(s) < Springs && Game.World.FrameCounter is var now && Math.Abs(now - _lastSpring) > Between && Random.Shared.Next(2) == 0)
                {
                    _lastSpring = now;    // (one at a time: Link gets his turn)
                    Head(s, 30);
                    s.FaceMovement();
                    (st.Step, st.Clock) = (Crouches, CrouchTime);
                    return;
                }
                Head(s, 10 + 4 * Math.Min(crypt.Hardness, 3), (Random.Shared.NextDouble() - 0.5) * 1.4);
                s.FaceMovement();
                (st.Step, st.Clock) = (Walks, 30 + Random.Shared.Next(40));
                return;
            default:
                if (Dodges(s, st)) return;
                if (Walk(s) && st.Clock > 0) return;
                (st.Step, st.Clock) = (Waits, 10 + Random.Shared.Next(20));
                if (st.Color == Red && Distance(s) < 136 && Random.Shared.Next(2) == 0) Throw(s);
                return;
        }
    }

    // It springs back from him, or several would hold him in a corner.
    protected override void Touched(Sprite s, BonesState st)
    {
        if (st.Color == Archer || s.Z > 0) return;
        Head(s, -28);
        (s.VelocityZ, st.Step) = (20, Leaps);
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
        double angle = Math.Atan2(Game.Link.Y - s.Y, Game.Link.X - s.X);
        int beside = crypt.IsGrim && !Of(s).IsGuest ? 1 : 0;
        for (int i = -beside; i <= beside; i++) crypt.Shots.Shoot(Shot.Bone, s.X, s.Y - 4, angle + i * 0.35, crypt.IsGrim ? 32 : 26);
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
            (st.Step, st.Clock) = (Aims, crypt.IsGrim ? 18 : 24);
            return;
        }
        crypt.Shots.Shoot(Shot.Arrow, s.X, s.Y - 2, st.Turn > 0 ? Math.PI / 2 : -Math.PI / 2, crypt.IsGrim ? 52 : 44);
        s.PlaySound(SoundEffect.ArrowShoot);
        (st.Step, st.Clock) = (Waits, (crypt.IsGrim ? 30 : 50) + Random.Shared.Next(40));
    }

    protected override void DrawStanding(Sprite s, BonesState st)
    {
        int step = st.Step == Walks ? Game.World.FrameCounter / 8 % 2 : 0;
        int way = s.Facing switch { Facing.Down => 0, Facing.Up => 1, _ => 2 };
        int frame = st.Color * 9 + way * 3 + (st.Step is Leaps or Aims or Crouches ? 2 : step);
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
