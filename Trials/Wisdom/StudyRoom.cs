using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>The keeper's study: the big chest, and a book with the last hint.</summary>
internal sealed class StudyRoom : PlainRoom
{
    private const int ChestX = 112, ChestY = 96, BookX = 48, BookY = 96;
    private const string Book = "The keeper's book:\n\"Five, three and four\nthey hold. Three, two\nand one they ask.\"";

    private readonly Func<bool> _give;
    private readonly string _deed;

    public StudyRoom(Temple temple, RoomId id, string deed, Func<bool> give) : base(temple, id, 256, 224, 64)
    {
        (_deed, _give) = (deed, give);
        Way = AddFoot();
        Things.Add(new Thing(ChestX + 8, ChestY + 8, Open));
        Things.Add(new Thing(BookX, BookY, () => Temple.Hint(Book)));
    }

    public Way Way { get; }

    private void Open()
    {
        if (Temple.HasDone(_deed) || Game.Link.Facing != Facing.Up || !_give()) return;
        Temple.Do(_deed);
        Game.Sound.PlayEffect(SoundEffect.ChestOpen);
    }

    protected override void Lay()
    {
        base.Lay();
        Set(ChestX, ChestY, 32, 24, TileBehavior.Solid);
        Set(BookX, BookY, 16, 16, TileBehavior.Solid);
    }

    protected override void Paint(Canvas picture)
    {
        base.Paint(picture);
        foreach (int x in (int[])[24, 64, 160, 200]) Props.Shelf(picture, x, Floor - 34);
        Props.Lectern(picture, BookX, BookY);
        picture.Fill(ChestX - 8, ChestY - 6, 48, 40, Canvas.Deep);
        picture.Beam(ChestX - 8, ChestY + 30, 48, 4);
        picture.Fill(ChestX - 6, ChestY - 4, 44, 34, Canvas.Stone);
    }

    public override void Draw()
    {
        base.Draw();
        Temple.Draw(Props.BigChest, WorldX(ChestX), WorldY(ChestY), Temple.HasDone(_deed) ? 1 : 0);
    }
}
