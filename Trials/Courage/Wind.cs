using Triforge.Api;
using Triforge.Modding;

namespace NewGamePlus;

/// <summary>The way the wind blows: towards it, a quarter turn from each to the next.</summary>
internal enum Way { North, East, South, West }

internal static class Ways
{
    public static int X(this Way way) => way == Way.East ? 1 : way == Way.West ? -1 : 0;
    public static int Y(this Way way) => way == Way.South ? 1 : way == Way.North ? -1 : 0;
    public static Way Turned(this Way way, int quarters) => (Way)((int)way + quarters & 3);
}

/// <summary>
/// The wind of the room Link is in: it pushes him, bombs, shots and light enemies, and what stands upwind shelters from it. It is a
/// sprite nobody sees: the game moves Link by what a sprite asks for in its turn, as its conveyor belts do.
/// </summary>
internal sealed class Wind : ModSpriteType
{
    /// <summary>Pixels a frame. Link walks 1.5.</summary>
    public const double Air = 0.3, Breeze = 0.5, Gale = 1, Storm = 1.5;

    private const int Streaks = 16, Reach = 44;

    // What the wind takes along, and how much of its speed it gets.
    private static readonly Dictionary<AncillaId, double> s_light = new()
    {
        [AncillaId.Bomb] = 0.7, [AncillaId.Arrow] = 0.6, [AncillaId.Boomerang] = 0.5,
    };
    private static readonly HashSet<SpriteId> s_lightEnemies =
    [
        SpriteId.Keese, SpriteId.Raven, SpriteId.GreenZirro, SpriteId.BlueZirro, SpriteId.BlueArcher, SpriteId.GreenSwordSoldier,
        SpriteId.BlueSwordSoldier, SpriteId.GreenKnifeSoldier, SpriteId.GreenSpearSoldier,
    ];

    private readonly (double X, double Y, double Speed, int Left)[] _streaks = new (double, double, double, int)[Streaks];
    private readonly ModImage _across = Streak(true), _down = Streak(false);
    private readonly Random _random = new(5);    // (only for what is seen)
    private readonly Dictionary<Actor, (double X, double Y)> _rests = new();
    private double _restX, _restY, _dragX, _dragY;

    public override string Id => "Wind";
    public override ActorKind Kind => ActorKind.Effect;
    public override int ContactDamage => 2;    // (none)
    public override bool Untouchable => true;
    public override bool StaysOffScreen => true;

    public Way Way { get; set; }
    public double Force { get; set; }
    public double X => Way.X() * Force;
    public double Y => Way.Y() * Force;

    /// <summary>Tells whether something that stands in the wind's way is at a world pixel.</summary>
    public Func<int, int, bool> Stops { get; set; }

    /// <summary>Nothing stands between Link and the wind.</summary>
    public bool ReachesLink => !IsSheltered(Game.Link.X + 8, Game.Link.Y + 12);

    /// <summary>Something else carries Link this frame, pixels: the back of the serpent, a wall of wind.</summary>
    public void Carry(double x, double y) => (_dragX, _dragY) = (_dragX + x, _dragY + y);

    /// <summary>The wind is there, in the room Link has come into.</summary>
    public void Rise()
    {
        foreach (var old in Game.Actors.OfType<Sprite>().Where(one => one.ModType == this).ToList()) old.Remove();
        (_restX, _restY, _dragX, _dragY) = (0, 0, 0, 0);
        _rests.Clear();
        Spawn(Game.Link.X & ~511, Game.Link.Y & ~511, air => air.AlwaysActive = true);
    }

    public bool IsSheltered(int x, int y)
    {
        if (Stops == null || Force == 0) return false;
        for (int far = 10; far <= Reach; far += 6)
            if (Stops(x - Way.X() * far, y - Way.Y() * far)) return true;
        return false;
    }

    public override void Update(Sprite air)
    {
        (air.X, air.Y) = (Game.Link.X & ~511, Game.Link.Y & ~511);    // (the room's corner: beside Link his own arrows would hit it)
        bool isOnFoot = Game.Link.CurrentMove == null && Game.Link.State is LinkState.Ground or LinkState.StartDash or LinkState.StopDash;
        if (isOnFoot && Force > 0 && ReachesLink) (_dragX, _dragY) = (_dragX + X, _dragY + Y);
        (_restX, _restY) = (_restX + _dragX, _restY + _dragY);
        int dx = (int)_restX, dy = (int)_restY;
        (_restX, _restY, _dragX, _dragY) = (_restX - dx, _restY - dy, 0, 0);
        (Game.Memory.drag_player_x, Game.Memory.drag_player_y) = ((ushort)dx, (ushort)dy);
        if (Force > 0) PushTheLight();
    }

    private void PushTheLight()
    {
        foreach (var thing in Game.Actors.OfType<Ancilla>())
            if (s_light.TryGetValue(thing.Id, out double share) && !(thing.Id == AncillaId.Bomb && thing.Step > 0)) Push(thing, share);
        foreach (var one in Game.Actors.OfType<Sprite>())
            if (one.IsAlive && (one.IsShot || s_lightEnemies.Contains(one.GameType)) && one.ModType == null) Push(one, one.IsShot ? 0.6 : 0.4);
        foreach (var gone in _rests.Keys.Where(one => !one.Exists).ToList()) _rests.Remove(gone);
    }

    private void Push(Actor one, double share)
    {
        if (IsSheltered(one.X + 8, one.Y + 8)) return;
        var (x, y) = _rests.GetValueOrDefault(one);
        (x, y) = (x + X * share, y + Y * share);
        int dx = (int)x, dy = (int)y;
        _rests[one] = (x - dx, y - dy);
        if (Stops?.Invoke(one.X + 8 + dx * 10, one.Y + 8 + dy * 10) == true) return;
        (one.X, one.Y) = (one.X + dx, one.Y + dy);
    }

    /// <summary>Streaks over the whole picture, as fast as the wind is strong.</summary>
    public void Show()
    {
        if (Force == 0) return;
        var (left, top, width, height) = Game.World.View;
        for (int i = 0; i < Streaks; i++)
        {
            var one = _streaks[i];
            if (one.Left <= 0 || one.X < left - 40 || one.X > left + width + 40 || one.Y < top - 40 || one.Y > top + height + 40)
                one = (left + _random.Next(width), top + _random.Next(height), 2.5 + _random.NextDouble() * 2.5, 20 + _random.Next(50));
            (one.X, one.Y, one.Left) = (one.X + X * one.Speed * 1.6, one.Y + Y * one.Speed * 1.6, one.Left - 1);
            _streaks[i] = one;
            double opacity = Math.Min(0.75, one.Left / 20.0) * (Force < Gale ? 0.5 : 0.9);
            Game.Graphics.DrawWorld(Way.X() != 0 ? _across : _down, 0, one.X, one.Y, new PictureStyle { Opacity = opacity, Priority = 3, InFront = true });
        }
    }

    private static ModImage Streak(bool isAcross)
    {
        const int Long = 22;
        var pen = isAcross ? new Pen(Long, 3) : new Pen(3, Long);
        for (int i = 0; i < Long; i++)
        {
            int side = i is > 5 and < 12 ? 0 : 1;
            pen.Dot(isAcross ? i : side, isAcross ? side : i, Recolor.Rgb(248, 248, 255));
        }
        return pen.Done();
    }
}
