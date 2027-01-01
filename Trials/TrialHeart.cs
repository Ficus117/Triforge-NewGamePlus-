using Triforge.Api;
using Triforge.Modding;

namespace NewGamePlus;

/// <summary>The heart container a trial ends with, yellow as all of New Game +: it falls, and Link takes it by touching it.</summary>
internal sealed class TrialHeart : ModSpriteType
{
    private const int FallsFrom = 96, Width = 16;
    private const double Gravity = 0.14, Bounce = 0.4;
    private static readonly PropertyKey<State> s_state = new("NewGamePlus.TrialHeart");

    private ModImage _picture;

    private sealed class State
    {
        public double Height = FallsFrom, Speed;
        public Action Taken;
    }

    public override string Id => "TrialHeart";
    public override ActorKind Kind => ActorKind.Pickup;
    public override int ContactDamage => 2;    // (none)
    public override bool Untouchable => true;
    public override bool StaysOffScreen => true;

    /// <summary>It falls at a world position.</summary>
    public void Fall(int x, int y, Action taken)
    {
        if (Game.Actors.OfType<Sprite>().Any(one => one.ModType == this && one.Exists)) return;
        Spawn(x, y, heart => heart.Properties.Set(s_state, new State { Taken = taken }));
    }

    public override void Update(Sprite heart)
    {
        if (heart.Properties.Get(s_state) is not { } state)
        {
            heart.Remove();    // (of a saved state: the boss's room makes it again)
            return;
        }
        state.Speed -= Gravity;
        state.Height += state.Speed;
        if (state.Height <= 0)
        {
            if (state.Speed < -1) Game.Sound.PlayEffect(SoundEffect.Land);
            (state.Height, state.Speed) = (0, state.Speed < -1 ? -state.Speed * Bounce : 0);
        }
        bool isTouched = Math.Abs(heart.X - Game.Link.X) < Width - 2 && Math.Abs(heart.Y - Game.Link.Y - 8) < Width;
        if (state.Height > 8 || !isTouched) return;
        bool isFull = Game.Link.MaxHealth >= Might.MostHearts * 8;
        if (!Game.Link.Receive(isFull ? ReceiptId.ThreeHundredRupees : ReceiptId.BossHeartContainer)) return;
        state.Taken();
        heart.Remove();
    }

    public override void Draw(Sprite heart)
    {
        _picture ??= Game.Items.ReceiptIcon(ReceiptId.BossHeartContainer)?.Recolor(YellowHearts.Yellow);
        if (_picture == null) return;
        int height = (int)(heart.Properties.Get(s_state)?.Height ?? 0);
        Game.Graphics.DrawShadow(heart.X + Width / 2, heart.Y + Width - 2);
        Game.Graphics.DrawWorld(_picture, 0, heart.X, heart.Y - height);
    }
}
