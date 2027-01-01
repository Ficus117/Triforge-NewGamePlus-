using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>
/// The hall of the basins: the doors of the three with their gauges, two levers, the bell, pots with magic, and the seal in
/// the floor, which opens over the way down once the pearl is found and the water is as it asks.
/// </summary>
internal sealed class HallRoom : PlainRoom
{
    public const string Pearl = "TidePearl", SealOpen = "Seal";

    private const int SealX = 104, SealY = 184, SealSize = 48, BellX = 32, BellY = 200, PotsX = 200, PotsY = 184;
    private const int GaugeUnit = 7, GaugeWidth = 16, GaugeFoot = 98;
    private static readonly (int X, Basin From, Basin Into)[] s_levers = [(80, Basin.North, Basin.West), (160, Basin.West, Basin.East)];

    private readonly Waters _waters;
    private readonly Func<EntranceId> _down;
    private readonly ModImage[] _gauges = new ModImage[3];

    public HallRoom(Temple temple, RoomId id, Waters waters, Func<EntranceId> down) : base(temple, id, 256, 296, 144, 56)
    {
        (_waters, _down) = (waters, down);
        ToCisterns = AddFoot();
        Basins = [AddDoor(32), AddDoor(112), AddDoor(192)];
        Seal = new Way(this, SealX + 8, SealY + 8, Facing.Down).ComesInAt(SealX + 16, SealY + SealSize - 4);
        foreach (var (x, from, into) in s_levers) Things.Add(new Thing(x, Floor - 20, () => BasinRoom.Pull(_waters, from, into)));
        Things.Add(new Thing(BellX, BellY, Ring));
        waters.Changed += ShowWater;
    }

    public Way ToCisterns { get; }
    public IReadOnlyList<Way> Basins { get; }

    /// <summary>The way up from the drain ends here.</summary>
    public Way Seal { get; }

    private void Ring()
    {
        Game.Sound.PlayEffect(SoundEffect.Chime);
        if (_waters.AreAtStart) return;
        _waters.Reset();
        Game.Sound.PlayEffect(SoundEffect.WaterFill);
    }

    private void ShowWater()
    {
        foreach (var basin in Enum.GetValues<Basin>()) _gauges[(int)basin] = Props.Gauge(basin, _waters[basin], _waters.IceIn(basin), GaugeWidth, GaugeUnit);
        if (IsHere) TryTheSeal();
    }

    public override void Entered()
    {
        base.Entered();
        ShowWater();
    }

    private void TryTheSeal()
    {
        if (!Temple.HasDone(Pearl) || Temple.HasDone(SealOpen) || !_waters.FitsTheSeal) return;
        Temple.Do(SealOpen);
        Game.Sound.PlayEffect(SoundEffect.Quake);
        Game.Sound.PlayEffect(SoundEffect.Secret);
    }

    public override void Update()
    {
        base.Update();
        if (!Game.World.IsPlaying || !Temple.HasDone(SealOpen)) return;
        int x = LinkX + LinkWidth / 2 - SealX - SealSize / 2, y = LinkY + LinkMiddle - SealY - SealSize / 2;
        if (Math.Abs(x) < 10 && Math.Abs(y) < 10) Passage.Go(_down(), SoundEffect.StairsDown);
    }

    protected override void Placed()
    {
        for (int i = 0; i < 4; i++) Props.Pot(Id, PotsX + i % 2 * 16, PotsY + i / 2 * 32, RoomSecretKind.FullMagic);
    }

    protected override void Lay()
    {
        base.Lay();
        Set(BellX, BellY, 16, 8, TileBehavior.Solid);
        for (int i = 0; i < 4; i++) Set(PotsX + i % 2 * 16, PotsY + i / 2 * 32, 16, 16, null);
    }

    protected override void Paint(Canvas picture)
    {
        base.Paint(picture);
        foreach (var basin in Enum.GetValues<Basin>())
        {
            int x = Basins[(int)basin].X + Way.Width / 2;
            Props.Gem(picture, x - 3, Floor - 38, Props.ColorOf(basin));
            int foot = GaugeFoot + 4, top = foot - Waters.CapOf(basin) * GaugeUnit - 8;
            picture.Fill(x - GaugeWidth / 2 - 3, top, GaugeWidth + 6, foot - top, Canvas.Ink);
            for (int i = 1; i <= Waters.CapOf(basin); i++) Props.Number(picture, x + GaugeWidth / 2 + 5, GaugeFoot - 1 - i * GaugeUnit, i);
        }
        foreach (var (x, from, into) in s_levers)
        {
            Props.Lever(picture, x, Floor - 20);
            Props.Plaque(picture, x - 5, Floor - 32, Props.ColorOf(from), Props.ColorOf(into));
        }
        Props.Bell(picture, BellX, BellY);
    }

    public override void Draw()
    {
        foreach (var basin in Enum.GetValues<Basin>())
            Temple.Draw(_gauges[(int)basin], WorldX(Basins[(int)basin].X + Way.Width / 2 - GaugeWidth / 2), WorldY(GaugeFoot - Waters.CapOf(basin) * GaugeUnit - 2));
        Temple.Draw(Props.Seal, WorldX(SealX), WorldY(SealY), Temple.HasDone(SealOpen) ? 2 : Temple.HasDone(Pearl) ? 1 : 0);
        base.Draw();
    }
}
