using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>
/// The hanging ice, the second lesson. A sluice fills this cistern or drains it, and the bars before the chest are up only
/// while it is filled. The chest is level with the water Link finds here: he has to keep it there with ice, and the water
/// that comes in then stops under the sheet. It is as it was whenever he comes again.
/// </summary>
internal sealed class IceRoom : PoolRoom
{
    private const int Across = 256, Cap = 3, AtFirst = 1, BrazierX = 40, LeverX = 200;

    private readonly Brazier _brazier;
    private int _level = AtFirst;
    private int? _ice;
    private bool _fills;

    public IceRoom(ModContext context, Temple temple, RoomId id, TrialChest key) : base(temple, id, Across, Cap)
    {
        var pool = new Pool(Side, Across - 2 * Side, Cap, () => _level, () => _ice);
        Pools.Add(pool);
        AddChest(pool, AtFirst, 112, key).IsBarred = () => !_fills && !key.IsOpened;
        _brazier = new Brazier(context, this, BrazierX, South + 8, () => _ice != null, Freeze, Melt);
        Things.Add(new Thing(LeverX, South + 8, Sluice));
    }

    private void Freeze()
    {
        if (_level == 0 || _ice != null) return;
        _ice = _level;
        Game.Sound.PlayEffect(SoundEffect.IceRod);
        Flow();
    }

    private void Melt()
    {
        if (_ice == null) return;
        _ice = null;
        if (_fills) _level = Cap;    // (what the sheet held down comes up)
        Game.Sound.PlayEffect(SoundEffect.Flame);
        Flow();
    }

    private void Sluice()
    {
        _fills = !_fills;
        _level = _fills ? _ice ?? Cap : 0;
        Game.Sound.PlayEffect(SoundEffect.Switch);
        Game.Sound.PlayEffect(_fills ? SoundEffect.DoorOpen : SoundEffect.DoorShut);
        Flow();
    }

    public override void Entered()
    {
        (_level, _ice, _fills) = (AtFirst, null, false);
        base.Entered();
    }

    protected override void Lay()
    {
        base.Lay();
        Set(BrazierX, South + 8, 16, 16, TileBehavior.Solid);
        Set(LeverX, South + 8, 16, 16, TileBehavior.Solid);
    }

    protected override void Paint(Canvas picture)
    {
        base.Paint(picture);
        _brazier.Paint(picture);
        Props.Sluice(picture, LeverX, South + 8);
    }

    public override void Draw()
    {
        base.Draw();
        _brazier.Draw();
        Temple.Draw(Props.Handle, WorldX(LeverX), WorldY(South + 4), _fills ? 1 : 0);
    }
}
