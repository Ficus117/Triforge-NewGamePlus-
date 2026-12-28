using Triforge.Api;

namespace NewGamePlus;

/// <summary>Every enemy is an elite: more health, quicker, in darker and redder colors, and the soldiers fight together.</summary>
internal sealed class Elites
{
    private const int GameSpeed = 100, EliteSpeed = 125;
    private const int NeverHurt = 255, Most = 250;    // (health: a byte, 255 is an enemy nothing hurts)

    private static readonly EnemyId[] s_swords =
        [EnemyId.GreenSwordSoldier, EnemyId.BlueSwordSoldier, EnemyId.GreenSpearSoldier, EnemyId.RedSpearSoldier, EnemyId.GreenKnifeSoldier];

    private readonly Adventure _adventure;
    private readonly Tint _tint = new(Darker);
    private readonly Squad _squad;
    private readonly List<Sprite> _new = new();
    private readonly Newcomers _newcomers = new();

    public Elites(Adventure adventure)
    {
        _adventure = adventure;
        _squad = new SoldierSquad(
            Tactics.Rush(20).Most(1).For(60, 180).Rest(120),    // one at a time goes in, and then rests
            Tactics.Flank(20).Most(2),                          // two go for his back
            Tactics.Surround(16, 56))                           // the others hold a ring around him
        {
            Sight = 128, CallRange = 160, AlertFor = 300, Idle = Behaviors.Original,
        };
        adventure.Changed += Apply;
    }

    private void Apply()
    {
        foreach (var enemy in Game.Enemies)
        {
            if (_adventure.IsPlus && enemy.Speed == GameSpeed) enemy.Speed = EliteSpeed;
            else if (!_adventure.IsPlus && enemy.Speed == EliteSpeed) enemy.Speed = GameSpeed;
        }
        foreach (var id in s_swords)
        {
            var soldier = Game.Enemies[id];
            if (_adventure.IsPlus) soldier.Behavior ??= _squad;
            else if (soldier.Behavior == _squad) soldier.Behavior = null;
        }
        if (!_adventure.IsPlus) _tint.TakeOff();
    }

    // The game draws a soldier who is stunned or frozen with his own code, and Triforge has the squad move him then too.
    private sealed class SoldierSquad(params Tactic[] tactics) : Squad(tactics)
    {
        public override void Update(Actor actor)
        {
            if (actor is Sprite { State: SpriteState.Stunned }) actor.RunOriginal();
            else base.Update(actor);
        }
    }

    /// <summary>One appeared: the game sets it up in its next frame.</summary>
    public void Appeared(SpriteArgs e)
    {
        if (_adventure.IsPlus && e.Sprite.Kind == ActorKind.Enemy) _new.Add(e.Sprite);
    }

    /// <summary>Each frame: their colors, and health for those the game has set up. The weakest take two strikes of the Golden Sword, a soldier three.</summary>
    public void Update()
    {
        if (!_adventure.IsPlus) return;
        _tint.Mix();
        _newcomers.Update();
        foreach (var enemy in Game.Actors.Enemies)
        {
            if (enemy.Kind != ActorKind.Enemy || IsCannonball(enemy)) continue;    // (not a boss)
            if (enemy.GameType != SpriteId.ArmosStatue) _tint.PutOn(enemy);    // (those pass for statues)
            if (_newcomers.IsNew(enemy) && !_new.Contains(enemy)) _new.Add(enemy);
        }
        for (int i = _new.Count - 1; i >= 0; i--)
        {
            var enemy = _new[i];
            if (enemy.Exists && enemy.State == SpriteState.Initializing) continue;
            _new.RemoveAt(i);
            if (enemy.Exists && !enemy.IsShot && !enemy.IsLookout && !IsCannonball(enemy) && enemy.Health is not (0 or NeverHurt))
                enemy.Health = Math.Min(Most, (16 + 3 * enemy.Health) * (1 + _adventure.Hardness) / 2);
        }
        foreach (var enemy in Game.Actors.Enemies) _newcomers.Remember(enemy);
    }

    // The game has the balls of its cannons as sprites of the cannon soldier's type.
    private static bool IsCannonball(Sprite enemy) => enemy.GameType == SpriteId.CannonTrooper && Game.Memory.Get_sprite_C(enemy.Slot) != 0;

    /// <summary>Another place or time: those there have their health already.</summary>
    public void Forget()
    {
        _new.Clear();
        _newcomers.Forget();
    }

    /// <summary>What an enemy does to Link: twice as much in New Game +, half as much again in each adventure after it.</summary>
    public void Strikes(DamageArgs hit)
    {
        if (_adventure.IsPlus && hit.Attacker != null) hit.Amount = hit.Amount * (3 + _adventure.Hardness) / 2;
    }

    private static uint Darker(uint color)
    {
        int r = Recolor.Red(color), g = Recolor.Green(color), b = Recolor.Blue(color);
        return Recolor.Rgb(Math.Min(255, 34 + r * 9 / 10), g * 6 / 10, b * 7 / 10);
    }
}
