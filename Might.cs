using System.Globalization;
using Triforge.Api;

namespace NewGamePlus;

/// <summary>What the treasures' levels do.</summary>
internal sealed class Might
{
    private const int BeamAlways = 4;           // the sword's level from which its beam flies whatever Link's hearts
    private const int GameMagic = 128, MagicPerLevel = GameMagic / 16;
    private const int MostHearts = 40;
    private const float GameSwimming = 15 / 16f, GameDashing = 4;

    // The magic the game's items take with the full meter, by its rows (ItemFunctions.MagicCosts).
    private const int Medallions = 1, Somaria = 4, Byrna = 8;
    private static readonly int[] s_costs = [16, 32, 8, 8, 8, 16, 4, 8, 16];

    private readonly Treasury _treasury;
    private readonly Adventure _adventure;
    private readonly Grapple _grapple;
    private readonly ItemButtons _buttons;
    private bool _applied;    // the game's rules are changed (New Game + is played)
    private int _rest;        // frames until the Moon Pearl gives the next bit of magic

    public Might(Treasury treasury, Adventure adventure, Grapple grapple, ItemButtons buttons)
    {
        (_treasury, _adventure, _grapple, _buttons) = (treasury, adventure, grapple, buttons);
        treasury.Changed += Apply;
    }

    /// <summary>A treasure's name; at its first level some become another.</summary>
    public static string NameOf(Treasure treasure, int level) => (treasure, level > 0) switch
    {
        (Treasure.Lamp, true) => "Green Lantern", (Treasure.Boomerang, true) => "Green Boomerang", (Treasure.Bombs, true) => "Bombchus",
        (Treasure.Hookshot, true) => "Grappling Hook", (Treasure.Hammer, true) => "Blacksmith's Hammer",
        (Treasure.Lamp, _) => "Lamp", (Treasure.Hammer, _) => "Hammer", (Treasure.Mirror, _) => "Magic Mirror",
        (Treasure.FireRod, _) => "Fire Rod", (Treasure.IceRod, _) => "Ice Rod", (Treasure.Somaria, _) => "Cane of Somaria",
        (Treasure.Byrna, _) => "Cane of Byrna", (Treasure.Cape, _) => "Magic Cape", (Treasure.MoonPearl, _) => "Moon Pearl", (Treasure.Magic, _) => "Magic Meter",
        _ => treasure.ToString(),
    };

    /// <summary>What a treasure does at a level, in a few words.</summary>
    public static string Tell(Treasure treasure, int level) => treasure switch
    {
        Treasure.Sword when level >= BeamAlways => $"It strikes {level * 20} % harder, and its beam always flies.",
        Treasure.Sword => $"It strikes {level * 20} % harder.",
        Treasure.Bow => $"It strikes {level * 50} % harder.",
        Treasure.Hammer => $"It strikes three spaces, {Times(HammerHarm(level))} as hard.",
        Treasure.Hookshot when level > 1 => $"It catches foes. You strike {(level - 1) * 50} % harder.",
        Treasure.Hookshot => "It catches foes, and you strike.",
        Treasure.FireRod or Treasure.IceRod when level > 1 => $"Three shots at once, {(level - 1) * 50} % harder.",
        Treasure.FireRod or Treasure.IceRod => "Three shots for the magic of one.",
        Treasure.Bombos or Treasure.Ether or Treasure.Quake => $"For {CostOf(level)} the magic, {level * 50} % harder.",
        Treasure.Somaria => $"It bursts eight ways, for {CostOf(level)} the magic.",
        Treasure.Byrna or Treasure.Cape => $"It takes {CostOf(level)} the magic.",
        Treasure.Gloves => $"Throws strike {Times(level + 1)} as hard.",
        Treasure.Mail => $"Enemies hurt you {level * 10} % less.",
        Treasure.Shield => "The shots it stops fly back.",
        Treasure.Boots => "You dash sooner and faster.",
        Treasure.Flippers => "You swim faster, sword in hand.",
        Treasure.MoonPearl => "Your magic slowly comes back by itself.",
        Treasure.Lamp => "It lights all around you. Its torches never go out.",
        Treasure.Boomerang => $"It flies on to {(level == 1 ? "another foe" : $"{level} more foes")}, and stuns longer.",
        Treasure.Bombs => $"They run, and strike {Times(level + 1)} as hard.",
        Treasure.Mirror => "It takes you to the Dark World too.",
        Treasure.Bottles => "Each holds enough for two.",
        _ => "It holds more magic.",
    };

    private static string Times(double times) => times == 2 ? "twice" : string.Create(CultureInfo.InvariantCulture, $"{times} times");

    /// <summary>How many times harder than in the game the hammer strikes.</summary>
    public static double HammerHarm(int level) => level == 0 ? 1 : 1.5 + 0.5 * level;

    // Half at the first level, a twelfth less with each further one.
    private const int CostParts = 12;
    private static int CostPartsAt(int level) => level == 0 ? CostParts : CostParts / 2 + 1 - level;

    private static string CostOf(int level) => CostPartsAt(level) switch { 6 => "half", 5 => "less than half", 4 => "a third of", 3 => "a quarter of", _ => "a sixth of" };

    private static int Less(int cost, int level) => Math.Max(1, (cost * CostPartsAt(level) + CostParts / 2) / CostParts);

    /// <summary>The game's rules as the levels have them; the game's own outside of New Game +.</summary>
    private void Apply()
    {
        var (items, link) = (Game.Items.Functions, Game.Link);
        if (!_adventure.IsPlus)
        {
            Counters.Lower();
            if (!_applied) return;    // (another mod's rules are left alone)
            _applied = false;
            (items.MagicCosts, items.CapeDepletion, items.ByrnaDepletion) = (null, null, null);
            (items.SwordBeamAtAnyHealth, items.SwordWhileSwimming) = (false, false);
            (link.Speeds.Dashing, link.Speeds.Swimming) = (null, null);
            return;
        }
        _applied = true;
        Counters.Raise(MostHearts, GameMagic + MagicPerLevel * _treasury[Treasure.Magic]);
        items.MagicCosts = Costs();
        int cape = _treasury[Treasure.Cape], byrna = _treasury[Treasure.Byrna];
        items.CapeDepletion = cape == 0 ? null : [Longer(4, cape), Longer(8, cape), Longer(8, cape)];
        items.ByrnaDepletion = byrna == 0 ? null : [(byte)Less(4, byrna), (byte)Less(2, byrna), 1];
        items.SwordBeamAtAnyHealth = _treasury[Treasure.Sword] >= BeamAlways;
        items.SwordWhileSwimming = _treasury[Treasure.Flippers] > 0;
        link.Speeds.Dashing = _treasury[Treasure.Boots] is > 0 and var boots ? GameDashing + 0.3f * boots : null;
        link.Speeds.Swimming = _treasury[Treasure.Flippers] is > 0 and var flippers ? GameSwimming * (1 + 0.2f * flippers) : null;
    }

    // The medallions share one cost in the game: that of the one used.
    private int[] Costs()
    {
        var costs = new int[s_costs.Length];    // (0: the game's own)
        void Set(int row, Treasure treasure)
        {
            if (_treasury[treasure] is > 0 and var level) costs[row] = Less(s_costs[row], level);
        }
        Set(Medallions, _buttons.Last switch { ItemButtons.Ether => Treasure.Ether, ItemButtons.Quake => Treasure.Quake, _ => Treasure.Bombos });
        Set(Somaria, Treasure.Somaria);
        Set(Byrna, Treasure.Byrna);
        return costs;
    }

    // The cape's magic goes by the time each bit of it lasts.
    private static byte Longer(int frames, int level) => (byte)(frames * CostParts / CostPartsAt(level));

    /// <summary>Before a frame, when it is known what Link uses in it.</summary>
    public void FrameStarting()
    {
        if (_adventure.IsPlus) Game.Items.Functions.MagicCosts = Costs();
    }

    public void Update()
    {
        if (!_adventure.IsPlus || !Game.World.IsPlaying) return;
        var link = Game.Link;
        if (_treasury[Treasure.Boots] is > 0 and var boots && link.State == LinkState.StartDash)
            link.DashCharge = Math.Min(link.DashCharge, 29 - 5 * boots);
        if (_treasury[Treasure.MoonPearl] is > 0 and var pearl && link.Magic < link.Limits.MaxMagic && !link.IsCapeOn && --_rest <= 0)
        {
            _rest = 240 / pearl;
            link.Magic++;
        }
    }

    /// <summary>Link strikes an enemy: harder, by the level of what he strikes with.</summary>
    public void Striking(DamageArgs hit)
    {
        if (!_adventure.IsPlus || hit.IsUnknownSource) return;
        double more = hit switch
        {
            { ByThrown: true } => _treasury[Treasure.Gloves],
            { ByHammer: true } => HammerHarm(_treasury[Treasure.Hammer]) - 1,
            { BySword: true } => 0.2 * _treasury[Treasure.Sword] + (_grapple.IsStriking ? 0.5 * (_treasury[Treasure.Hookshot] - 1) : 0),
            _ => hit.Weapon switch
            {
                Weapon.Beam => 0.2 * _treasury[Treasure.Sword],
                Weapon.Arrow or Weapon.SilverArrow => 0.5 * _treasury[Treasure.Bow],
                Weapon.FireRod => 0.5 * Math.Max(0, _treasury[Treasure.FireRod] - 1),
                Weapon.IceRod => 0.5 * Math.Max(0, _treasury[Treasure.IceRod] - 1),
                Weapon.Bomb => _treasury[Treasure.Bombs],
                Weapon.Bombos => 0.5 * _treasury[Treasure.Bombos],
                Weapon.Ether => 0.5 * _treasury[Treasure.Ether],
                Weapon.Quake => 0.5 * _treasury[Treasure.Quake],
                _ => 0,
            },
        };
        hit.Amount = (int)Math.Round(hit.Amount * (1 + more));
    }

    /// <summary>An enemy strikes Link: less hard, by the level of his mail.</summary>
    public void Struck(DamageArgs hit)
    {
        if (_treasury[Treasure.Mail] is > 0 and var mail && hit.Attacker != null)
            hit.Amount = Math.Max(1, (int)Math.Round(hit.Amount * (1 - 0.1 * mail)));
    }
}
