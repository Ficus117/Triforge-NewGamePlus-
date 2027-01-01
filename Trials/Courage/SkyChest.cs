using Triforge.Api;

namespace NewGamePlus;

/// <summary>A chest on an island, opened with A from below. The game's own chests are part of a room's tiles, and these rooms have none.</summary>
internal sealed class SkyChest(int cellX, int cellY, Func<bool> give, bool isBig = false) : SkyThing
{
    private const string Opened = "Chest";
    private static readonly ModImage s_shut = Draw(false, false), s_open = Draw(true, false), s_bigShut = Draw(false, true), s_bigOpen = Draw(true, true);

    private bool _isHere;
    private int _falls;

    /// <summary>It is there from the start, or comes once this is so.</summary>
    public Func<bool> IsThere { get; init; } = () => true;

    private int Cells => isBig ? 2 : 1;

    public override void Enter()
    {
        _falls = 0;
        _isHere = IsThere();
        if (_isHere) Stand();
    }

    private void Stand() => Ground.Set(cellX * 2, cellY * 2, Cells * 2, 2, TileBehavior.Solid);

    public override void Update()
    {
        if (!_isHere)
        {
            if (!IsThere()) return;
            (_isHere, _falls) = (true, 40);
            Game.Sound.PlayEffect(SoundEffect.Warp);
            return;
        }
        if (_falls > 0)
        {
            if (--_falls > 0) return;
            Stand();
            Game.Sound.PlayEffect(SoundEffect.Thud);
        }
        if (Room.HasDone(Opened)) return;
        var (x, y) = SkyRoom.Link;
        if (Math.Abs(x - (cellX * 16 + Cells * 8)) > Cells * 8 + 4 || y - (cellY * 16 + 16) is < 2 or > 22 || Game.Link.Facing != Facing.Up) return;
        Game.Link.TellAction(LinkAction.Open);
        if (!ButtonA.IsPressed || !Game.World.IsPlaying || Game.Link.IsCarrying) return;
        if (isBig && !Room.Trial.Trial.Dungeon.HasBigKey)
        {
            Words.Say("You need the big key to open this chest.");
            return;
        }
        if (!give()) return;
        Room.Do(Opened);
        Game.Sound.PlayEffect(SoundEffect.ChestOpen);
    }

    public override void Draw()
    {
        if (!_isHere) return;
        bool isOpen = Room.HasDone(Opened);
        Room.Stand(isBig ? isOpen ? s_bigOpen : s_bigShut : isOpen ? s_open : s_shut, cellX * 16 - 1, cellY * 16 + 16 - _falls * 2);
    }

    private static ModImage Draw(bool isOpen, bool isBig)
    {
        uint wood = isBig ? Recolor.Rgb(72, 112, 184) : Recolor.Rgb(168, 96, 48), light = isBig ? Recolor.Rgb(128, 168, 232) : Recolor.Rgb(216, 144, 80),
            deep = isBig ? Recolor.Rgb(40, 64, 120) : Recolor.Rgb(104, 56, 32), gold = Recolor.Rgb(248, 208, 80), shade = Recolor.Rgb(184, 128, 40);
        int wide = isBig ? 32 : 16, high = isBig ? 22 : 16, lid = high * 2 / 5;
        var pen = new Pen(wide + 2, high + 2).Box(1, 1, wide, high, wood).Box(1, high - 3, wide, 3, deep);
        if (isOpen) pen.Box(1, 1, wide, lid, deep).Box(3, 2, wide - 4, lid, Pen.Dark).Box(1, 1, wide, 1, light);
        else pen.Box(1, 1, wide, 2, light).Box(1, lid, wide, 1, deep).Box(1, lid + 1, wide, 1, gold);
        pen.Box(1, 1, 2, high, gold).Box(wide - 1, 1, 2, high, gold).Box(2, 3, 1, high - 2, shade).Box(wide, 3, 1, high - 2, shade);
        if (!isOpen) pen.Box(wide / 2 - 1, lid - 1, 4, 5, gold).Box(wide / 2, lid + 1, 2, 2, Pen.Dark);
        return pen.Outline().Done();
    }
}
