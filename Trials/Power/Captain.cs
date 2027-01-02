using Triforge.Api;

namespace NewGamePlus.Power;

internal enum Rank { Sword, Bow, Hammer }

/// <summary>
/// One of the three captains. He is open to blows only for a moment after his own, and each time he stands up he takes half as
/// many as before. What a blow would do to others does not count: a strike is a strike.
/// </summary>
internal sealed class Captain(Crypt crypt, Rank rank, ModImage standing, ModImage heap) : Bones
{
    private const int Waits = 0, Walks = 1, Readies = 2, Acts = 3, IsOpen = 4;
    private static readonly int[] s_strikes = [12, 6, 3];

    public Rank Rank => rank;
    public override string Id => $"Captain{rank}";
    public override ActorKind Kind => ActorKind.Boss;
    public override int ContactDamage => 5;
    public override Box? Body => new Box(-3, -14, 22, 30);
    protected override ModImage Heap => heap;
    protected override int HeapFrame(BonesState st) => (int)rank;
    protected override int HeapTime => crypt.CaptainsHeapTime;
    protected override int Strength(BonesState st) => (s_strikes[Math.Min(st.Falls, s_strikes.Length - 1)] * (4 + crypt.Hardness) + 3) / 4;
    protected override int Felt(Sprite s, BonesState st, DamageArgs hit) => st.Step == IsOpen && IsStrike(hit) ? 1 : 0;

    // His guard is down for less time in each New Game + from the second on.
    private int OpenFor(int frames) => frames - (crypt.IsGrim ? 8 + 4 * (Math.Min(crypt.Hardness, 5) - 1) : 0);

    /// <summary>How much of his strength is left, 0 to 1.</summary>
    public double LeftOf(BonesState st) => st.Mode == BonesMode.Fights ? 1 - st.Taken / (double)Strength(st) : 0;

    protected override void Fight(Sprite s, BonesState st)
    {
        if (st.Clock > 0) st.Clock--;
        bool isOver = st.Clock == 0;
        s.SwordClinks = st.Step != IsOpen;
        switch (st.Step)
        {
            case Waits:
                Face(s);
                if (isOver) Next(st, Walks, rank == Rank.Bow ? 50 : 90);
                return;
            case Walks:
                if (s.X % 2 == 0) Face(s);
                Approach(s, st);
                if (isOver || rank == Rank.Hammer && Distance(s) < 40 || rank == Rank.Sword && Distance(s) < 72 && st.Clock < 50)
                    Next(st, Readies, rank == Rank.Hammer ? 34 : 26);
                return;
            case Readies:
                if (st.Clock > 8) Face(s);
                if (isOver) Act(s, st);
                return;
            case Acts:
                Acting(s, st);
                return;
            case IsOpen:
                if (isOver) Next(st, Waits, 16);
                return;
        }
    }

    private static void Next(BonesState st, int step, int frames) => (st.Step, st.Clock, st.Turn) = (step, frames, 0);

    private void Approach(Sprite s, BonesState st)
    {
        int pace = 12 + 3 * Math.Min(crypt.Hardness, 3);
        if (rank == Rank.Bow)
        {
            double far = Distance(s);
            Head(s, far < 84 ? -pace - 4 : far > 130 ? pace : pace, far is >= 84 and <= 130 ? Math.PI / 2 * (st.Falls % 2 == 0 ? 1 : -1) : 0);
        }
        else Head(s, rank == Rank.Sword ? pace + 2 : pace - 1);
        if (!Walk(s) && rank == Rank.Bow) st.Clock = Math.Min(st.Clock, 4);
    }

    private void Act(Sprite s, BonesState st)
    {
        (st.Step, st.Clock) = (Acts, 0);
        switch (rank)
        {
            case Rank.Sword:    // a leap to where Link is now
                double far = Math.Clamp(Distance(s), 16, 110);
                Head(s, far * 16 / 36);
                s.VelocityZ = 36;
                s.PlaySound(SoundEffect.Swish);
                break;
            case Rank.Bow:
                st.Clock = 1;
                break;
            case Rank.Hammer:
                st.Clock = 7;
                s.PlaySound(SoundEffect.Swish);
                break;
        }
    }

    private void Acting(Sprite s, BonesState st)
    {
        switch (rank)
        {
            case Rank.Sword:
                Leap(s);
                s.MoveZ();
                if (s.Z > 0 || s.VelocityZ > 0) return;
                s.Z = 0;
                s.Stop();
                s.PlaySound(SoundEffect.Crash);
                // once more, and a third time when he has been down already; the last one sends waves over the floor
                if (crypt.IsGrim && ++st.Turn < (st.Falls > 0 ? 3 : 2)) { (st.Step, st.Clock) = (Readies, 14); return; }
                if (crypt.IsGrim) for (int i = 0; i < 6; i++) crypt.Shots.Shoot(Shot.Wave, s.X, s.Y + 2, (i + 0.5) * Math.PI / 3, 28);
                Next(st, IsOpen, OpenFor(62));
                return;
            case Rank.Bow:
                if (st.Clock > 0) return;
                Face(s);
                double angle = Math.Atan2(Game.Link.Y - s.Y, Game.Link.X - s.X);
                int beside = crypt.IsGrim ? 2 : 1;
                for (int i = -beside; i <= beside; i++) crypt.Shots.Shoot(Shot.Arrow, s.X, s.Y - 6, angle + i * 0.3, crypt.IsGrim ? 46 : 40);
                s.PlaySound(SoundEffect.ArrowShoot);
                st.Clock = 18;
                if (++st.Turn == (crypt.IsGrim ? 4 : 3)) Next(st, IsOpen, OpenFor(70));
                return;
            case Rank.Hammer:
                if (st.Clock > 0) return;
                var (dx, dy) = s.Facing.Step();
                for (int i = 0; i < 10; i++) crypt.Shots.Shoot(Shot.Wave, s.X + 18 * dx, s.Y + 8 + 14 * dy, (i + 0.5 * st.Turn) * Math.PI / 5, 28);
                s.PlaySound(SoundEffect.HammerPound);
                Game.Effects.Tremor();
                crypt.Shake(s);
                if (crypt.IsGrim && ++st.Turn < 2) { st.Clock = 26; return; }    // (the second ring goes through the gaps of the first)
                Next(st, IsOpen, OpenFor(78));
                return;
        }
    }

    // Over holes, but through no wall, and he does not come down in one.
    private static void Leap(Sprite s)
    {
        int x = s.X, y = s.Y;
        s.Move();
        if (Crypt.Now.IsBlocked(s.X, s.Y) || s.Z < 12 && s.VelocityZ < 0 && !Crypt.Now.CanWalk(s.X, s.Y)) (s.X, s.Y) = (x, y);
    }

    protected override void DrawStanding(Sprite s, BonesState st)
    {
        // two steps, ready, acting, open; down, up, to the right
        int way = s.Facing switch { Facing.Down => 0, Facing.Up => 1, _ => 2 };
        int pose = st.Step switch { Walks => Game.World.FrameCounter / 12 % 2, Readies => 2, Acts => 3, IsOpen => 4, _ => 0 };
        Game.Graphics.DrawShadow(s.X + 8, s.Y + 14);
        int left = s.X + 8 - standing.FrameWidth / 2, top = s.Y + 26 - standing.FrameHeight - s.Z;
        Game.Graphics.DrawWorld(standing, 5 * way + pose, left, top, new PictureStyle
        {
            Stands = true, FootY = s.Y + 15 - top, FlipX = s.Facing == Facing.Left, Flash = s.HitFlash > 0 && s.HitFlash % 4 < 2,
        });
    }
}
