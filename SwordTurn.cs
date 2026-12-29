using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// One soldier's turn: he takes his place, stops and draws back with a flash on his weapon, lunges to his weapon's length from
/// Link and stands there a moment; the ring has him back then. A spear charges along a straight line from farther out; a knife goes
/// for Link's back first.
/// </summary>
internal sealed class SwordTurn(SoldierSquad squad) : Tactic
{
    private const int Warning = 30, Recovery = 14, LongestWay = 110, LongestStrike = 60;    // (frames)
    private const int SwordFrom = 44, KnifeFrom = 36, SpearFrom = 72, Touching = 11, Body = 16;    // (pixels)
    private const int FromSide = 14, FromAbove = 9, FromBelow = 25;    // (his weapon's end, from his feet)
    private const int TouchesHigher = 10;    // (a small body meets Link's higher up than at his feet)
    private const int Walk = 22, Lunge = 34, Charge = 40, StepBack = 22;                  // (1/16 pixel a frame)
    private const int LongestAim = 104;

    // A giant stands farther off, a tiny one nearer.
    private static int Off(Fighter me, int pixels) => pixels + Grown(me, FromSide);

    private static int Grown(Fighter me, int pixels) => (int)Math.Round((me.Sprite.ActiveScale - 1) * pixels);

    // What his weapon's end is nearer to him. (Triforge draws a giant's weapon larger, and has it hurt Link where it would be at the game's size.)
    private static int Shrunk(Fighter me, int pixels) => me.Sprite.ActiveScale < 1 ? Grown(me, pixels) : 0;

    private enum Step { TakePlace, Warn, Strike, Stay }

    private sealed class Turn
    {
        public Step Step;
        public int Time;
        public double X, Y;     // the way he strikes
        public (int X, int Y) From;
        public double Way;      // how far, in pixels
        public int Nearest;     // to Link
        public int Stopped;     // frames something holds him up
        public Facing Facing;
    }

    public override void Stop(Fighter me)
    {
        SoldierSquad.MindOf(me.Sprite).Thrusts = false;
        squad.TurnOver(me);
    }

    public override void Update(Fighter me)
    {
        var turn = me.Data<Turn>();
        turn.Time++;
        SoldierSquad.MindOf(me.Sprite).Thrusts = turn.Step is Step.Strike or Step.Stay;
        switch (turn.Step)
        {
            case Step.TakePlace: TakePlace(me, turn); break;
            case Step.Warn: Warn(me, turn); break;
            case Step.Strike: Strike(me, turn); break;
            default:
                me.Sprite.Stop();
                me.Sprite.Facing = turn.Facing;
                if (turn.Time > Recovery) squad.TurnOver(me);
                break;
        }
    }

    private static void Next(Turn turn, Step step) => (turn.Step, turn.Time) = (step, 0);

    private void TakePlace(Fighter me, Turn turn)
    {
        int x = me.Target.X, y = SoldierSquad.FootOf(me.Target), dx = me.Sprite.X - x, dy = me.Sprite.Y - y, far = SoldierSquad.Reach(me);
        bool there;
        (int X, int Y) place;
        if (SoldierSquad.HasSpear(me))
        {
            if (turn.Time == 1) turn.Facing = LineFor(me);
            var (ax, ay) = turn.Facing.Step();
            place = LineTo(me, turn.Facing);
            there = (ax == 0 ? Math.Abs(me.Sprite.X - place.X) : Math.Abs(me.Sprite.Y - place.Y)) <= 3 &&
                dx * ax + dy * ay < 0 && far >= SpearFrom / 2 && far <= LongestAim;
        }
        else if (me.Is(EnemyId.GreenKnifeSoldier) && me.Target is Actor link)
        {
            var (ax, ay) = link.Facing.Step();
            int from = Off(me, KnifeFrom);
            there = dx * ax + dy * ay < -far * 0.7 && far <= from + 12;
            place = (x - ax * from, y - ay * from);
        }
        else
        {
            int from = Off(me, SwordFrom);
            there = far <= from + 12;
            place = far == 0 ? (x, y - from) : (x + dx * from / far, y + dy * from / far);
        }
        if (there && me.CanSeeTarget)
        {
            Next(turn, Step.Warn);
            Warn(me, turn);
        }
        else if (turn.Time > LongestWay || me.GoTo(place.X, place.Y, Walk, 30) == WalkState.NoWay && turn.Time > 20) squad.TurnOver(me);
        else me.Face();
    }

    // Where a spear's charge at Link begins, going that way.
    private static (int X, int Y) LineTo(Fighter me, Facing way)
    {
        var (ax, ay) = way.Step();
        var (hx, hy) = Held(me, way);
        int x = me.Target.X - ax * SpearFrom, y = SoldierSquad.FootOf(me.Target) - ay * SpearFrom;
        return me.Sprite.CanStandAt(x + hx, y + hy) ? (x + hx, y + hy) : (x, y);
    }

    // The nearest of the four lines on which nobody is in his way.
    private static Facing LineFor(Fighter me)
    {
        var lines = new[] { Facing.Up, Facing.Down, Facing.Left, Facing.Right }.OrderBy(way => LineTo(me, way) is var (x, y) ? me.Sprite.DistanceTo(x, y) : 0).ToList();
        foreach (var way in lines)
        {
            var (x, y) = LineTo(me, way);
            var (ax, ay) = way.Step();
            bool taken = me.Others.Any(o => (o.Sprite.X - x) * ax + (o.Sprite.Y - y) * ay is > 0 and < SpearFrom &&
                Math.Abs((o.Sprite.X - x) * ay + (o.Sprite.Y - y) * ax) < Body);
            if (!taken && me.Sprite.CanStandAt(x, y)) return way;
        }
        return lines[0];
    }

    // He draws back a little, his weapon flashes, and then he strikes at where Link is now.
    private void Warn(Fighter me, Turn turn)
    {
        if (turn.Time <= 1)
        {
            me.Face();
            squad.Warns(me);
        }
        int far = SoldierSquad.Reach(me);
        if (far < Off(me, SwordFrom) && turn.Time < Warning - 8) Away(me, StepBack / 2);
        else me.Stand();
        if (turn.Time < Warning) return;
        if (far > LongestAim || !me.CanSeeTarget) { squad.TurnOver(me); return; }
        Aim(me, turn);
        Next(turn, Step.Strike);
        me.Sprite.PlaySound(SoundEffect.Swish);
    }

    // The way to the place beside Link from where his weapon just reaches him.
    private static void Aim(Fighter me, Turn turn)
    {
        turn.Facing = me.Sprite.FacingToward(me.Target);
        turn.From = (me.Sprite.X, me.Sprite.Y);
        var (ax, ay) = turn.Facing.Step();
        bool spear = SoldierSquad.HasSpear(me), knife = me.Is(EnemyId.GreenKnifeSoldier);
        int length = turn.Facing switch { Facing.Down => 15 + Shrunk(me, FromAbove), Facing.Up => 20 + Shrunk(me, FromBelow), _ => 20 + Shrunk(me, FromSide) };
        int touching = Touching + Grown(me, Touching);
        var (dx, dy) = From(me, turn.Facing, length, Held(me, turn.Facing));
        // (a knife is that short; and in a narrow passage a weapon at one's side goes past Link: then he runs against him)
        bool beside = !me.Sprite.CanStandAt(me.Sprite.X + (int)dx, me.Sprite.Y + (int)dy) || spear && Math.Abs(ax == 0 ? dx : dy) > 4;
        if (knife || beside) (dx, dy) = From(me, turn.Facing, touching, (0, Shrunk(me, TouchesHigher)));
        turn.Nearest = knife || beside ? 0 : touching;
        if (spear) (dx, dy) = (dx * Math.Abs(ax), dy * Math.Abs(ay));
        double far = Math.Sqrt(dx * dx + dy * dy);
        if (far < 1) (dx, dy, far) = (ax, ay, 1);
        int speed = spear ? Charge : Lunge;
        (turn.X, turn.Y) = (dx * speed / far, dy * speed / far);
        turn.Way = far;
    }

    // From him to the place that far before Link.
    private static (double X, double Y) From(Fighter me, Facing way, int length, (int X, int Y) held)
    {
        var (ax, ay) = way.Step();
        return (me.Target.X + held.X - ax * length - me.Sprite.X, SoldierSquad.FootOf(me.Target) + held.Y - ay * length - me.Sprite.Y);
    }

    // Where a soldier has to be to have his weapon's end in line with Link, who has it at one side: from right over, under or beside him.
    private static (int X, int Y) Held(Fighter me, Facing facing)
    {
        var (x, y) = facing switch { Facing.Down => (9, 0), Facing.Up => (-5, 0), _ => (0, -4) };
        return (x + Shrunk(me, x), y + Shrunk(me, y));
    }

    private static void Strike(Fighter me, Turn turn)
    {
        (me.Sprite.VelocityX, me.Sprite.VelocityY) = ((int)Math.Round(turn.X), (int)Math.Round(turn.Y));
        me.Sprite.Facing = turn.Facing;
        var (x, y) = (me.Sprite.X, me.Sprite.Y);
        me.Sprite.Step();
        turn.Stopped = me.Sprite.X == x && me.Sprite.Y == y ? turn.Stopped + 1 : 0;
        if (turn.Stopped > 2 || turn.Time >= LongestStrike || me.Sprite.DistanceTo(turn.From.X, turn.From.Y) >= turn.Way || SoldierSquad.Reach(me) <= turn.Nearest)
            Next(turn, Step.Stay);
    }

    // Away from Link, his face to him.
    private static void Away(Fighter me, int speed)
    {
        int x = me.Target.X, y = SoldierSquad.FootOf(me.Target), dx = me.Sprite.X - x, dy = me.Sprite.Y - y;
        double far = Math.Sqrt(dx * dx + dy * dy);
        if (far < 1)
        {
            var (ax, ay) = me.Sprite.Facing.Step();
            (dx, dy, far) = (-ax, -ay, 1);
        }
        me.GoTo(x + (int)(dx * (SoldierSquad.Ring + 8) / far), y + (int)(dy * (SoldierSquad.Ring + 8) / far), speed);
        me.Face();
    }
}
