using Triforge.Api;

namespace NewGamePlus;

/// <summary>What gains a level when Link finds again what he already has.</summary>
internal enum Treasure
{
    Sword, Shield, Mail, Bow, Hammer, Hookshot, FireRod, IceRod, Somaria, Byrna, Bombos, Ether, Quake, Cape,
    Gloves, Boots, Flippers, MoonPearl, Lamp, Boomerang, Bombs, Mirror, Bottles, Magic, KingsGrip,
}

/// <summary>One of the game's gifts: the treasure it is a level of, and how Link's game file tells that he has it.</summary>
/// <param name="Receipt">The game's item.</param>
/// <param name="Treasure">What gains a level when Link has it already.</param>
/// <param name="Field">Where the game file keeps it.</param>
/// <param name="Value">What is kept there: Link has this gift, or a better one, from this value on.</param>
internal sealed record Gift(ReceiptId Receipt, Treasure Treasure, FileField Field, int Value)
{
    private static readonly Gift[] s_all =
    [
        new(ReceiptId.FightersSwordAndShield, Treasure.Sword, FileField.Sword, 1),
        new(ReceiptId.FightersSword, Treasure.Sword, FileField.Sword, 1),
        new(ReceiptId.MasterSword, Treasure.Sword, FileField.Sword, 2),
        new(ReceiptId.TemperedSword, Treasure.Sword, FileField.Sword, 3),
        new(ReceiptId.GoldenSword, Treasure.Sword, FileField.Sword, 4),
        new(ReceiptId.FightersShield, Treasure.Shield, FileField.Shield, 1),
        new(ReceiptId.FireShield, Treasure.Shield, FileField.Shield, 2),
        new(ReceiptId.MirrorShield, Treasure.Shield, FileField.Shield, 3),
        new(ReceiptId.BlueMail, Treasure.Mail, FileField.Armor, 1),
        new(ReceiptId.RedMail, Treasure.Mail, FileField.Armor, 2),
        new(ReceiptId.Bow, Treasure.Bow, FileField.Bow, 1),
        new(ReceiptId.BowAndArrows, Treasure.Bow, FileField.Bow, 1),
        new(ReceiptId.BowAndSilverArrows, Treasure.Bow, FileField.Bow, 3),
        new(ReceiptId.Hammer, Treasure.Hammer, FileField.Hammer, 1),
        new(ReceiptId.Hookshot, Treasure.Hookshot, FileField.Hookshot, 1),
        new(ReceiptId.FireRod, Treasure.FireRod, FileField.FireRod, 1),
        new(ReceiptId.IceRod, Treasure.IceRod, FileField.IceRod, 1),
        new(ReceiptId.CaneOfSomaria, Treasure.Somaria, FileField.Somaria, 1),
        new(ReceiptId.CaneOfByrna, Treasure.Byrna, FileField.Byrna, 1),
        new(ReceiptId.Bombos, Treasure.Bombos, FileField.Bombos, 1),
        new(ReceiptId.Ether, Treasure.Ether, FileField.Ether, 1),
        new(ReceiptId.Quake, Treasure.Quake, FileField.Quake, 1),
        new(ReceiptId.Cape, Treasure.Cape, FileField.Cape, 1),
        new(ReceiptId.PowerGlove, Treasure.Gloves, FileField.Gloves, 1),
        new(ReceiptId.TitansMitt, Treasure.Gloves, FileField.Gloves, 2),
        new(ReceiptId.PegasusBoots, Treasure.Boots, FileField.Boots, 1),
        new(ReceiptId.Flippers, Treasure.Flippers, FileField.Flippers, 1),
        new(ReceiptId.MoonPearl, Treasure.MoonPearl, FileField.MoonPearl, 1),
        new(ReceiptId.Lamp, Treasure.Lamp, FileField.Lamp, 1),
        new(ReceiptId.Boomerang, Treasure.Boomerang, FileField.Boomerang, 1),
        new(ReceiptId.MagicBoomerang, Treasure.Boomerang, FileField.Boomerang, 2),
        new(ReceiptId.MagicPowder, Treasure.Magic, FileField.MushroomOrPowder, 2),
        new(ReceiptId.Shovel, Treasure.Magic, FileField.ShovelOrFlute, 1),
        new(ReceiptId.Flute, Treasure.Magic, FileField.ShovelOrFlute, 2),
        new(ReceiptId.BugNet, Treasure.Magic, FileField.BugNet, 1),
        new(ReceiptId.BookOfMudora, Treasure.Magic, FileField.Book, 1),
        new(ReceiptId.MagicMirror, Treasure.Mirror, FileField.Mirror, 2),
    ];

    private static readonly HashSet<ReceiptId> s_bombs = [ReceiptId.Bomb, ReceiptId.ThreeBombs, ReceiptId.TenBombs];

    private static readonly HashSet<ReceiptId> s_bottles =
    [
        ReceiptId.Bottle, ReceiptId.BottleWithRedPotion, ReceiptId.BottleWithGreenPotion, ReceiptId.BottleWithBluePotion,
        ReceiptId.BottleWithBee, ReceiptId.BottleWithFairy, ReceiptId.BottleWithGoodBee,
    ];

    /// <summary>The sword's value while the smiths have it.</summary>
    public const int WithTheSmiths = 0xFF;

    /// <summary>The gift the game's item is, or null when it is none that gains levels (a key, rupees...).</summary>
    public static Gift Of(ReceiptId receipt) => Array.Find(s_all, g => g.Receipt == receipt);

    /// <summary>Link has it, or a better one.</summary>
    public bool IsOwned => Game.File[Field] is var has && has >= Value && has != WithTheSmiths;

    /// <summary>The best of a treasure Link has, to show it: the Golden Sword for the sword; null when he has none.</summary>
    public static Gift BestOf(Treasure treasure) => Array.FindLast(s_all, g => g.Treasure == treasure && g.IsOwned);

    /// <summary>Bombs, of which Link has had some.</summary>
    public static bool IsBombs(ReceiptId receipt) => s_bombs.Contains(receipt);

    /// <summary>One more bottle, when Link has the four.</summary>
    public static bool IsBottleTooMany(ReceiptId receipt) => s_bottles.Contains(receipt) &&
        Game.File[FileField.Bottle1] != 0 && Game.File[FileField.Bottle2] != 0 && Game.File[FileField.Bottle3] != 0 && Game.File[FileField.Bottle4] != 0;
}
