using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// Not for the released mod: a page in the options to begin any New Game + in any file, and to set the upgrades' level.
/// To take it out: this file, and the three lines with "testing" in <see cref="NewGamePlusMod"/>.
/// </summary>
internal sealed class Testing(Adventure adventure, Treasury treasury, Modifiers modifiers, ModFileData file, ModSettings settings)
{
    private const string InFile = "TestFile", Number = "TestPlus", Level = "TestLevel";    // (chosen, for when the file is opened)
    private const int Most = 20, Highest = 5, AsTheyAre = -1;

    private bool IsPlaying => file.File > 0;
    private int NumberChosen => settings.Get(InFile, 0) == file.File ? settings.Get(Number, 0) : 0;

    /// <summary>A game file is opened: before the mod's own question.</summary>
    public void FileOpened()
    {
        if (Game.Replay.IsRewinding || NumberChosen is not (> 0 and var number)) return;
        int level = settings.Get(Level, AsTheyAre);
        Choose(0);
        adventure.Begin(number);
        if (level != AsTheyAre) SetLevels(level);
        GiveAll();
    }

    // What Link has when all of the original game is found: any file can be tested as if it had been finished. What he has
    // more of stays.
    private static readonly (FileField Field, int Value)[] s_all =
    [
        (FileField.Bow, 4), (FileField.Boomerang, 2), (FileField.Hookshot, 1), (FileField.MushroomOrPowder, 2), (FileField.FireRod, 1), (FileField.IceRod, 1),
        (FileField.Bombos, 1), (FileField.Ether, 1), (FileField.Quake, 1), (FileField.Lamp, 1), (FileField.Hammer, 1), (FileField.ShovelOrFlute, 3),
        (FileField.BugNet, 1), (FileField.Book, 1), (FileField.SelectedBottle, 1), (FileField.Somaria, 1), (FileField.Byrna, 1), (FileField.Cape, 1),
        (FileField.Mirror, 2), (FileField.Gloves, 2), (FileField.Boots, 1), (FileField.Flippers, 1), (FileField.MoonPearl, 1), (FileField.Sword, 4),
        (FileField.Shield, 3), (FileField.Armor, 2), (FileField.BombCapacityUpgrades, 7), (FileField.ArrowCapacityUpgrades, 7), (FileField.MagicUse, 1),
    ];

    private static readonly FileField[] s_bottles = [FileField.Bottle1, FileField.Bottle2, FileField.Bottle3, FileField.Bottle4];

    private const int EmptyBottle = 2, BluePotion = 5, Fairy = 6;
    private const int Abilities = 0x379, DashesAndSwims = 4 | 2;    // (the boots and the flippers set these as Link gets them)
    private const int RupeesShown = 0x362, AllRupees = 999, AllHealth = 160;

    private static void GiveAll()
    {
        foreach (var (field, value) in s_all)
            if (Game.File[field] is var has && (has < value || field == FileField.Sword && has == Gift.WithTheSmiths)) Game.File[field] = value;
        for (int i = 0; i < s_bottles.Length; i++)
            if (Game.File[s_bottles[i]] <= EmptyBottle) Game.File[s_bottles[i]] = i < 2 ? BluePotion : Fairy;
        Game.File[Abilities] |= DashesAndSwims;
        // the shovel beside the flute
        if (Game.Mods.Find("KeepTheShovel")?.Context?.FileData is { } shovel) shovel.Set("hadShovel", true);
        var link = Game.Link;
        if (link.MaxHealth < AllHealth) (link.MaxHealth, link.HeartPieces) = (AllHealth, 0);
        if (link.Rupees < AllRupees)
        {
            Game.File.Words[RupeesShown] = AllRupees;    // (or they are counted up one by one)
            link.Rupees = AllRupees;
        }
        (link.Health, link.Magic) = (link.MaxHealth, link.Limits.MaxMagic);
        (link.Bombs, link.Arrows) = (Math.Max(link.Bombs, 50), Math.Max(link.Arrows, 70));
    }

    public ModMenu Page() => new ModMenu("New Game + testing", "Only in test versions of the mod.")
        .Text(() => !IsPlaying ? "Open a game file first: these are for the file that is played."
            : NumberChosen > 0 ? $"{Adventure.NameOf(NumberChosen)} begins the next time you open this file. Now: {adventure.Name ?? "the first adventure"}."
            : $"This file is in {adventure.Name ?? "its first adventure"}.")
        .Slider("Begin New Game + number", 0, Most, () => NumberChosen, Choose, 1,
            "The next time you open this file, this New Game + begins, whether Ganon is beaten or not. Link gets all items, equipment and hearts of a " +
            "complete first adventure. Nothing is written before you save, and \"Go back to the finished adventure\" on the mod's other page brings back what was before.",
            number => number == 0 ? "Off" : $"{number}", () => IsPlaying && !Adventure.IsRandomized)
        .Slider("Level of all upgrades", AsTheyAre, Highest, LevelNow, SetLevel, 1,
            "In a New Game + it counts at once. With a number chosen above, it counts when that New Game + begins. The levels Link found are replaced, each item up to its highest.",
            level => level == AsTheyAre ? "As found" : level == 0 ? "None" : $"+{level}", () => IsPlaying && (adventure.IsPlus || NumberChosen > 0))
        .Slider("Enemy modifiers", 0, modifiers.All.Count + 1, () => ModifierNow, i => modifiers.OnlyForTests = NameOf(i), 1,
            "For the enemies that appear from now on, in any New Game +, until the game is closed. Every enemy: each one has a modifier. Or all have the one chosen.",
            i => i == 0 ? "As in the adventure" : i == 1 ? "Every enemy" : modifiers.All[i - 2].Name, () => IsPlaying);

    /// <summary>A button for each of the trials: Link gets its pendant and stands in its first room.</summary>
    public ModMenu TrialsPage() => Trial.All.Aggregate(new ModMenu("New Game + trials", "Only in test versions of the mod. In a New Game +, outdoors."),
        (page, trial) => page.Button(trial.Dungeon.Name, () => { DungeonPrize.Pendant((int)trial.Pendant).Give(); trial.Enter(); },
            "Gives its pendant and goes to its first room.", () => IsPlaying && adventure.IsPlus && !Game.World.IsIndoors));

    private string NameOf(int choice) => choice switch { 0 => null, 1 => Modifiers.AnyForTests, _ => modifiers.All[choice - 2].Id };

    private int ModifierNow => Enumerable.Range(0, modifiers.All.Count + 2).First(i => NameOf(i) == modifiers.OnlyForTests);

    private void Choose(int number)
    {
        if (number > 0)
        {
            settings.Set(InFile, file.File);
            settings.Set(Number, number);
            return;
        }
        foreach (string key in new[] { InFile, Number, Level }) settings.Remove(key);
    }

    private void SetLevel(int level)
    {
        if (NumberChosen > 0) settings.Set(Level, level);
        else if (level != AsTheyAre) SetLevels(level);
    }

    private int LevelNow()
    {
        if (NumberChosen > 0) return settings.Get(Level, AsTheyAre);
        int highest = Enum.GetValues<Treasure>().Max(t => treasury[t]);
        return Enum.GetValues<Treasure>().All(t => treasury[t] == Math.Min(highest, Treasury.HighestOf(t))) ? highest : AsTheyAre;
    }

    private void SetLevels(int level)
    {
        file.Set("Levels", Enum.GetValues<Treasure>().ToDictionary(t => t.ToString(), t => Math.Min(level, Treasury.HighestOf(t))));
        treasury.Read();
    }
}
