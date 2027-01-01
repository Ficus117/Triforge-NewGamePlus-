using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>The sealed stair: the first room, and the way back to the dam.</summary>
internal sealed class StairRoom : PlainRoom
{
    private const int TileX = 120, TileY = 112, Stone = 16;
    private const string Riddle = "Three basins, one water.\nWhat one loses, another\ngains.";

    private readonly Action _leave;
    private bool _stoodOnIt;

    public StairRoom(Temple temple, RoomId id, Action leave) : base(temple, id, 256, 224, 64)
    {
        _leave = leave;
        Way = AddFoot();
        ToCisterns = AddDoor(112);
    }

    public Way Way { get; }
    public Way ToCisterns { get; }

    public override void Update()
    {
        base.Update();
        if (!Game.World.IsPlaying) return;
        if (LinkY + LinkFeet > Way.Threshold.Y + 4 && Game.Link.Facing == Facing.Down) _leave();
        bool standsOnIt = Math.Abs(LinkX - TileX) < 10 && Math.Abs(LinkY + LinkMiddle - TileY - Stone / 2) < 10;
        if (standsOnIt && !_stoodOnIt) Words.Say(Riddle);
        _stoodOnIt = standsOnIt;
    }

    protected override void Paint(Canvas picture)
    {
        base.Paint(picture);
        Props.Star(picture, TileX, TileY);
        foreach (int x in (int[])[40, 200])
            foreach (int y in (int[])[88, 152]) Props.Pillar(picture, x, y);
    }

    protected override void Lay()
    {
        base.Lay();
        foreach (int x in (int[])[40, 200])
            foreach (int y in (int[])[88, 152]) Set(x, y + 8, 16, 24, TileBehavior.Solid);
    }
}
