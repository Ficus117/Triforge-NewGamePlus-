using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The people and things that go by what Link has: King Zora leaves once Link has the flippers, the lost old man once he
/// has the mirror... In a new adventure they must not know it yet. They look at the game file
/// themselves, so it does not show Link's things while they look: in the frame the game sets them up in, or as long as
/// Link is near them. What was hidden is back before the frame is over.
/// </summary>
internal sealed class Givers(Adventure adventure, Treasury treasury)
{
    private const int Near = 40, SwordOfTheUncle = 1, TemperedSword = 3;
    private const int Mushroom = 1, Shovel = 1, FluteWithoutBird = 2;    // (as the game file has them, in their fields)
    private const int HalfMagic = 1, QuarterMagic = 2;
    private const string BatsGift = "MagicBat";
    private const int WitchHasMushroom = 0x80;                          // (in the potion shop's room)
    private const int ThirdProgress = 0x3C9, BoyIsATree = 8;

    /// <summary>Someone who must not know what Link has.</summary>
    /// <param name="Type">Who.</param>
    /// <param name="Field">What of Link's he looks at.</param>
    /// <param name="Seen">What he sees instead.</param>
    /// <param name="Always">He looks at it all the time, not only as he comes in.</param>
    /// <param name="Knows">From when on he may know.</param>
    private readonly record struct Unaware(SpriteId Type, FileField Field, int Seen, bool Always, Func<bool> Knows);

    private readonly Unaware[] _all =
    [
        new(SpriteId.KingZora, FileField.Flippers, 0, false, () => treasury.WasFound(Treasury.PlaceOf(SpriteId.KingZora, ReceiptId.Flippers)) || treasury.IsComplete(Treasure.Flippers)),    // (he asks 500 rupees)
        new(SpriteId.SickKid, FileField.BugNet, 0, false, Gave(treasury, SpriteId.SickKid, ReceiptId.BugNet)),
        new(SpriteId.DashItem, FileField.Book, 0, false, Gave(treasury, SpriteId.DashItem, ReceiptId.BookOfMudora)),
        new(SpriteId.LostOldMan, FileField.Mirror, 0, false, Gave(treasury, SpriteId.LostOldMan, ReceiptId.MagicMirror)),
        new(SpriteId.MedallionTablet, FileField.Ether, 0, false, Gave(treasury, SpriteId.MedallionTablet, ReceiptId.Ether)),
        new(SpriteId.MedallionTablet, FileField.Bombos, 0, false, Gave(treasury, SpriteId.MedallionTablet, ReceiptId.Bombos)),
        new(SpriteId.Elder, FileField.Boots, 0, true, Gave(treasury, SpriteId.Elder, ReceiptId.PegasusBoots)),
        new(SpriteId.Catfish, FileField.Quake, 0, true, Gave(treasury, SpriteId.Catfish, ReceiptId.Quake)),
        // the mushroom, which Link's powder was made of, and the powder the witch makes of it
        new(SpriteId.Mushroom, FileField.MushroomOrPowder, 0, false, Gave(treasury, SpriteId.Mushroom, ReceiptId.Mushroom)),
        new(SpriteId.Witch, FileField.MushroomOrPowder, Mushroom, true, () =>
            !treasury.WasFound(Treasury.PlaceOf(SpriteId.Mushroom, ReceiptId.Mushroom)) || (Game.World.Rooms[RoomId.PotionShop].Flags & WitchHasMushroom) != 0),
        new(SpriteId.PotionShop, FileField.MushroomOrPowder, Mushroom, false, Gave(treasury, SpriteId.PotionShop, ReceiptId.MagicPowder)),
        new(SpriteId.MagicBat, FileField.MagicUse, HalfMagic, true, () => treasury.WasFound(BatsGift) || Game.File[FileField.MagicUse] == QuarterMagic && treasury.IsComplete(Treasure.Magic)),
        // the boy who lost his flute, the animals around him and his father: no shovel yet, then no flute, then no bird
        .. new[] { SpriteId.FluteKid, SpriteId.HauntedGroveOstrich, SpriteId.HauntedGroveRabbit, SpriteId.HauntedGroveBird, SpriteId.KakarikoAdult }.SelectMany(type => new Unaware[]
        {
            new(type, FileField.ShovelOrFlute, 0, true, () => HasLentShovel(treasury)),
            new(type, FileField.ShovelOrFlute, Shovel, true, () => IsFluteDugUp(treasury)),
            new(type, FileField.ShovelOrFlute, FluteWithoutBird, true, () => (Game.File[ThirdProgress] & BoyIsATree) != 0),
        }),
        // those who speak of what Link has, or tell him where to find what he has not
        .. new[] { SpriteId.AgahnimBarrier, SpriteId.Elder, SpriteId.ElderWife, SpriteId.Lumberjacks }.Select(type => new Unaware(type, FileField.Sword, SwordOfTheUncle, true, () => adventure.HasDrawnMasterSword)),
        new(SpriteId.Elder, FileField.Book, 0, true, () => treasury.WasFound(ReceiptId.BookOfMudora)),
        new(SpriteId.Elder, FileField.IceRod, 0, true, () => treasury.WasFound(ReceiptId.IceRod)),
        new(SpriteId.Innkeeper, FileField.Flippers, 0, true, () => treasury.WasFound(ReceiptId.Flippers)),
        new(SpriteId.LostOldMan, FileField.MoonPearl, 0, true, () => treasury.WasFound(ReceiptId.MoonPearl)),
        new(SpriteId.BullyAndPinkBall, FileField.MoonPearl, 0, true, () => treasury.WasFound(ReceiptId.MoonPearl)),
        new(SpriteId.FortuneTeller, FileField.Book, 0, true, () => treasury.WasFound(ReceiptId.BookOfMudora)),
        new(SpriteId.FortuneTeller, FileField.MushroomOrPowder, 0, true, () => treasury.WasFound(ReceiptId.MagicPowder)),
        new(SpriteId.FortuneTeller, FileField.MagicUse, 0, true, () => treasury.WasFound(BatsGift)),
        new(SpriteId.FortuneTeller, FileField.Flippers, 0, true, () => treasury.WasFound(ReceiptId.Flippers)),
        new(SpriteId.FortuneTeller, FileField.MoonPearl, 0, true, () => treasury.WasFound(ReceiptId.MoonPearl)),
        new(SpriteId.FortuneTeller, FileField.Bombos, 0, true, () => treasury.WasFound(ReceiptId.Bombos)),
        new(SpriteId.FortuneTeller, FileField.Cape, 0, true, () => treasury.WasFound(ReceiptId.Cape)),
        new(SpriteId.FortuneTeller, FileField.Sword, TemperedSword, true, () => treasury.WasFound(ReceiptId.GoldenSword)),
    ];

    private static Func<bool> Gave(Treasury treasury, SpriteId giver, ReceiptId gift) => () => treasury.WasFound(Treasury.PlaceOf(giver, gift));

    private static bool HasLentShovel(Treasury treasury) => treasury.WasFound(Treasury.PlaceOf(SpriteId.FluteKid, ReceiptId.Shovel));

    private static bool IsFluteDugUp(Treasury treasury) => treasury.WasFound(Treasury.PlaceOf(null, ReceiptId.Flute));

    // What does not show in this frame, with what it is.
    private readonly Dictionary<FileField, int> _hidden = new();

    /// <summary>The smiths ask no longer whether the sword is good enough: they work on it once in each adventure, at once, until it has all its levels.</summary>
    public bool? SmithsGive() => !adventure.IsPlus || Game.File[FileField.Sword] < 3 || treasury.IsComplete(Treasure.Sword) ? null
        : !treasury.WasFound(Treasury.PlaceOf(SpriteId.Smithy, ReceiptId.TemperedSword));

    // Not as Link falls, saves and quits, or as a file is chosen: the game writes and reads its file in those frames, and it
    // would write what people see. (People are set up while the picture is still dark, long before the game is in play.)
    private static bool IsFileWrittenOrRead => Game.World.Module is GameModule.GameOver or GameModule.SaveAndQuit or GameModule.TriforceRoom or GameModule.Credits
        or GameModule.Intro or GameModule.FileSelect or GameModule.CopyFile or GameModule.EraseFile or GameModule.NamePlayer or GameModule.LoadingFile
        or GameModule.Attract or GameModule.SpawnSelect;

    /// <summary>Before a frame of the game's.</summary>
    public void FrameStarting()
    {
        if (!adventure.IsPlus || IsFileWrittenOrRead) return;
        DigInGrove();
        foreach (var sprite in Game.Actors.OfType<Sprite>())
            Hide(sprite.GameType, sprite.State == SpriteState.Initializing, sprite);
        // From one room to the next, by a door or by stairs, the game puts people there and sets them up in one frame.
        if (Game.World.Module != GameModule.Dungeon || Game.World.IsPlaying || Game.World.Room is not { } room) return;
        foreach (var one in Game.World.Rooms[room].Definition.Sprites) Hide((SpriteId)one.Type, true, null);
    }

    // The boy has lent his shovel, and Link has a flute in its place: in the grove, it is the shovel until he has dug up the boy's.
    private void DigInGrove()
    {
        bool digs = Game.World.IsPlaying && !Game.World.IsIndoors && Game.World.Area == AreaId.HauntedGrove && HasLentShovel(treasury) && !IsFluteDugUp(treasury) &&
            Game.File[FileField.ShovelOrFlute] > Shovel;
        if (digs)
        {
            Conceal(FileField.ShovelOrFlute, Shovel);
            // Keep the Shovel remembers from the first adventure that the flute was dug up here, and takes away another.
            var shovels = Game.Mods.Find("KeepTheShovel")?.Context?.FileData;
            if (shovels?.Get("groveEmptied", false) == true) shovels.Set("groveEmptied", false);
        }
        if (digs != _digs && Game.World.IsPlaying && Game.Items.Equipped?.YItem == ItemId.Flute) Game.Items[ItemId.Flute].Equip();    // (shown on the item box)
        _digs = digs;
    }

    private bool _digs;

    /// <summary>One comes in outdoors: the game may set it up in this very frame.</summary>
    public void Loading(SpriteLoadingArgs e)
    {
        if (adventure.IsPlus) Hide(e.Type, true, null);
    }

    private void Hide(SpriteId type, bool comesIn, Sprite sprite)
    {
        foreach (var one in _all)
        {
            if (one.Type != type || !comesIn && !(one.Always && IsNear(sprite)) || one.Knows()) continue;
            if (Game.File[one.Field] is var level && level > one.Seen && level != Gift.WithTheSmiths) Conceal(one.Field, one.Seen);
        }
    }

    private void Conceal(FileField field, int seen)
    {
        if (_hidden.TryAdd(field, Game.File[field])) Game.File[field] = seen;
    }

    /// <summary>Link is given something: he has what he has.</summary>
    public void Giving(ItemGivingArgs e) => FrameEnded();

    // The catfish speaks from the middle of his pool, the boy sees Link from afar, and the fortune teller sits behind his table.
    private static bool IsNear(Sprite sprite) => sprite != null && (sprite.GameType is SpriteId.Catfish or SpriteId.FluteKid or SpriteId.FortuneTeller || sprite.DistanceTo(Game.Link) < Near);

    public void FrameEnded()
    {
        foreach (var (field, level) in _hidden) Game.File[field] = Math.Max(level, Game.File[field]);
        _hidden.Clear();
    }

    private int? _powerBefore;    // what the magic took of Link before the bat had spoken, until he has closed its text

    /// <summary>The bat in the cave gives half magic: to Link who has it, half of that, and then a bigger meter.</summary>
    public void TextShowing(MessageShowingArgs e)
    {
        if (adventure.IsPlus && e.Message.Id == MessageId.MadBatterHalfMagic) _powerBefore = _hidden.GetValueOrDefault(FileField.MagicUse, Game.File[FileField.MagicUse]);
    }

    public void Update()
    {
        if (_powerBefore is not { } before || !Game.World.IsPlaying) return;
        _powerBefore = null;
        if (before == HalfMagic) Game.File[FileField.MagicUse] = QuarterMagic;
        treasury.FindMagic(BatsGift, isMore: before == QuarterMagic);
    }
}
