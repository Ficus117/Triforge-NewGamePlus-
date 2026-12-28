using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The sword and the shield Link's uncle has: the game draws them with the pictures Link's own have in this frame, and in
/// the first adventure Link has none yet. In New Game + the mod draws them, as those he hands over.
/// </summary>
internal sealed class Uncle(Adventure adventure)
{
    private const int Down = 1, Left = 2, Lying = 3;    // (how the game draws him)

    private ModImage _sword, _shield;

    /// <summary>One appeared: how Link's sword and shield look now.</summary>
    public void Appeared(SpriteArgs e)
    {
        if (e.Sprite.GameType != SpriteId.UncleAndPriest) return;
        (Game.Rules.World.UncleHasSword, Game.Rules.World.UncleHasShield) = (!adventure.IsPlus, !adventure.IsPlus);
        (_sword, _shield) = (PictureOf(Treasure.Sword), PictureOf(Treasure.Shield));
    }

    private static ModImage PictureOf(Treasure treasure) => Gift.BestOf(treasure) is { } gift ? Game.Items.ReceiptIcon(gift.Receipt) : null;

    public void Update()
    {
        if (!adventure.IsPlus || !Game.World.IsIndoors) return;
        foreach (var uncle in Game.Actors.OfType<Sprite>())
            if (uncle.GameType == SpriteId.UncleAndPriest && uncle.State == SpriteState.Active) Draw(uncle);
    }

    // The same places as the game's own table has them at: a sword points down beside him, or to the left as he walks there.
    private void Draw(Sprite uncle)
    {
        int step = Game.Memory.Get_sprite_graphics(uncle.Slot) & 1;
        switch (Game.Memory.Get_sprite_D(uncle.Slot))
        {
            case Down:
                Put(_shield, uncle, 1, 10 - step);
                Put(_sword, uncle, 14, 12 + step, 180);
                break;
            case Left:
                Put(_shield, uncle, 2, 7 + step);
                Put(_sword, uncle, 1 - 2 * step, 12 - step, -90);
                break;
            case Lying when step == 0:    // (once he has handed them over, he has none)
                Put(_shield, uncle, -2, -9);
                Put(_sword, uncle, 19, -4, 180);
                break;
        }
    }

    // The picture's middle goes there, from the sprite's place.
    private static void Put(ModImage picture, Sprite uncle, int x, int y, double angle = 0)
    {
        if (picture == null) return;
        Game.Graphics.DrawWorld(picture, 0, uncle.X + x - picture.Width / 2, uncle.Y + y - picture.Height / 2, new PictureStyle { Angle = angle, InFront = true });
    }
}
