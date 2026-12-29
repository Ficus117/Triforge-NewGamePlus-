using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The sword, spear and knife soldiers together. Unaware of Link they patrol; a scout sees him first and calls the others; they
/// come in a wedge, hold a ring around him, and strike by turns from their weapons' length. Nobody stays where Link stands.
/// </summary>
internal sealed class SoldierSquad : Squad
{
    public const int Ring = 48;                                   // (pixels from Link)
    private const int ScoutSight = 176, OtherSight = 112;
    private const int ScoutCall = 224, OtherCall = 96;            // (how far one's call is heard)
    private const int FightNear = 76, FightFar = 128, SameFight = 80;
    private const int Warned = 24, FlashTime = 24;                // (frames he stands and calls, frames his weapon flashes before he strikes)
    private const int Breath = 60, Between = 20, AfterHit = 45;   // (frames: one's rest, the squad's pause after a turn, and after one that hurt Link)

    private readonly ModImage _mark, _flash;
    private static readonly PictureStyle s_flash = new() { Scale = 1.5, Priority = 3 };
    private readonly Tactic _turn;
    private int _nextTurn;

    public SoldierSquad(ModImage mark, ModImage flash)
    {
        (_mark, _flash) = (mark, flash);
        _turn = new SwordTurn(this).When(IsFree).When(MayStrike);
        Tactics.Add(new Helpless(this));
        Tactics.Add(Tactic.From(me => me.Stand()).When(IsFree).When(me => MindOf(me.Sprite).CallsUntil > Now));
        Tactics.Add(_turn);
        Tactics.Add(Triforge.Api.Tactics.March(Formation.Wedge(), 18, stopAt: Ring + 8, leader: me => me.Is(EnemyId.BlueSwordSoldier))
            .When(IsFree).When(me => !MindOf(me.Sprite).Fights));
        Tactics.Add(Triforge.Api.Tactics.KeepBack(64, 96, 20, inLine: true).When(IsFree).When(HasSpear));
        Tactics.Add(Triforge.Api.Tactics.Surround(20, Ring).When(IsFree));
        AlertFor = 300;
        Idle = new Patrol(this);
        AtOnce = 1;
        Alerted += me =>
        {
            if (me.CalledBy != null || !IsFree(me)) return;
            MindOf(me.Sprite).CallsUntil = Now + Warned;
            me.Sprite.PlaySound(SoundEffect.EnemyAlert);
        };
    }

    /// <summary>Frames played.</summary>
    public int Now { get; private set; }

    /// <summary>How many strike at the same time.</summary>
    public int AtOnce { set => _turn.Most(value); }

    /// <summary>What the squad remembers of a soldier.</summary>
    public sealed class Mind
    {
        public int CallsUntil, FlashesUntil, RestsUntil;
        public bool Thrusts;                              // his weapon is out
        public bool Fights;                               // he is where the fight is: no more marching
        public Sprite Leader;                             // whom he follows on patrol
        public readonly List<(int X, int Y)> Steps = [];  // where he has been
    }

    private static readonly PropertyKey<Mind> s_mind = new("NewGamePlus.Soldier");

    public static Mind MindOf(Sprite soldier)
    {
        if (soldier.Properties.Get(s_mind) is { } mind) return mind;
        soldier.Properties.Set(s_mind, mind = new Mind());
        return mind;
    }

    public static bool HasSpear(Fighter me) => me.Is(EnemyId.GreenSpearSoldier, EnemyId.RedSpearSoldier);

    /// <summary>He is struck back, stunned or frozen: the game's own code has him until that is over.</summary>
    public static bool IsHelpless(Sprite soldier) => soldier.RecoilTimer != 0 || soldier.State == SpriteState.Stunned;

    private static bool IsFree(Fighter me) => !IsHelpless(me.Sprite);

    /// <summary>His body's distance to where it would be in Link's place.</summary>
    public static int Reach(Fighter me) => me.Sprite.DistanceTo(me.Target.X, FootOf(me.Target));

    public static int FootOf(IPlaced one) => one is PlayerCharacter ? one.Y + 8 : one.Y;

    public override void Update(Actor actor)
    {
        if (actor is not Sprite soldier) return;
        bool scout = soldier.GameType == SpriteId.GreenSwordSoldier;
        (Sight, CallRange) = scout ? (ScoutSight, ScoutCall) : (OtherSight, OtherCall);
        if (Game.Memory.link_cape_mode != 0) Sight = 1;    // (nobody sees Link under the cape)
        var (x, y) = (soldier.X, soldier.Y);
        base.Update(actor);
        if (!soldier.Exists || IsHelpless(soldier) || MemberOf(soldier) is not { } me) return;
        var mind = MindOf(soldier);
        if (me.IsAlert || mind.Leader != null) Gait.Show(soldier, soldier.X != x || soldier.Y != y, mind.Thrusts);
    }

    /// <summary>Each frame, after all of them: who is in the fight, where they walked, and the mark over one that calls.</summary>
    public void Tick()
    {
        Now++;
        if (Members.Count == 0) return;
        foreach (var me in Members)
        {
            var mind = MindOf(me.Sprite);
            int far = Reach(me);
            mind.Fights = me.IsAlert && (far <= FightNear || mind.Fights && far <= FightFar);
            if (mind.CallsUntil > Now) Game.Graphics.DrawWorld(_mark, 0, me.Sprite.X + 4, me.Sprite.Y - 26, 3);
            if (mind.FlashesUntil > Now && (mind.FlashesUntil - Now) % 8 >= 3) Flash(me.Sprite);
            Patrol.Remember(me.Sprite, mind);
        }
        foreach (var me in Members)    // (the others of a group fight as soon as its first does)
            if (me.IsAlert && Reach(me) <= FightFar && Members.Any(f => f != me && MindOf(f.Sprite).Fights && f.Sprite.DistanceTo(me.Sprite) <= SameFight))
                MindOf(me.Sprite).Fights = true;
    }

    /// <summary>His weapon flashes: he is about to strike.</summary>
    public void Warns(Fighter me) => MindOf(me.Sprite).FlashesUntil = Now + FlashTime;

    private void Flash(Sprite soldier)
    {
        var (x, y) = Gait.WeaponOf(soldier);
        Game.Graphics.DrawWorld(_flash, 0, x - 6, y - 6, s_flash);
    }

    // One takes a turn when he has rested, the last one's is over, and Link can be hurt.
    private bool MayStrike(Fighter me)
    {
        var mind = MindOf(me.Sprite);
        if (Now < mind.RestsUntil) return false;
        if (me.Tactic == _turn) return true;
        if (!mind.Fights || Now < _nextTurn || me.Sprite.Floor != me.Target.Floor || !me.CanSeeTarget) return false;
        return me.Target is not PlayerCharacter || !LinkWasHurt;
    }

    private static bool LinkWasHurt => Game.Memory.link_incapacitated_timer != 0 || Game.Memory.link_auxiliary_state != 0 || Game.Memory.countdown_for_blink != 0;

    /// <summary>His turn is over, or was taken from him.</summary>
    public void TurnOver(Fighter me)
    {
        MindOf(me.Sprite).RestsUntil = Now + Breath + 7 * me.Sprite.Slot % 30;
        _nextTurn = Now + (LinkWasHurt ? AfterHit : Between);
    }

    // Struck by Link, stunned or frozen: pushed back as in the original game, and no turn for now.
    private sealed class Helpless(SoldierSquad squad) : Tactic
    {
        public override bool GameLook => false;
        public override bool Fits(Fighter me) => IsHelpless(me.Sprite);
        public override void Start(Fighter me) => MindOf(me.Sprite).RestsUntil = squad.Now + Breath;
        public override void Update(Fighter me) => me.Sprite.RunOriginal();
    }
}
