using Triforge.Api;

namespace NewGamePlus.Power;

internal enum BonesMode { Fights, Lies, Carried, Flies }

/// <summary>What a skeleton of the crypt keeps of itself (also in saved states).</summary>
internal sealed class BonesState
{
    public BonesMode Mode;
    public int Left;              // frames until it stands up
    public int Taken;             // what it has lost of its strength since it stood up
    public int Falls;             // how often it was beaten
    public int HomeX, HomeY;
    public int Chamber = -1;
    public int Step, Clock, Turn; // its fight: what it does, for how long yet, which way
    public int Alone;             // frames it has stood with Link far away
    public int Color;
    public int Recoil;            // its knockback of the last frame
    public bool IsGuest;          // called by the king: it is not replaced
}

/// <summary>
/// A skeleton that does not die. Beaten, it falls into a heap of bones and stands up again after a while. Link lifts the heap
/// and throws it as he does a pot; what it lands on is the crypt's matter (<see cref="Crypt"/>).
/// </summary>
internal abstract class Bones : ModSpriteType
{
    protected const int Second = 60;
    private const int Unhurt = 200, Rattles = 2 * Second, Lifting = 16;
    private const int BlastReach = 30;

    /// <summary>All of the crypt's skeletons there now.</summary>
    public static IEnumerable<Sprite> All => Game.Actors.ModSprites.Where(s => s.ModType is Bones && s.Exists);

    public static BonesState Of(Sprite s) => s.Data<BonesState>();

    public static bool Lies(Sprite s) => Of(s).Mode == BonesMode.Lies;
    public static bool Fights(Sprite s) => Of(s).Mode == BonesMode.Fights;

    // The bombs' blasts and the king's guests must find it; the rest of the rules are this mod's.
    public override SpriteId RulesFrom => SpriteId.StalfosKnight;
    public override int Health => Unhurt;
    public override int ContactDamage => 3;
    public override bool StaysOffScreen => true;
    public override Box? Body => new Box(1, -6, 14, 22);

    /// <summary>Frames its heap lies.</summary>
    protected abstract int HeapTime { get; }

    /// <summary>What it takes to beat it.</summary>
    protected abstract int Strength(BonesState st);

    /// <summary>What this blow takes of it; 0: it glances off.</summary>
    protected abstract int Felt(Sprite s, BonesState st, DamageArgs hit);

    /// <summary>A frame of its fight.</summary>
    protected abstract void Fight(Sprite s, BonesState st);

    /// <summary>To touch it hurts, now.</summary>
    protected virtual bool Touches(Sprite s, BonesState st) => true;

    /// <summary>It has touched Link.</summary>
    protected virtual void Touched(Sprite s, BonesState st) { }

    /// <summary>Link's blows hold it up.</summary>
    protected virtual bool IsPushedBack => true;

    protected abstract void DrawStanding(Sprite s, BonesState st);

    protected abstract ModImage Heap { get; }
    protected virtual int HeapFrame(BonesState st) => 0;

    public override void OnSpawn(Sprite s)
    {
        s.ImmuneToPowder = true;
        s.NotAnEnemy = false;
    }

    public Sprite Raise(int x, int y, int chamber)
    {
        return Spawn(x, y, s =>
        {
            var st = Of(s);
            (st.HomeX, st.HomeY, st.Chamber) = (x, y, chamber);
            st.Clock = Second / 2;
        });
    }

    public override void Update(Sprite s)
    {
        var st = Of(s);
        s.Health = Unhurt;
        switch (st.Mode)
        {
            case BonesMode.Fights:
                // a blow that only clinks leaves a knockback that the game does not count down: it would stand still for good
                if (s.RecoilTimer > 0 && s.RecoilTimer == st.Recoil) s.RecoilTimer--;
                st.Recoil = s.RecoilTimer;
                bool isTouching = Touches(s, st) && s.CheckContactWithLink();
                if (isTouching) Touched(s, st);
                if (!isTouching && s.RecoilTimer > 0 && s.Z == 0 && IsPushedBack) { st.Alone = 0; break; }
                Fight(s, st);
                break;
            case BonesMode.Lies:
                OfferToLink(s, st);
                break;
            case BonesMode.Flies:
                Fly(s, st);
                break;
        }
    }

    /// <summary>Each frame, after the game's: it does not run a sprite's own code while Link carries it.</summary>
    public void Tick(Sprite s)
    {
        var st = Of(s);
        if (st.Mode == BonesMode.Carried && s.State == SpriteState.Active)
        {
            st.Mode = BonesMode.Flies;
            s.Z = Math.Max(s.Z, 1);
        }
        if (st.Mode == BonesMode.Fights) return;
        if (st.Left > 0) st.Left--;
        if (st.Mode != BonesMode.Flies && Crypt.Now.IsBlasted(s, BlastReach)) { Crypt.Now.Destroyed(s, st); return; }
        if (st.Left > 0 || st.Mode == BonesMode.Flies) return;
        if (st.Mode == BonesMode.Carried) BreakFree(s);
        StandUp(s, st);
    }

    public virtual void StandUp(Sprite s, BonesState st)
    {
        (st.Mode, st.Taken, st.Step, st.Clock, st.Alone) = (BonesMode.Fights, 0, 0, Second / 2, 0);
        s.Untouchable = s.IgnoresProjectiles = false;
        s.Z = 0;
        s.Stop();
        s.PlaySound(SoundEffect.Rattle);
    }

    private static void BreakFree(Sprite s)
    {
        LetGo(s);
        Crypt.Now.Hurt(20);
        (s.X, s.Y) = (Game.Link.X, Game.Link.Y + 4);
        s.PlaySound(SoundEffect.EnemyHit);
    }

    /// <summary>What must not fall into the hole lies at its edge.</summary>
    public static void ToFloor(Sprite s)
    {
        for (int i = 0; i < 80 && !Crypt.Now.CanWalk(s.X, s.Y); i++) s.Y++;
    }

    /// <summary>It is in Link's hands no more; he stands there with them empty.</summary>
    public static void LetGo(Sprite s)
    {
        if (s.State != SpriteState.Carried) return;
        s.State = SpriteState.Active;
        (Game.Memory.link_state_bits, Game.Memory.link_picking_throw_state) = (0, 0);
        s.Stop();
        s.VelocityZ = 0;
    }

    /// <summary>A blow, and not what a medallion does to all in the room.</summary>
    protected static bool IsStrike(DamageArgs hit) => hit.Amount > 0 && hit.Weapon is not (Weapon.Bombos or Weapon.Ether or Weapon.Quake or Weapon.Powder or Weapon.Boomerang or Weapon.Hookshot);

    /// <summary>A blow of Link's.</summary>
    public virtual void Struck(Sprite s, DamageArgs hit)
    {
        var st = Of(s);
        if (st.Mode != BonesMode.Fights) { hit.Amount = 0; return; }
        int felt = Felt(s, st, hit);
        hit.Amount = Math.Min(felt, 1);
        if (felt == 0)
        {
            s.PlaySound(SoundEffect.Clank);
            return;
        }
        st.Taken += felt;
        if (st.Taken >= Strength(st)) Collapse(s, st);
    }

    public virtual void Collapse(Sprite s, BonesState st)
    {
        (st.Mode, st.Left, st.Falls) = (BonesMode.Lies, HeapTime, st.Falls + 1);
        s.Untouchable = s.IgnoresProjectiles = true;
        s.Stop();
        (s.Z, s.VelocityZ) = (0, 0);
        s.PlaySound(SoundEffect.Shatter);
        Crypt.Now.Landed(s, st);
    }

    // As the game's own things to lift do it: it tells Link that it is there, and he tells it that he presses A.
    private static void OfferToLink(Sprite s, BonesState st)
    {
        var memory = Game.Memory;
        if (memory.flag_is_sprite_to_pick_up_cached == s.Slot + 1)
        {
            memory.flag_is_sprite_to_pick_up_cached = 0;
            s[SpriteField.Unk3] = 0;
            s[SpriteField.Unk4] = (int)SpriteState.Active;
            s.State = SpriteState.Carried;
            s.Timer = Lifting;
            st.Mode = BonesMode.Carried;
            s.PlaySound(SoundEffect.Lift);
            return;
        }
        if (Game.Link.IsCarrying || Game.Link.IsDashing || s.Floor != Game.Link.Floor) return;
        var (dx, dy) = Game.Link.Facing.Step();
        var hands = new Box(Game.Link.X + 2 + 9 * dx, Game.Link.Y + 10 + 9 * dy, 12, 12);
        if (hands.Overlaps(new Box(s.X, s.Y, 16, 16))) memory.flag_is_sprite_to_pick_up = (byte)(s.Slot + 1);
    }

    private static void Fly(Sprite s, BonesState st)
    {
        int x = s.X, y = s.Y;
        s.Move();
        if (Crypt.Now.IsBlocked(s.X, s.Y)) { (s.X, s.Y) = (x, y); s.Stop(); }
        s.MoveZ();
        if (Crypt.Now.Meets(s, st) || s.Z > 0) return;
        s.Stop();
        (s.Z, s.VelocityZ) = (0, 0);
        st.Mode = BonesMode.Lies;
        s.PlaySound(SoundEffect.Thud);
        Crypt.Now.Landed(s, st);
    }

    public override void Draw(Sprite s)
    {
        var st = Of(s);
        if (st.Mode == BonesMode.Fights)
        {
            DrawStanding(s, st);
            return;
        }
        int shake = st.Left < Rattles && st.Left / 2 % 2 == 0 ? 1 : 0;
        int left = s.X + 8 - Heap.FrameWidth / 2 + shake, top = s.Y + 16 - Heap.FrameHeight - s.Z;
        if (st.Mode == BonesMode.Carried) Game.Graphics.DrawWorldInFront(Heap, HeapFrame(st), left, top);
        else
        {
            if (s.Z > 0) Game.Graphics.DrawShadow(s.X + 8, s.Y + 14);
            Game.Graphics.DrawWorldStanding(Heap, HeapFrame(st), left, top, s.Y + 14);
        }
    }

    // ---- what their fights share

    protected static void Face(Sprite s) => s.Facing = s.FacingToward(Game.Link);

    /// <summary>A step by its speed, if there is floor and no wall.</summary>
    protected static bool Walk(Sprite s)
    {
        int x = s.X, y = s.Y;
        s.Move();
        if (Crypt.Now.CanWalk(s.X, s.Y)) return true;
        (int nx, int ny) = (s.X, s.Y);
        if (Crypt.Now.CanWalk(nx, y)) { s.Y = y; return true; }
        if (Crypt.Now.CanWalk(x, ny)) { s.X = x; return true; }
        (s.X, s.Y) = (x, y);
        return false;
    }

    protected static double Distance(Sprite s) => Math.Sqrt(Square(s.X - Game.Link.X) + Square(s.Y - Game.Link.Y));
    private static double Square(double of) => of * of;

    /// <summary>Its speed away from Link or to him, in 1/16 pixel a frame.</summary>
    protected static void Head(Sprite s, double speed, double turned = 0)
    {
        double angle = Math.Atan2(Game.Link.Y - s.Y, Game.Link.X - s.X) + turned;
        (s.VelocityX, s.VelocityY) = ((int)(Math.Cos(angle) * speed), (int)(Math.Sin(angle) * speed));
    }
}
