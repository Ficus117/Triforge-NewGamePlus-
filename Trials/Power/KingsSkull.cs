using Triforge.Api;

namespace NewGamePlus.Power;

/// <summary>The king's skull: over his ribs, then slumped on the edge of his grave, last on its own.</summary>
internal sealed class KingsSkull(King king, Crypt crypt) : Bones
{
    private const int Above = 0, Breathes = 1, Slumped = 2, Leaves = 3, Waits = 4, Jumps = 5, Open = 6, Sinks = 7;
    private const int SlumpTime = 5 * Second, Strikes = 8, StrikesIfGrim = 12;
    private const int OpenTime = 46;
    private const int Drop = 54;    // (from over his ribs down to the grave's edge)

    public override string Id => "KingsSkull";
    public override ActorKind Kind => ActorKind.Boss;
    public override int ContactDamage => 5;
    public override Box? Body => new Box(-16, -26, 48, 42);
    protected override ModImage Heap => crypt.Pictures.KingsSkull;
    protected override int HeapFrame(BonesState st) => 3;
    protected override int HeapTime => king.HeapTime;
    protected override int Strength(BonesState st) => st.Step == Slumped ? AtMost : st.Falls == 0 ? AtFirst : 1;
    protected override int Felt(Sprite s, BonesState st, DamageArgs hit) => st.Step is Slumped or Open && IsStrike(hit) ? 1 : 0;
    protected override bool Touches(Sprite s, BonesState st) => st.Step == Jumps && s.Z < 20 || st.Step == Waits;
    protected override bool IsPushedBack => false;

    private int AtMost => king.IsGrim ? 6 : 4;
    private int AtFirst => king.IsGrim ? StrikesIfGrim : Strikes;

    public bool IsDown(BonesState st) => st.Step == Slumped;
    public void SetMouth(BonesState st, bool isOpen) => st.Step = isOpen ? Breathes : Above;

    /// <summary>Of this time on the grave's edge, how much of what it can lose, 0 to 1.</summary>
    public double HurtOf(BonesState st) => st.Step == Slumped ? st.Taken / (double)AtMost : 0;
    public double LeftOf(BonesState st) => st.Mode != BonesMode.Fights ? 0 : st.Step < Leaves ? 1 : (Strength(st) - st.Taken) / (double)AtFirst;

    public void Slump(Sprite s)
    {
        var st = Of(s);
        (st.Step, st.Clock, st.Taken) = (Slumped, SlumpTime, 0);
        s.PlaySound(SoundEffect.Crash);
        Game.Effects.Tremor();
    }

    /// <summary>His ribs have fallen: it leaps out of the grave.</summary>
    public void Leave(Sprite s)
    {
        var st = Of(s);
        (st.Step, st.Clock, st.Taken, st.Falls) = (Leaves, 50, 0, 0);
    }

    public void Sink(Sprite s, int x, int y)
    {
        var st = Of(s);
        (st.Mode, st.Step, st.Clock) = (BonesMode.Fights, Sinks, 0);
        (s.X, s.Y, s.Z) = (x, y, 0);
        s.Untouchable = true;
    }

    public override void Struck(Sprite s, DamageArgs hit)
    {
        var st = Of(s);
        if (st.Step != Slumped) { base.Struck(s, hit); return; }
        int felt = Felt(s, st, hit);
        hit.Amount = felt;
        if (felt == 0) { s.PlaySound(SoundEffect.Clank); return; }
        s.PlaySound(SoundEffect.BossHit);
        if (++st.Taken >= AtMost) st.Clock = Math.Min(st.Clock, 10);
    }

    public override void StandUp(Sprite s, BonesState st)
    {
        base.StandUp(s, st);
        (st.Step, st.Clock) = (Waits, 40);
    }

    protected override void Fight(Sprite s, BonesState st)
    {
        s.IgnoresFloor = true;
        s.SwordClinks = st.Step is not (Slumped or Open);
        if (st.Clock > 0) st.Clock--;
        bool isOver = st.Clock == 0;
        switch (st.Step)
        {
            case Above or Breathes:
                Glide(s, st.HomeX, st.HomeY);
                return;
            case Slumped:
                Glide(s, st.HomeX, st.HomeY + Drop);
                if (!isOver) return;
                bool isHurt = st.Taken >= (king.IsGrim ? AtMost : 1);
                (st.Step, st.Taken) = (Above, 0);
                king.Risen(s, isHurt);
                return;
            case Leaves:
                Glide(s, st.HomeX, st.HomeY);
                if (isOver) Jump(s, st, st.HomeX, CryptPlan.Top + 17 * 16);
                return;
            case Waits:
                if (isOver) Jump(s, st, Game.Link.X, Game.Link.Y);
                return;
            case Jumps:
                int x = s.X, y = s.Y;
                s.Move();
                if (crypt.IsBlocked(s.X, s.Y) && !IsOverGrave(y)) (s.X, s.Y) = (x, y);
                (s.X, s.Y) = (KeptX(s.X), Math.Min(s.Y, Lowest));
                s.MoveZ();
                if (s.Z > 0 || s.VelocityZ > 0) return;
                s.Z = 0;
                s.Stop();
                s.Y = Math.Max(s.Y, CryptPlan.Top + 12 * 16 + 4);
                s.PlaySound(SoundEffect.Crash);
                Game.Effects.Tremor();
                int waves = king.IsGrim ? king.IsAngry ? 11 : 8 : king.IsAngry ? 10 : 6;
                for (int i = 0; i < waves; i++) crypt.Shots.Shoot(Shot.Wave, s.X, s.Y + 2, (i + 0.5) * 2 * Math.PI / waves, 30);
                (st.Step, st.Clock) = (Open, OpenTime);
                return;
            case Open:
                if (isOver) (st.Step, st.Clock) = (Waits, king.IsAngry ? 12 : 30);
                return;
        }
    }

    // It stays in the king's room.
    private static int Lowest => CryptPlan.Top + 24 * 16;
    private static int KeptX(int x) => Math.Clamp(x, CryptPlan.Left + 69 * 16 + 8, CryptPlan.Left + 90 * 16 - 8);

    private static bool IsOverGrave(int y) => y < CryptPlan.Top + 12 * 16 + 4;

    private static void Jump(Sprite s, BonesState st, int x, int y)
    {
        const int frames = 56;
        (st.Step, s.VelocityZ) = (Jumps, frames);
        (x, y) = (KeptX(x), Math.Min(y, Lowest));
        s.VelocityX = Math.Clamp((x - s.X) * 16 / frames, -34, 34);
        s.VelocityY = Math.Clamp((y - s.Y) * 16 / frames, -34, 34);
        s.Z = 1;
        s.PlaySound(SoundEffect.BigFlap);
    }

    private static void Glide(Sprite s, int x, int y) => (s.X, s.Y) = (s.X + Math.Clamp(x - s.X, -3, 3), s.Y + Math.Clamp(y - s.Y, -3, 3));

    protected override void DrawStanding(Sprite s, BonesState st)
    {
        var picture = crypt.Pictures.KingsSkull;
        int frame = st.Step switch { Breathes => 1, Slumped => 2, Above => 0, Leaves => 0, _ => 3 };
        bool isInGrave = st.Step is Above or Breathes or Leaves or Sinks;
        int bob = st.Step is Above or Breathes ? (int)Math.Round(Math.Sin(Game.World.FrameCounter / 30.0) * 2) : 0;
        if (!isInGrave && s.Z > 0) Game.Graphics.DrawShadow(s.X + 8, s.Y + 12);
        int left = s.X + 8 - picture.FrameWidth / 2, top = s.Y + 18 - picture.FrameHeight - s.Z + bob;
        int foot = isInGrave ? CryptPlan.Top + 12 * 16 : s.Y + 15;
        Game.Graphics.DrawWorld(picture, frame, left, top, new PictureStyle
        {
            Stands = true, FootY = foot - top, Flash = s.HitFlash > 0 && s.HitFlash % 4 < 2 || king.IsFlashing,
            Opacity = st.Step == Sinks ? king.Shown : 1,
        });
    }
}
