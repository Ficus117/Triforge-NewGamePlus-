using Triforge.Api;

namespace NewGamePlus.Power;

internal enum Shot { Bone, Arrow, Wave, Ember }

internal sealed class ShotState
{
    public Shot Kind;
    public double X, Y, SpeedX, SpeedY;
    public int Life;
    public bool IsSentBack;
}

/// <summary>What the dead throw, shoot and send over the floor. Link's shield stops bones and arrows.</summary>
internal sealed class CryptShots(Crypt crypt, ModImage pictures) : ModSpriteType
{
    private const int Lasts = 200;

    public override string Id => "CryptShot";
    public override ActorKind Kind => ActorKind.Projectile;
    public override SpriteId RulesFrom => SpriteId.StalfosKnight;
    public override int Health => 255;
    public override int ContactDamage => 3;
    public override bool Untouchable => true;
    public override bool StaysOffScreen => false;
    public override Box? Body => new Box(4, 4, 8, 8);

    /// <summary>One more, from a place, by an angle (0: right, clockwise), in 1/16 pixel a frame.</summary>
    public void Shoot(Shot kind, int x, int y, double angle, double speed) => Spawn(x, y, s =>
    {
        var st = s.Data<ShotState>();
        (st.Kind, st.X, st.Y, st.Life) = (kind, x, y, kind == Shot.Wave ? 60 : Lasts);
        (st.SpeedX, st.SpeedY) = (Math.Cos(angle) * speed / 16, Math.Sin(angle) * speed / 16);
        s.Untouchable = s.Invincible = s.NotAnEnemy = true;
        s.BlockedByShield = kind is Shot.Bone or Shot.Arrow;
        s.IgnoresFloor = true;
        s.VelocityX = (int)(st.SpeedX * 16);
        s.VelocityY = (int)(st.SpeedY * 16);
        s.Facing = Math.Abs(st.SpeedX) > Math.Abs(st.SpeedY) ? st.SpeedX > 0 ? Facing.Right : Facing.Left : st.SpeedY > 0 ? Facing.Down : Facing.Up;
    });

    public override void Update(Sprite s)
    {
        var st = s.Data<ShotState>();
        // the parrying shield turns what it stopped around (Parry): the sprite's own speed is then another
        if (st.Life-- <= 0) { s.Remove(); return; }
        st.X += st.SpeedX;
        st.Y += st.SpeedY;
        (s.X, s.Y) = ((int)Math.Round(st.X), (int)Math.Round(st.Y));
        if (crypt.StopsShot(s.X + 8, s.Y + 8))
        {
            if (st.Kind == Shot.Arrow) s.PlaySound(SoundEffect.ArrowHit);
            s.Remove();
            return;
        }
        if (st.IsSentBack)
        {
            foreach (var other in Bones.All.Where(b => Bones.Fights(b) && b.HitBox.Overlaps(s.HitBox)))
            {
                // captains and the king are not hurt by what the shield sends back
                if (other.ModType is Skeleton dead) dead.Collapse(other, Bones.Of(other));
                else other.PlaySound(SoundEffect.Clank);
                s.Remove();
                return;
            }
            return;
        }
        if (st.Kind is Shot.Bone or Shot.Arrow && Shielded(s))
        {
            s.PlaySound(SoundEffect.Clank);
            if (crypt.SendsBack) (st.SpeedX, st.SpeedY, st.IsSentBack, st.Life) = (-st.SpeedX, -st.SpeedY, true, Lasts);
            else s.Remove();
            return;
        }
        s.CheckContactWithLink();
    }

    private static bool Shielded(Sprite s)
    {
        var body = Game.Link.HitBox;
        if (Game.Link.ShieldSide is not { } side || !new Box(body.X - 5, body.Y - 7, body.Width + 10, body.Height + 11).Overlaps(s.HitBox)) return false;
        return s.Facing == side switch { Facing.Up => Facing.Down, Facing.Down => Facing.Up, Facing.Left => Facing.Right, _ => Facing.Left };
    }

    public override void Draw(Sprite s)
    {
        var st = s.Data<ShotState>();
        double angle = st.Kind switch
        {
            Shot.Bone => st.Life * 24,
            Shot.Arrow => Math.Atan2(st.SpeedY, st.SpeedX) * 180 / Math.PI,
            _ => 0,
        };
        int frame = st.Kind switch { Shot.Bone => 0, Shot.Arrow => 1, Shot.Wave => 2 + st.Life / 4 % 2, _ => 4 + st.Life / 4 % 2 };
        Game.Graphics.DrawWorld(pictures, frame, s.X, s.Y, new PictureStyle { Angle = angle, Stands = true, FootY = 18, Adds = st.Kind == Shot.Ember });
    }
}
