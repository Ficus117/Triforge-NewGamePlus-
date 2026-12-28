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
    private readonly Recolor _look = new(Darker);
    private readonly Squad _squad;
    private readonly List<Sprite> _new = new();

    public Elites(Adventure adventure)
    {
        _adventure = adventure;
        _squad = new Squad(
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
            if (_adventure.IsPlus)
            {
                if (enemy.Speed == GameSpeed) enemy.Speed = EliteSpeed;
                if (enemy.Id != SpriteId.ArmosStatue) enemy.Look ??= _look;    // (they pass for statues)
            }
            else
            {
                if (enemy.Speed == EliteSpeed) enemy.Speed = GameSpeed;
                if (enemy.Look == _look) enemy.Look = null;
            }
        }
        foreach (var id in s_swords)
        {
            var soldier = Game.Enemies[id];
            if (_adventure.IsPlus) soldier.Behavior ??= _squad;
            else if (soldier.Behavior == _squad) soldier.Behavior = null;
        }
    }

    /// <summary>One appeared: the game sets it up in its next frame.</summary>
    public void Appeared(SpriteArgs e)
    {
        if (_adventure.IsPlus && e.Sprite.Kind == ActorKind.Enemy) _new.Add(e.Sprite);
    }

    /// <summary>Those the game has set up get their health: the weakest take two strikes of the Golden Sword, a soldier three.</summary>
    public void Update()
    {
        for (int i = _new.Count - 1; i >= 0; i--)
        {
            var enemy = _new[i];
            if (enemy.Exists && enemy.State == SpriteState.Initializing) continue;
            _new.RemoveAt(i);
            if (enemy.Exists && !enemy.IsShot && !enemy.IsLookout && enemy.Health is not (0 or NeverHurt))
                enemy.Health = Math.Min(Most, (16 + 3 * enemy.Health) * (1 + _adventure.Hardness) / 2);
        }
    }

    /// <summary>Another place or time: those there have their health already.</summary>
    public void Forget() => _new.Clear();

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
