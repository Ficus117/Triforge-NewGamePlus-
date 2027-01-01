using Triforge.Api;
using Triforge.Modding;

namespace NewGamePlus.Wisdom;

/// <summary>Nautyrax's body: what it does is up to its room (<see cref="NautyraxRoom"/>), which knows the water.</summary>
internal sealed class Nautyrax : ModSpriteType
{
    public const int Wide = 40, High = 34;

    public NautyraxRoom Room { get; set; }

    public override string Id => "Nautyrax";
    public override ActorKind Kind => ActorKind.Boss;
    public override SpriteId RulesFrom => SpriteId.StalfosKnight;
    public override int Health => 200;
    public override int ContactDamage => 3;    // (one heart)
    public override bool StaysOffScreen => true;
    public override Box? Body => new Box(8 - Wide / 2, 16 - High, Wide, High);

    public override void Update(Sprite boss) => Room.Act(boss);
    public override void Draw(Sprite boss) => Room.DrawBoss(boss);
}

/// <summary>A shot of ink. It hurts, and Link sees little for a while.</summary>
internal sealed class InkShot : ModSpriteType
{
    private const int Lasts = 180, Speed = 40;    // (1/16 pixel a frame)

    public NautyraxRoom Room { get; set; }

    public override string Id => "NautyraxInk";
    public override ActorKind Kind => ActorKind.Projectile;
    public override SpriteId RulesFrom => SpriteId.StalfosKnight;
    public override int Health => 255;
    public override int ContactDamage => 1;
    public override bool Untouchable => true;
    public override Box? Body => new Box(4, 4, 8, 8);

    public void Shoot(Sprite by, double angle) => Spawn(by.X, by.Y - 8, ink =>
    {
        ink.Invincible = ink.NotAnEnemy = ink.IgnoresFloor = ink.BlockedByShield = true;
        (ink.VelocityX, ink.VelocityY) = ((int)(Math.Cos(angle) * Speed), (int)(Math.Sin(angle) * Speed));
        ink.Facing = Math.Abs(ink.VelocityX) > Math.Abs(ink.VelocityY) ? ink.VelocityX > 0 ? Facing.Right : Facing.Left : ink.VelocityY > 0 ? Facing.Down : Facing.Up;
    });

    public override void Update(Sprite ink)
    {
        ink.Move();
        if (ink.Age > Lasts || !Room.IsInside(ink.X + 8, ink.Y + 8)) ink.Remove();
        else if (ink.CheckContactWithLink())
        {
            Room.Blind();
            ink.Remove();
        }
    }

    public override void Draw(Sprite ink) => ink.Draw(NautyraxArt.Ink, ink.Age / 6 % 2, offsetY: -2);
}
