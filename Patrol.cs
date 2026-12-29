using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// Soldiers who know nothing of Link: each goes his own way as in the original game, but those who only wander about and have
/// another near them follow him in a column.
/// </summary>
internal sealed class Patrol(SoldierSquad squad) : Behavior
{
    private const int Company = 80, LostAt = 128, Longest = 3;     // (pixels to the one he follows; followers of one)
    private const int StepsKept = 24, StepLength = 4, Space = 20;
    private const int Touch = 24;                                  // (so near, he notices Link under the cape too)
    private const int Notices = 3;                                 // (the game's: from this state on a soldier goes after Link)
    private const int LooksAround = 0, Pause = 32;

    public override void Update(Actor actor)
    {
        var me = (Sprite)actor;
        var mind = SoldierSquad.MindOf(me);
        if (SoldierSquad.IsHelpless(me) || !Wanders(me)) { me.RunOriginal(); return; }
        mind.Leader = LeaderFor(me, mind);
        if (mind.Leader == null) me.RunOriginal();
        else Follow(me, mind);
        if (me.Exists && Game.Memory.sprite_ai_state[me.Slot] >= Notices) Notice(me);
    }

    // The game has soldiers notice Link as far as the picture goes. Here each sees as far as his kind does.
    private void Notice(Sprite me)
    {
        if (me.DistanceTo(Game.Link) <= Math.Max(squad.Sight, Touch)) squad.Alert(me.X, me.Y, 0);
        else (Game.Memory.sprite_ai_state[me.Slot], Game.Memory.sprite_delay_main[me.Slot]) = (LooksAround, Pause);
    }

    // The sword soldiers. (The green spear soldier always runs at Link, the knife soldier has a way of his own.)
    private static bool Wanders(Sprite me) => me.GameType is SpriteId.BlueSwordSoldier or SpriteId.GreenSwordSoldier or SpriteId.RedSpearSoldier;

    // (a soldier with a beat of his own keeps to it)
    private static bool HasBeat(Sprite me) => Game.Memory.sprite_subtype[me.Slot] != 0;

    private static int Rank(Sprite one) => (HasBeat(one) ? 0 : one.GameType == SpriteId.BlueSwordSoldier ? 100 : 200) + one.Slot;

    private Sprite LeaderFor(Sprite me, SoldierSquad.Mind mind)
    {
        if (HasBeat(me)) return null;
        if (mind.Leader is { } old && Leads(old) && Rank(old) < Rank(me) && old.DistanceTo(me) <= LostAt) return old;
        return squad.Members.Select(f => f.Sprite)
            .Where(s => s != me && Leads(s) && Rank(s) < Rank(me) && s.DistanceTo(me) <= Company && Followers(s).Count() < Longest && me.CanSee(s))
            .MinBy(Rank);
    }

    private static bool Leads(Sprite one) => Squad.MemberOf(one) is { IsAlert: false } && Wanders(one) && SoldierSquad.MindOf(one).Leader == null;

    private IEnumerable<Sprite> Followers(Sprite leader) =>
        squad.Members.Select(f => f.Sprite).Where(s => SoldierSquad.MindOf(s).Leader == leader).OrderBy(Rank);

    // In his leader's steps, each behind the one before.
    private void Follow(Sprite me, SoldierSquad.Mind mind)
    {
        (Game.Memory.sprite_ai_state[me.Slot], Game.Memory.sprite_delay_main[me.Slot]) = (LooksAround, Pause);
        me.RunOriginal(move: false);
        if (!me.Exists) return;
        var steps = SoldierSquad.MindOf(mind.Leader).Steps;
        int behind = (1 + Followers(mind.Leader).TakeWhile(s => s != me).Count()) * Space;
        if (steps.Count < behind / StepLength + 1)
        {
            if (me.DistanceTo(mind.Leader) >= behind) me.WalkTo(mind.Leader.X, mind.Leader.Y, 10);
            else Stand(me, mind.Leader);
            return;
        }
        var (x, y) = steps[^(1 + behind / StepLength)];
        int off = me.DistanceTo(x, y);
        if (off <= 3) Stand(me, mind.Leader);
        else me.WalkTo(x, y, Math.Clamp(6 + off / 2, 8, 18));
        me.HeadDirection = Game.Memory.sprite_D[me.Slot];
    }

    private static void Stand(Sprite me, Sprite leader)
    {
        me.Stop();
        me.Facing = leader.Facing;
    }

    /// <summary>Where one walked, a place every few pixels.</summary>
    public static void Remember(Sprite one, SoldierSquad.Mind mind)
    {
        var steps = mind.Steps;
        int gone = steps.Count == 0 ? StepLength : one.DistanceTo(steps[^1].X, steps[^1].Y);
        if (gone < StepLength) return;
        if (gone > 2 * Space) steps.Clear();    // (set down elsewhere)
        steps.Add((one.X, one.Y));
        if (steps.Count > StepsKept) steps.RemoveAt(0);
    }
}
