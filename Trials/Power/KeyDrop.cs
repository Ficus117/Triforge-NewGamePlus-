using Triforge.Api;

namespace NewGamePlus.Power;

internal sealed class KeyState
{
    public string Key = "";
    public bool IsBig;
    public double Height = 110, Speed;
}

/// <summary>A key that falls from the ceiling beside a captain's coffin and lies there until Link takes it.</summary>
internal sealed class KeyDrop(Crypt crypt) : ModSpriteType
{
    private const double Gravity = 0.16, Bounce = 0.45;

    public override string Id => "CryptKey";
    public override ActorKind Kind => ActorKind.Pickup;
    public override int ContactDamage => 2;
    public override bool Untouchable => true;
    public override bool StaysOffScreen => true;

    public void Fall(int x, int y, string key, bool isBig)
    {
        if (Game.Actors.ModSprites.Any(s => s.ModType == this && s.Exists && s.Data<KeyState>().Key == key)) return;
        Spawn(x, y, s => (s.Data<KeyState>().Key, s.Data<KeyState>().IsBig, s.NotAnEnemy) = (key, isBig, true));
    }

    public override void Update(Sprite s)
    {
        var st = s.Data<KeyState>();
        st.Speed -= Gravity;
        st.Height += st.Speed;
        if (st.Height <= 0)
        {
            if (st.Speed < -1) Game.Sound.PlayEffect(SoundEffect.Tink);
            (st.Height, st.Speed) = (0, st.Speed < -1 ? -st.Speed * Bounce : 0);
        }
        if (st.Height > 10 || Math.Abs(s.X - Game.Link.X) > 13 || Math.Abs(s.Y - Game.Link.Y - 8) > 15) return;
        crypt.TakeKey(st.Key, st.IsBig);
        Game.Sound.PlayEffect(st.IsBig ? SoundEffect.ItemGet : SoundEffect.KeyPickup);
        if (st.IsBig) Words.Say("You found the Big Key of the crypt! It opens the king's door on the lowest floor, and the big chest under the chasm.");
        s.Remove();
    }

    public override void Draw(Sprite s)
    {
        var st = s.Data<KeyState>();
        Game.Graphics.DrawShadow(s.X + 8, s.Y + 14);
        Game.Graphics.DrawWorldStanding(crypt.Pictures.Game.Keys, st.IsBig ? 1 : 0, s.X, s.Y - (int)st.Height, s.Y + 14);
    }
}
