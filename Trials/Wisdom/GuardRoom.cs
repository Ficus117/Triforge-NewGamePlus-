using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>
/// The drowned guard: three waves of enemies, and the floor floods for the second and drains for the third. Link has three
/// islands to fight from. The bars fall behind him, and rise when all are beaten; the chest with the big key comes then.
/// </summary>
internal sealed class GuardRoom : PlainRoom
{
    public const string Beaten = "Guard";

    private const int Wall = 64, FlowFrames = 60, Pause = 50, Near = 200, Landing = 32;
    private static readonly RoomArea[] s_islands = [new(96, 64, 64, 48), new(32, 136, 48, 40), new(176, 136, 48, 40)];

    // What comes, and where. The second wave swims.
    private static readonly (EnemyId Id, int X, int Y)[][] s_waves =
    [
        [(EnemyId.Stalfos, 48, 112), (EnemyId.Stalfos, 192, 112), (EnemyId.Stalfos, 72, 184), (EnemyId.Stalfos, 168, 184)],
        [(EnemyId.Hover, 88, 128), (EnemyId.Hover, 152, 128), (EnemyId.Hover, 120, 176), (EnemyId.Kyameron, 120, 144)],
        [(EnemyId.BallAndChainTrooper, 64, 112), (EnemyId.BallAndChainTrooper, 176, 112), (EnemyId.Stalfos, 120, 184)],
    ];

    private readonly Foes _foes;
    private readonly WaterPicture _water;
    private int _wave = -1, _wait;
    private double _depth;    // (of the flood: 0 dry, 1 deep)

    public GuardRoom(Temple temple, RoomId id, TrialChest key) : base(temple, id, 256, 272, Wall)
    {
        Way = AddFoot(Lock.Bars);
        key.PutIn(this, 120, 72, () => Game.Link.Facing == Facing.Up);
        key.IsHidden = () => !temple.HasDone(Beaten);
        _foes = new Foes(this);
        _water = new WaterPicture(Width - 2 * Side);
    }

    public Way Way { get; }
    private int South => Height - Foot - Landing;
    private bool IsFlood => _wave == 1;

    public override void Entered()
    {
        _foes.Forget();
        (_wave, _wait, _depth, Way.IsRaised) = (-1, 0, 0, true);
        base.Entered();
    }

    public override void Update()
    {
        base.Update();
        if (Temple.HasDone(Beaten) || !Game.World.IsPlaying) return;
        if (_wave < 0)
        {
            if (LinkY > Near) return;
            Move(Way, up: false);
            (_wave, _wait) = (0, Pause);
        }
        double deep = IsFlood && !_foes.AreBeaten ? 1 : 0;
        if (_depth != deep) Flow(deep);
        else if (_foes.AreBeaten) Next();
        else if (_wait > 0 && --_wait == 0) foreach (var (foe, x, y) in s_waves[_wave]) _foes.Call(foe, x, y);
    }

    private void Next()
    {
        _foes.Forget();
        if (++_wave < s_waves.Length)
        {
            _wait = Pause;
            return;
        }
        Temple.Do(Beaten);
        Game.Sound.PlayEffect(SoundEffect.Secret);
        Move(Way, up: true);
        Rule();
    }

    private void Flow(double to)
    {
        if (_depth is 0 or 1) Game.Sound.PlayEffect(to > _depth ? SoundEffect.WaterFill : SoundEffect.WaterDrain);
        _depth = to > _depth ? Math.Min(1, _depth + 1.0 / FlowFrames) : Math.Max(0, _depth - 1.0 / FlowFrames);
        if (_depth != to) return;
        Rule();
        bool swims = UnderLink == TileBehavior.DeepWater;
        if (swims && Game.Link.State == LinkState.Ground) Swimmer.Float();
        else if (!swims && Game.Link.State == LinkState.Swimming) Swimmer.Stand();
    }

    protected override void Lay()
    {
        base.Lay();
        if (_depth < 1) return;
        Set(Side, Wall, Width - 2 * Side, South - Wall, TileBehavior.DeepWater);
        foreach (var island in s_islands) Set(island.X, island.Y, island.Width, island.Height - 8, TileBehavior.Floor);
    }

    protected override void Paint(Canvas picture)
    {
        base.Paint(picture);
        picture.Beam(Side, South - 2, Width - 2 * Side, 4);
        foreach (var island in s_islands) picture.Fill(island.X, island.Y, island.Width, island.Height, Canvas.Deep);
    }

    public override void Draw()
    {
        if (_depth > 0) _water.Draw(ice: false, WorldX(Side), WorldY(Wall), WorldY(South), _depth);
        for (int i = 0; i < s_islands.Length; i++) Temple.Draw(i == 0 ? Props.WideIsland : Props.Island, WorldX(s_islands[i].X), WorldY(s_islands[i].Y));
        base.Draw();
    }
}
