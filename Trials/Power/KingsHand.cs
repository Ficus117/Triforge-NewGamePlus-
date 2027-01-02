using Triforge.Api;

namespace NewGamePlus.Power;

/// <summary>A hand of the king's: it strikes the floor, sweeps over it and reaches for Link. Stuck in the floor it can be beaten.</summary>
internal sealed class KingsHand(King king, Crypt crypt) : Bones
{
    private const int Hovers = 0, Seeks = 1, Falls = 2, Stuck = 3, GoesAside = 4, Sweeps = 5, Reaches = 6, Holds = 7;
    private const int Strikes = 6, StrikesIfGrim = 9, LongStuck = 90, ShortStuck = 76, High = 52, Raised = 34, Low = 14;
    private const int HoldTime = 50;

    public override string Id => "KingsHand";
    public override ActorKind Kind => ActorKind.Boss;
    public override int ContactDamage => 5;
    public override Box? Body => new Box(-12, -14, 40, 32);
    protected override ModImage Heap => crypt.Pictures.KingsHandHeap;
    protected override int HeapTime => king.HeapTime;
    protected override int Strength(BonesState st) => st.Falls == 0 ? AtFirst : AtFirst / 2;
    protected override int Felt(Sprite s, BonesState st, DamageArgs hit) => st.Step == Stuck && IsStrike(hit) ? 1 : 0;
    protected override bool Touches(Sprite s, BonesState st) => st.Step == Sweeps && s.Z <= 2;
    protected override bool IsPushedBack => false;

    public bool IsActing(BonesState st) => st.Mode == BonesMode.Fights && st.Step is not (Hovers or Stuck);

    public bool Grips(BonesState st) => st.Mode == BonesMode.Fights && st.Step == Holds;

    private int AtFirst => king.IsGrim ? StrikesIfGrim : Strikes;
    private int StuckTime => king.IsGrim ? ShortStuck : LongStuck;

    /// <summary>It waits over the floor.</summary>
    public bool IsStill(BonesState st) => st.Step == Hovers;

    /// <summary>How much of it is left, 0 to 1.</summary>
    public double LeftOf(BonesState st) => st.Mode != BonesMode.Fights ? 0 : (Strength(st) - st.Taken) / (double)AtFirst;

    /// <param name="side">0 the one on the left, 1 on the right.</param>
    public void Raise(int x, int y, int chamber, int side)
    {
        if (Raise(x, y, chamber) is not { } s) return;
        var st = Of(s);
        (st.Color, st.Clock) = (side, Second + side * 50);
        s.Z = Low;
    }

    public override void StandUp(Sprite s, BonesState st)
    {
        base.StandUp(s, st);
        (st.Step, st.Clock) = (Hovers, 70);
    }

    protected override void Fight(Sprite s, BonesState st)
    {
        s.IgnoresFloor = true;
        s.SwordClinks = st.Step != Stuck;
        if (st.Clock > 0) st.Clock--;
        bool isOver = st.Clock == 0;
        int linkX = Game.Link.X, linkY = Math.Min(Game.Link.Y + 6, CryptPlan.Top + 25 * 16);    // (not out of the king's room)
        switch (st.Step)
        {
            case Hovers:
                Near(s, st.HomeX, st.HomeY + (int)(Math.Sin(Game.World.FrameCounter / 24.0 + st.Color * 2) * 4), 2.2);
                Rise(s, king.IsCalling ? Raised : Low);
                if (!isOver || !king.IsFree(s)) return;
                king.Strikes();
                int what = Random.Shared.Next(5);
                (st.Step, st.Clock) = what < 3 ? (Seeks, 55) : what == 3 ? (GoesAside, 50) : (Reaches, 75);
                return;
            case Seeks:    // over him, and then it comes down
                Near(s, linkX, linkY, st.Clock > 12 ? 2.6 : 0);
                Rise(s, High);
                if (isOver) st.Step = Falls;
                return;
            case Falls:
                s.Z = Math.Max(0, s.Z - 7);
                if (s.Z > 0) return;
                s.PlaySound(SoundEffect.Crash);
                Game.Effects.Tremor();
                if (Math.Abs(linkX - s.X) < 26 && Math.Abs(linkY - s.Y) < 20 && Game.Link.Z <= 2 && !king.IsHolding) Hurt();
                int waves = king.IsHolding ? 0 : king.IsGrim ? king.IsAngry ? 10 : 6 : king.IsAngry ? 6 : 0;
                for (int i = 0; i < waves; i++) crypt.Shots.Shoot(Shot.Wave, s.X, s.Y, i * 2 * Math.PI / waves, 30);
                (st.Step, st.Clock) = (Stuck, StuckTime);
                return;
            case Stuck:
                if (isOver) Back(st);
                return;
            case GoesAside:    // beside the grave, as far down as Link stands, flat on the floor
                Near(s, CryptPlan.Left + (st.Color == 0 ? 69 : 90) * 16, Math.Max(linkY, st.HomeY), 4);
                Rise(s, isOver ? 0 : 4);
                if (!isOver || s.Z > 0) return;
                (st.Step, st.Clock, s.VelocityX, s.VelocityY) = (Sweeps, 105, st.Color == 0 ? 52 : -52, 0);
                s.PlaySound(SoundEffect.Swish);
                return;
            case Sweeps:
                s.Move();
                if (!isOver && s.X > CryptPlan.Left + 69 * 16 && s.X < CryptPlan.Left + 90 * 16) return;
                s.Stop();
                s.X = Math.Clamp(s.X, CryptPlan.Left + 69 * 16, CryptPlan.Left + 90 * 16);
                s.PlaySound(SoundEffect.Thud);
                (st.Step, st.Clock) = (Stuck, StuckTime);
                return;
            case Reaches:
                Rise(s, 0);
                if (st.Clock < 50) Near(s, linkX, linkY, 2.1);
                if (st.Clock < 50 && Math.Abs(linkX - s.X) < 14 && Math.Abs(linkY - s.Y) < 12 && Game.Link.Z <= 2 && !Game.Link.IsCarrying)
                {
                    Tactics.Uncover(s);
                    (st.Step, st.Clock) = (Holds, HoldTime);
                    s.PlaySound(SoundEffect.Lift);
                }
                else if (isOver) (st.Step, st.Clock) = (Stuck, StuckTime / 2);
                return;
            case Holds:
                Game.Memory.flag_is_link_immobilized = 1;
                (Game.Link.X, Game.Link.Y) = (s.X, s.Y - 8);
                if (!isOver) return;
                Game.Memory.flag_is_link_immobilized = 0;
                Hurt();
                Back(st);
                return;
        }
    }

    private void Hurt() => crypt.Hurt(50);

    private void Back(BonesState st) => (st.Step, st.Clock) = (Hovers, king.HandsPause + Random.Shared.Next(30));

    public override void Collapse(Sprite s, BonesState st)
    {
        base.Collapse(s, st);
        s.IgnoresFloor = false;
        // never over the grave, where Link could not get at it
        s.Y = Math.Max(s.Y, CryptPlan.Top + 12 * 16 + 6);
    }

    private static void Rise(Sprite s, int height) => s.Z += Math.Clamp(height - s.Z, -3, 3);

    private static void Near(Sprite s, int x, int y, double step)
    {
        double dx = x - s.X, dy = y - s.Y, far = Math.Sqrt(dx * dx + dy * dy);
        if (far < 1 || step == 0) return;
        double by = Math.Min(1, step / far);
        (s.X, s.Y) = (s.X + (int)Math.Round(dx * by), s.Y + (int)Math.Round(dy * by));
    }

    protected override void DrawStanding(Sprite s, BonesState st)
    {
        var picture = crypt.Pictures.KingsHand;
        int frame = st.Step switch { Seeks or Falls => 1, Stuck => 2, Reaches or Holds => 3, _ => king.IsCalling ? 3 : 0 };
        if (s.Z > 0) Game.Graphics.DrawShadow(s.X + 8, s.Y + 12);
        int shake = st.Step == Stuck && st.Clock < 20 ? st.Clock / 2 % 2 : 0;
        int left = s.X + 8 - picture.FrameWidth / 2 + shake, top = s.Y + 18 - picture.FrameHeight - s.Z;
        Game.Graphics.DrawWorld(picture, frame, left, top, new PictureStyle
        {
            Stands = true, FootY = s.Y + 15 - top, FlipX = st.Color == 1, Flash = s.HitFlash > 0 && s.HitFlash % 4 < 2,
        });
    }
}
