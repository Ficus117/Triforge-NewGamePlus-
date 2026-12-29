using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// From New Game +2 on some enemies are more than elites: of an element that is also in what it does to Link, giant or tiny, or
/// both. Who is what goes by the enemy's place on the map and the adventure's number, so it is the same each time Link comes by.
/// </summary>
internal sealed class Modifiers
{
    private const int FirstPlus = 2;
    private const int ElementShare = 30, SizeShare = 20, MoreEachTime = 10;    // (of a hundred enemies, in New Game +2, and in each one after it)
    private const int FireEvery = 180, BurnsFor = 135, SlowsFor = 150, ShocksFor = 90, MagicTaken = 16;
    private const int BlinksAgain = 60;       // (frames between two times a magic one is suddenly elsewhere)
    private const int GiantHealth = 2;
    private const int Unplaced = 0xFFFF, NotListed = 0x80;
    private const int ZeldaSafe = 2;          // (the story's step)
    private const int AreaSide = 512;         // (pixels; the world is eight by eight areas, the woods and the mire are two by two)

    // As wide as it is drawn and a few pixels higher: Link's shots fly above the ground. (Triforge makes it smaller with its size.)
    private static readonly Box s_tinyBody = new(0, -8, 16, 24);

    /// <summary>An element: its trait, and the color its enemies are drawn in.</summary>
    private sealed record Element(Trait Trait, Func<uint, uint> Color);

    // Of ice by themselves, pretending to be statues, or not to be hurt by anything: no element.
    private static readonly HashSet<SpriteId> s_noElement = [SpriteId.Freezor, SpriteId.ArmosStatue, SpriteId.Firesnake, SpriteId.ChainChomp];

    // Those that can be of another size: they walk or fly about in one piece. (The others hold on to walls or water, are drawn in
    // several places, or are as large as the game's rooms allow.)
    private static readonly HashSet<SpriteId> s_anySize =
    [
        SpriteId.Raven, SpriteId.Vulture, SpriteId.Octorok, SpriteId.OctorokFourWay, SpriteId.Buzzblob, SpriteId.Snapdragon, SpriteId.Moblin,
        SpriteId.MiniHelmasaur, SpriteId.Poe, SpriteId.Sluggula, SpriteId.Ropa, SpriteId.RedBari, SpriteId.BlueBari, SpriteId.HardhatBeetle,
        SpriteId.BlueSwordSoldier, SpriteId.GreenSwordSoldier, SpriteId.RedSpearSoldier, SpriteId.AssaultSoldier, SpriteId.GreenSpearSoldier,
        SpriteId.BlueArcher, SpriteId.GreenBushArcher, SpriteId.RedJavelinSoldier, SpriteId.RedBushJavelinSoldier, SpriteId.BombSoldier,
        SpriteId.GreenKnifeSoldier, SpriteId.Geldman, SpriteId.Popo, SpriteId.Popo2, SpriteId.WalkingZora, SpriteId.Crab, SpriteId.Rat, SpriteId.Rope,
        SpriteId.Keese, SpriteId.Leever, SpriteId.GreenStalfos, SpriteId.Hover, SpriteId.GreenEyegore, SpriteId.YellowStalfos, SpriteId.Gibdo,
        SpriteId.Terrorpin, SpriteId.Blob, SpriteId.Pengator, SpriteId.Wizzrobe, SpriteId.BlueZazak, SpriteId.RedZazak, SpriteId.Stalfos,
        SpriteId.GreenZirro, SpriteId.BlueZirro, SpriteId.Tektite, SpriteId.Stal,
    ];

    private readonly Adventure _adventure;
    private readonly Treasury _treasury;
    private readonly Element[] _elements;
    private readonly Trait _magic, _giant, _tiny;
    private readonly Trait[] _all;
    private readonly Dictionary<Sprite, int> _blinked = new();    // (when a magic one was last elsewhere)
    private int _now;

    public Modifiers(ModContext context, Adventure adventure, Treasury treasury)
    {
        (_adventure, _treasury) = (adventure, treasury);
        var elements = Game.Elements;
        var effects = Game.Statuses;

        var fire = Add(context, "fire", "Burning", elements.Fire, Specks(0xff50a0ff, 0xff2020e0, -40, 0.7), 4);
        (fire.Shoots, fire.ShootEvery) = (Shot.Fireball, FireEvery);
        fire.Inflict(effects.Burning, BurnsFor).Against(elements.Fire, 0).Against(elements.Ice, 2);

        var ice = Add(context, "ice", "Frozen", elements.Ice, Specks(0xfffff8e8, 0xfff0c890, 14, 1), 7);
        ice.Inflict(effects.Slowed, SlowsFor).Against(elements.Ice, 0).Against(elements.Fire, 2).AgainstSword(0.5).AgainstHammer(2);

        var lightning = Add(context, "lightning", "Electric", elements.Lightning, Specks(0xffc0ffff, 0xff20d8ff, 0, 0.3), 4);
        lightning.Speed = 1.25;
        lightning.Inflict(effects.Shocked, ShocksFor).Against(elements.Lightning, 0);

        var poison = Add(context, "poison", "Venomous", elements.Poison, Specks(0xff80f0a0, 0xff30a040, -24, 0.9), 8);
        poison.Inflict(effects.Poisoned).Against(elements.Poison, 0);

        _magic = Add(context, "magic", "Magic", elements.Magic, Specks(0xffffc0f8, 0xfff040a0, -10, 0.8), 7);
        _magic.HurtingLink = (_, _) => TakeMagic();
        _magic.Damaged = Blink;

        _giant = Add(context, "giant", "Giant");
        (_giant.Scale, _giant.Speed, _giant.Damage) = (1.5, 0.8, 1.5);
        _tiny = Add(context, "tiny", "Tiny");
        (_tiny.Scale, _tiny.Speed, _tiny.Damage) = (0.5, 1.4, 0.5);
        (_tiny.Started, _tiny.Ended) = (enemy => enemy.Body = s_tinyBody, enemy => enemy.Body = null);

        _elements =
        [
            new(fire, Dyed(250, 70, 20)), new(ice, Dyed(90, 190, 255)), new(lightning, Dyed(245, 215, 20)), new(poison, Dyed(60, 190, 50)), new(_magic, Dyed(180, 70, 240)),
        ];
        _all = [.. _elements.Select(e => e.Trait), _giant, _tiny];
    }

    /// <summary>The colors of the elements' enemies, in the order of <see cref="ColorOf"/>.</summary>
    public IEnumerable<Func<uint, uint>> Colors => _elements.Select(e => e.Color);

    /// <summary>Only to test the mod: every enemy has a modifier (null: as in the adventure), or all have this one.</summary>
    public string OnlyForTests { get; set; }

    public const string AnyForTests = "any";

    public IReadOnlyList<Trait> All => _all;

    private static Trait Add(ModContext context, string id, string name, Triforge.Api.Element element = null, ParticleSystem specks = null, int every = 0)
    {
        var trait = context.AddTrait(id);
        (trait.Name, trait.Element) = (name, element);
        if (specks != null) trait.Updated = enemy => Around(enemy, specks, every);
        return trait;
    }

    // Every color turned most of the way to this one: the dark ones stay dark, and only the lightest are lighter than it.
    private static Func<uint, uint> Dyed(int red, int green, int blue) => color =>
    {
        const double Strength = 0.8, Half = 0.55, Whiter = 0.5;
        int r = Recolor.Red(color), g = Recolor.Green(color), b = Recolor.Blue(color);
        double light = Math.Max(r, Math.Max(g, b)) / 255.0;
        int To(int from, int dye)
        {
            double at = light < Half ? dye * light / Half : dye + (255 - dye) * (light - Half) / (1 - Half) * Whiter;
            return (int)(from + (at - from) * Strength);
        }
        return Recolor.Rgb(To(r, red), To(g, green), To(b, blue));
    };

    private static ParticleSystem Specks(uint from, uint to, double pull, double life)
    {
        const uint White = 0xffffffff;
        var specks = Game.Graphics.AddParticles(new ModImage(3, 3, [0, White, 0, White, White, White, 0, White, 0]));
        (specks.StartTint, specks.EndTint, specks.PullY, specks.Life) = (from, to, pull, life);
        (specks.Speed, specks.EndScale, specks.EndOpacity, specks.Adds) = (8, 0.3, 0.2, true);
        return specks;
    }

    // One speck now and then, somewhere on it. (Its feet stay where they are at any size.)
    private static void Around(Sprite enemy, ParticleSystem specks, int every)
    {
        if ((Game.Memory.frame_counter + enemy.Slot * 5) % every != 0) return;
        double size = 16 * enemy.ActiveScale;
        (specks.Width, specks.Height) = (size, size);
        specks.Emit(1, enemy.X + 8, enemy.Y + 16 - size / 2 - Math.Max(0, enemy.Z) * enemy.ActiveScale);
    }

    /// <summary>Each frame.</summary>
    public void Update()
    {
        _now++;
        if (_blinked.Count > 0) foreach (var gone in _blinked.Keys.Where(enemy => !enemy.Exists).ToList()) _blinked.Remove(gone);
    }

    public void Forget() => _blinked.Clear();

    /// <summary>One is here, and the game has set it up: what it is in this adventure. How many times an elite's health it has.</summary>
    public double Give(Sprite enemy)
    {
        // (one that comes in at another's place is the same object: what that one was goes)
        foreach (var trait in _all)
            if (enemy.Traits.Count > 0) enemy.Traits.Remove(trait);
        if (_adventure.Plus < FirstPlus && OnlyForTests == null) return 1;

        var type = enemy.GameType;
        uint seed = SeedOf(enemy);
        int more = MoreEachTime * Math.Max(0, _adventure.Hardness - FirstPlus);
        bool hasElement = !s_noElement.Contains(type), hasSize = s_anySize.Contains(type) && !IsWhereSizeShows(enemy);
        var element = _elements[Part(seed, 1, _elements.Length)].Trait;
        var size = Part(seed, 2, 2) == 0 ? _giant : _tiny;
        if (OnlyForTests == null)
        {
            hasElement &= Part(seed, 3, 100) < ElementShare + more;
            hasSize &= Part(seed, 4, 100) < SizeShare + more;
        }
        else if (OnlyForTests != AnyForTests)
        {
            var only = _all.First(trait => trait.Id == OnlyForTests);
            (hasElement, hasSize) = (hasElement && only.Element != null, hasSize && only.Element == null);
            (element, size) = (only, only);
        }
        // (a key it carries falls where it is beaten: that place must be one it walked to)
        if (element == _magic && CarriesKey(enemy)) hasElement = false;

        if (hasElement) enemy.Traits.Add(element);
        if (!hasSize) return 1;
        enemy.Traits.Add(size);
        return size == _giant ? GiantHealth : 0.5;
    }

    // Triforge draws a sprite of another size on top of the game's picture: it would shine through a dark room's darkness, the fog of
    // the two woods, and the rain of the mire and of the night Zelda is a prisoner (an adventure begun before 0.3.0 can be in it).
    private static bool IsWhereSizeShows(Sprite enemy)
    {
        if (Game.World.IsIndoors) return Game.Memory.dung_want_lights_out != 0;
        if (Game.Memory.sram_progress_indicator < ZeldaSafe) return true;
        int column = (enemy.X & 0xFFF) / AreaSide, row = (enemy.Y & 0xFFF) / AreaSide;
        return column < 2 && (row < 2 || row >= 6 && Game.World.IsDarkWorld);
    }

    private static bool CarriesKey(Sprite enemy) => enemy.Drop is SpriteDrop.SmallKey or SpriteDrop.BigKey;

    /// <summary>Which of <see cref="Colors"/> it is drawn in; -1: none of them.</summary>
    public int ColorOf(Sprite enemy)
    {
        if (enemy.Traits.Count > 0)
            foreach (var trait in enemy.Traits)
                if (Array.FindIndex(_elements, e => e.Trait == trait) is >= 0 and var i) return i;
        return -1;
    }

    // The same number for the same enemy: by its place in its room's or its area's list. One that was not there before is another each time.
    private uint SeedOf(Sprite enemy)
    {
        var world = Game.World;
        int slot = enemy.Slot, room = -1, place = world.IsIndoors ? Game.Memory.sprite_N[slot] : Game.Memory.Get_sprite_N_word(slot);
        if (world.IsIndoors) room = enemy.HomePart is { } part ? (int)part.Room.Id : (int)(world.Room ?? 0);
        if (world.IsIndoors ? place >= NotListed : place == Unplaced) (room, place) = (-2 - Game.Memory.frame_counter, slot);
        uint seed = 2166136261;
        foreach (int number in new[] { _adventure.Plus, (int)enemy.GameType, room, place }) seed = Mixed(seed ^ (uint)number);
        return seed;
    }

    private static int Part(uint seed, uint which, int of) => (int)(Mixed(seed + which * 0x9E3779B9) % (uint)of);

    private static uint Mixed(uint n)
    {
        n = (n ^ n >> 16) * 0x7FEB352D;
        n = (n ^ n >> 15) * 0x846CA68B;
        return n ^ n >> 16;
    }

    private void TakeMagic()
    {
        if (_treasury[Treasure.MoonPearl] == 0) Game.Link.Magic = Math.Max(0, Game.Link.Magic - MagicTaken);
    }

    // Suddenly at another place around Link, as the game's API has it for its own magic enemies.
    private void Blink(Sprite enemy, int amount)
    {
        if (!enemy.IsAlive || _blinked.TryGetValue(enemy, out int then) && _now - then < BlinksAgain) return;
        _blinked[enemy] = _now;
        Game.Traits.Magic.Damaged?.Invoke(enemy, amount);
    }
}
