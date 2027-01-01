using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The game file's adventures: which one Link is in, and what beginning the next one keeps of the file and what it
/// takes back to the start.
/// </summary>
internal sealed class Adventure(ModFileData file)
{
    /// <summary>From this one on, the adventures are no harder than the one before.</summary>
    public const int HardestPlus = 5;

    // What the next adventure keeps of the game file, first and last byte. All the rest is as in a new file: the
    // rooms and areas (chests, doors, heart pieces), the dungeons' keys, maps and compasses, the pendants, the
    // crystals, the story, who follows Link.
    private static readonly (int First, int Last)[] s_kept =
    [
        (0x340, 0x363),    // the items, the equipment, the bottles, the rupees
        (0x36B, 0x36E),    // the pieces of heart, the hearts, the magic
        (0x370, 0x371),    // the bombs and arrows Link can carry
        (0x377, 0x377),    // the arrows
        (0x379, 0x379),    // what Link can do (pull, dash, swim)
        (0x37B, 0x37B),    // the half magic
        (0x3D9, 0x3E6),    // the name, the mark of a file in use
    ];

    private const string RoomsStartedAnew = "RoomsStartedAnew", AddedRoomsStartedAnew = "AddedRoomsStartedAnew";

    // Up to 0.2.0, saving beside some people wrote the file with what they see in place of what Link has (Givers).
    private const string ItemsChecked = "ItemsChecked";
    private static readonly FileField[] s_writtenAsSeen =
    [
        FileField.Sword, FileField.Boots, FileField.Book, FileField.IceRod, FileField.Quake, FileField.MushroomOrPowder, FileField.MagicUse,
        FileField.ShovelOrFlute, FileField.Flippers, FileField.MoonPearl, FileField.Bombos, FileField.Cape,
    ];

    private const int Deaths = 0x405;          // (a word: how often Link fell, written with the names of the credits)
    private const int NotFinished = 0xFFFF;
    private const int DeathsByPlace = 0x3E7, DeathsSinceSaved = 0x403;    // (words: one for each dungeon and one for the rest)
    private const int Places = 14, NotCounted = 4, TheRest = 13;
    private const int Checksum = 0x4FE;
    private const int Rooms = 0x000, RoomsEnd = 0x250;             // (a word for each room: its chests, its doors, its boss)
    private const int AreasDone = 0x280, Pedestal = 0x80, TreasureTaken = 0x40, IsChanged = 0x20;    // (a byte for each area outdoors; at the castle, changed: the way down to the passage is open)
    private const int Sanctuary = 1;           // (a place to begin at)

    /// <summary>A new adventure began, or another game file is played.</summary>
    public event Action Changed;

    /// <summary>New Game +: 1, New Game +2: 2... The first adventure: 0.</summary>
    public int Plus { get; private set; }

    public bool IsPlus => Plus > 0;

    /// <summary>How hard it is: as <see cref="Plus"/>, no more than <see cref="HardestPlus"/>.</summary>
    public int Hardness => Math.Min(Plus, HardestPlus);

    // The Randomizer's files have their treasures and their end elsewhere.
    public static bool IsRandomized => Game.Mods.Find("Randomizer")?.Context?.FileData?.Has("Seed") == true;

    /// <summary>Ganon was beaten in this adventure and the game has saved it, with this mod or before it was there.</summary>
    public bool IsFinished => Game.File.Words[Deaths] != NotFinished;

    /// <summary>The Master Sword was drawn from its pedestal in this adventure.</summary>
    public bool HasDrawnMasterSword => (Game.File[AreasDone + Pedestal] & TreasureTaken) != 0;

    /// <summary>A finished adventure is kept, to go back to it.</summary>
    public bool HasLast => file.Has("Finished");

    private const string Deeds = "TrialDeeds";

    /// <summary>
    /// Something done for good in one of the trials: the boss beaten, a bell rung. Kept with the game file, and gone with the next
    /// adventure. What Triforge keeps by itself needs no deed: chests, keys, the doors of the game's kind.
    /// </summary>
    public bool HasDone(string deed) => file.Get(Deeds, Array.Empty<string>()).Contains(deed);

    public void Do(string deed)
    {
        if (!HasDone(deed)) file.Set(Deeds, file.Get(Deeds, Array.Empty<string>()).Append(deed).ToArray());
    }

    /// <summary>"New Game +", "New Game +2"...; null in the first adventure.</summary>
    public string Name => NameOf(Plus);

    public static string NameOf(int plus) => plus switch { 0 => null, 1 => "New Game +", _ => $"New Game +{plus}" };

    /// <summary>
    /// The rooms of a New Game + that are still as the adventure before had left them start anew, once: all of them when it
    /// was begun with 0.1 of the mod, and those that other mods add when these mods were not there as it began.
    /// </summary>
    public void Repair()
    {
        if (file.Get("Plus", 0) == 0) return;
        if (!file.Has(RoomsStartedAnew)) StartRoomsAnew();
        else if (!file.Has(AddedRoomsStartedAnew)) StartAddedRoomsAnew();
        if (!file.Has(ItemsChecked)) GiveBackItems();
    }

    // What Link had as this New Game + began, and has less of now. Nobody takes any of these from him.
    private void GiveBackItems()
    {
        file.Set(ItemsChecked, true);
        if (!file.Has("Finished")) return;
        var before = Convert.FromBase64String(file.Get("Finished", ""));
        foreach (var field in s_writtenAsSeen)
            if (before[(int)field] is var had && had > Game.File[field] && had != Gift.WithTheSmiths) Game.File[field] = had;
    }

    private void StartRoomsAnew()
    {
        for (int i = Rooms; i < RoomsEnd; i++) Game.File[i] = 0;
        // two are marked as seen in a new file of the game's
        Game.File.Words[0x20C] = 0xF000;
        Game.File.Words[0x20E] = 0xF000;
        file.Set(RoomsStartedAnew, true);
        file.Remove(AddedRoomsStartedAnew);
        StartAddedRoomsAnew();
    }

    private void StartAddedRoomsAnew()
    {
        if (!AddedRooms.AreThere) return;
        AddedRooms.Forget();
        file.Set(AddedRoomsStartedAnew, true);
    }

    /// <summary>The game file's own, read as it is opened or a saved state is loaded.</summary>
    public void Read()
    {
        Plus = file.Get("Plus", 0);
        Changed?.Invoke();
    }

    /// <summary>
    /// Link has reached the Triforce: saved at once. The game itself saves only with the names of its credits, minutes
    /// later, so that whoever left before had to beat Ganon again. The deaths are added up as it does then.
    /// </summary>
    public void Win()
    {
        if (IsFinished || IsRandomized) return;
        var words = Game.File.Words;
        words[DeathsByPlace + 2 * NotCounted] = 0;
        words[DeathsByPlace + 2 * TheRest] += words[DeathsSinceSaved];
        words[DeathsSinceSaved] = 0;
        words[Deaths] = Enumerable.Range(0, Places).Sum(place => words[DeathsByPlace + 2 * place]);
        GameSave.Write();
    }

    /// <summary>
    /// The next adventure begins: called as a game file is opened, before the game loads its place, so that Link
    /// wakes in his bed. Nothing is written until the game saves: whoever leaves before that has the finished file.
    /// </summary>
    public void BeginNext() => Begin(Plus + 1);

    /// <summary>The same with any number, in a file that need not be finished.</summary>
    public void Begin(int plus)
    {
        Keep();
        file.Set("Plus", plus);
        file.Remove("Found");
        file.Remove("Torches");
        file.Remove(Deeds);
        for (int i = 0; i < Checksum; i++)
            if (!s_kept.Any(k => i >= k.First && i <= k.Last))
                Game.File[i] = 0;
        StartRoomsAnew();
        file.Set(ItemsChecked, true);
        Game.File.Words[Deaths] = NotFinished;
        if (plus > 1) SkipRescue();
        Game.World.Map.ForgetExplored();
        Read();
        Game.Link.Health = Game.Link.MaxHealth;
    }

    // From the second New Game + on, Zelda is in the sanctuary already, as the game file has it once the priest has spoken:
    // the game asks where to begin, in Link's house or there.
    private static void SkipRescue()
    {
        var story = Game.Story;
        story.Progress = StoryProgress.ZeldaRescued;
        story.Flags = StoryFlags.UncleLeftHouse | StoryFlags.UncleGiftTaken | StoryFlags.ZeldaAtSanctuary;
        story.MapMarker = MapMarker.Kakariko;
        story.StartingPoint = Sanctuary;
        Game.File[AreasDone + (int)AreaId.HyruleCastle] |= IsChanged;
    }

    // The finished adventure's file, kept as it is.
    private void Keep()
    {
        var bytes = new byte[Game.File.Size];
        for (int i = 0; i < bytes.Length; i++) bytes[i] = (byte)Game.File[i];
        file.Set("Finished", Convert.ToBase64String(bytes));
        file.Set("FinishedRooms", AddedRooms.Keep());
        file.Set("FinishedHealth", Game.Link.MaxHealth);
        file.Set("FinishedPlus", Plus);
        file.Set("Finished" + Deeds, file.Get(Deeds, Array.Empty<string>()));
        file.Set("FinishedLevels", new Dictionary<string, int>(file.Get("Levels", new Dictionary<string, int>())));
    }

    /// <summary>The finished adventure is back, in place of the one begun after it: as a game file is opened too.</summary>
    public void GoBack()
    {
        var bytes = Convert.FromBase64String(file.Get("Finished", ""));
        for (int i = 0; i < bytes.Length; i++) Game.File[i] = bytes[i];
        if (file.Get<AddedRooms.State>("FinishedRooms") is { } rooms) AddedRooms.PutBack(rooms);
        int health = file.Get("FinishedHealth", 0);
        file.Set("Plus", file.Get("FinishedPlus", 0));
        file.Set("Levels", file.Get("FinishedLevels", new Dictionary<string, int>()));
        file.Set(Deeds, file.Get("Finished" + Deeds, Array.Empty<string>()));
        foreach (string key in new[] { "Finished" + Deeds, "Finished", "FinishedRooms", "FinishedHealth", "FinishedPlus", "FinishedLevels", "Found", "Torches" }) file.Remove(key);
        Read();
        Counters.TakeFromFile(health);
    }
}
