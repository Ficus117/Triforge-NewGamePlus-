using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>
/// The two cisterns, the first lesson: one lever lets the water of the one into the other, and Link gets onto the ledge the
/// new height reaches. Done once, it stays so.
/// </summary>
internal sealed class CisternRoom : PoolRoom
{
    private const int Across = 256, Wide = 104, Full = 2;
    private const string Poured = "Cisterns";

    private readonly Ledge _lever;

    public CisternRoom(Temple temple, RoomId id) : base(temple, id, Across, Full)
    {
        var left = new Pool(Side, Wide, Full, () => temple.HasDone(Poured) ? 0 : Full, () => null);
        var right = new Pool(Across - Side - Wide, Wide, Full, () => temple.HasDone(Poured) ? Full : 0, () => null);
        Pools.AddRange([left, right]);
        _lever = AddLever(left, Full, 48, Pour);
        ToHall = AddDoor(right, Full, 176);
    }

    public Way ToHall { get; }

    private void Pour()
    {
        Game.Sound.PlayEffect(SoundEffect.Switch);
        if (Temple.HasDone(Poured)) return;
        Temple.Do(Poured);
        Flow();
    }

    protected override void Paint(Canvas picture)
    {
        base.Paint(picture);
        Props.Lever(picture, _lever.X + 8, LineOf(Full) - Ledge.Depth - Ledge.Arch + 4);
    }
}
