using Triforge.Api;
using Triforge.Modding;

namespace NewGamePlus;

/// <summary>Link in the air: lifted by an updraft, gliding with the wind, or carried up to another room.</summary>
internal sealed class Flight
{
    private const double LiftSpeed = 2.6, Highest = 46, Steering = 0.8, WindShare = 1.3, GlideFall = -0.12, Gravity = 0.15, ToAnotherRoom = 110, DropFrom = 100;
    private const int Side = 32, ThrowFrames = 48, Longest = 300, ComesDown = 7;

    private readonly TrialOfCourage _trial;
    private readonly LinkMove _glide, _drop, _throw;
    private (double X, double Y) _thrown;
    private bool _drops;
    private Updraft _from;
    private (SkyRoom Room, int X, int Y)? _up;
    private int _overGround;

    public Flight(ModContext context, TrialOfCourage trial)
    {
        _trial = trial;
        _glide = context.AddMove("glide");
        _glide.Untouchable = true;
        _glide.Started = move =>
        {
            (move.Rise, move.Gravity, _overGround) = (LiftSpeed, 0, 0);
            Game.Sound.PlayEffect(SoundEffect.BigFlap);
        };
        _drop = context.AddMove("drop");
        _drop.Untouchable = true;
        _drop.Started = move =>
        {
            (move.Height, move.Rise) = (DropFrom, -1);
            Game.Sound.PlayEffect(SoundEffect.Fall);
        };
        _drop.Moving = move => (move.Pose, move.PoseStep, move.SpeedX, move.SpeedY) = (BodyPose.HoldingUpBothHands, 0, 0, 0);
        _drop.Ended = (_, _) => Game.Sound.PlayEffect(SoundEffect.Land);
        _throw = context.AddMove("throw");
        _throw.Untouchable = true;
        _throw.WhileDashing = true;
        _throw.Started = move => move.Rise = Gravity * ThrowFrames / 2;
        _throw.Moving = move => (move.Pose, move.PoseStep, move.SpeedX, move.SpeedY) = (BodyPose.Recoiling, 0, _thrown.X, _thrown.Y);
        _glide.Moving = Move;
        _glide.Ended = (_, how) =>
        {
            if (how == LinkMoveEnd.Landed) Game.Sound.PlayEffect(SoundEffect.Land);
        };
    }

    /// <summary>An updraft lifts him.</summary>
    public void Lift(Updraft from)
    {
        (_from, _up) = (from, null);
        _glide.Start();
    }

    /// <summary>Up, out of the picture, into another room.</summary>
    public void RiseTo((SkyRoom, int, int) where)
    {
        (_from, _up) = (null, where);
        _glide.Start();
    }

    /// <summary>He is thrown to a place of this room, pixels.</summary>
    public void Throw(int x, int y)
    {
        var (fromX, fromY) = SkyRoom.Link;
        _thrown = ((x - fromX) / (double)ThrowFrames, (y - fromY) / (double)ThrowFrames);
        Game.Link.CurrentMove?.End();
        _throw.Start();
    }

    /// <summary>He fell: into this room, at these cells, out of the air.</summary>
    public void Fall(SkyRoom room, int x, int y)
    {
        _drops = true;
        _trial.Trial.Move(room.Id, x, y);
    }

    /// <summary>The room he came into is ready.</summary>
    public void Arrive()
    {
        _trial.Trial.Settle();
        if (_drops) _drop.Start();
        _drops = false;
    }

    /// <summary>For a saved state: where he is carried up to.</summary>
    public string Keep() => _glide.IsRunning && _up is { } up ? $"{_trial.Rooms.IndexOf(up.Room)},{up.X},{up.Y}" : "";

    public void Recall(string kept)
    {
        (_from, _up, _drops) = (null, null, false);
        if (kept.Split(',').Select(one => int.TryParse(one, out int number) ? number : -1).ToArray() is [>= 0 and var room, var x, var y]) _up = (_trial.Rooms[room], x, y);
    }

    private void Move(LinkMove move)
    {
        (move.Pose, move.PoseStep) = (BodyPose.HoldingUpBothHands, 0);
        if (_up is { } up)
        {
            (move.SpeedX, move.SpeedY) = (0, 0);
            move.Rise = Math.Min(5, move.Rise + 0.05);
            if (move.Height < ToAnotherRoom) return;
            move.End();
            _trial.Trial.Move(up.Room.Id, up.X, up.Y);
            return;
        }
        var wind = _trial.Wind;
        (move.SpeedX, move.SpeedY) = (wind.X * WindShare + move.HeldX * Steering, wind.Y * WindShare + move.HeldY * Steering);
        if (move.Height < Highest && move.Frame < 30) return;
        var (x, y) = SkyRoom.Link;
        // the sky goes on past the room's side, the islands don't
        if (x < Side && move.SpeedX < 0 || x > 512 - Side && move.SpeedX > 0) move.SpeedX = 0;
        if (y < Side && move.SpeedY < 0 || y > 512 - Side && move.SpeedY > 0) move.SpeedY = 0;
        bool isOver = !Ground.IsPit(x, y - 3) && !Ground.IsSolid(x, y - 3) && _from?.Holds(x, y) != true;
        _overGround = isOver ? _overGround + 1 : 0;
        bool comesDown = _overGround > ComesDown || move.Frame > Longest;
        move.Gravity = comesDown ? Gravity : 0;
        if (!comesDown) move.Rise = Math.Max(GlideFall, move.Rise - 0.2);
    }
}

/// <summary>
/// The Gale Feather: a leap. Three tiles in still air, five with a gale behind, one against it. It crosses gaps and pits, no
/// walls and no ledges, and he can't strike while he is in the air. It works everywhere in a New Game +.
/// </summary>
internal sealed class GaleFeather : ModItemType
{
    private const double Rise = 2.5, Speed = 1.75;
    private static readonly ModImage s_icon = Draw();

    private readonly LinkMove _leap;
    private (int X, int Y) _way;

    public GaleFeather(ModContext context, Func<(double X, double Y)> wind)
    {
        _leap = context.AddMove("leap");
        _leap.WhileDashing = true;
        _leap.Started = move =>
        {
            move.Rise = Rise;
            _way = (move.HeldX, move.HeldY);
            Game.Sound.PlayEffect(SoundEffect.Swish);
        };
        _leap.Moving = move =>
        {
            var (x, y) = wind();
            double share = _way.X != 0 && _way.Y != 0 ? Math.Sqrt(0.5) : 1;
            (move.SpeedX, move.SpeedY) = (_way.X * Speed * share + x, _way.Y * Speed * share + y);
            (move.Pose, move.PoseStep) = (BodyPose.Walking, 2);
        };
        _leap.Ended = (_, how) =>
        {
            if (how == LinkMoveEnd.Landed) Game.Sound.PlayEffect(SoundEffect.Land);
        };
    }

    public override string Id => "GaleFeather";
    public override string Name => "GALE    FEATHER ";
    public override ModImage Icon => s_icon;
    public override int Cooldown => 4;
    public bool IsLeaping => _leap.IsRunning;

    public override void Use(ItemUse use) => _leap.Start();

    private static ModImage Draw()
    {
        uint white = Recolor.Rgb(240, 248, 255), blue = Recolor.Rgb(136, 192, 240), deep = Recolor.Rgb(64, 120, 200), quill = Recolor.Rgb(248, 216, 120);
        // broad and bent, its barbs split on one side, the quill bare at its foot
        return new Pen(16, 16).Shape(blue, (14.5, 1), (14, 7), (10, 11), (5, 12), (7, 8), (10, 4)).Shape(white, (14.5, 1), (9, 1.5), (4, 5), (2.5, 9), (5, 12), (7, 8), (10, 4))
            .Line(4, 5, 7, 7, 1, blue).Line(7, 2.5, 9, 5, 1, blue).Line(13.5, 8, 9, 7, 1, deep).Line(11, 11, 7, 10, 1, deep).Line(13, 2, 9, 6, 1, quill).Line(9, 6, 5, 11, 1, quill).Line(5, 11, 2, 14, 1, quill).Outline().Done();
    }
}
