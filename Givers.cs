using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The people and things that go by what Link has: King Zora leaves once Link has the flippers, the Sanctuary's priest
/// lies dying once he has the Master Sword... In a new adventure they must not know it yet. They look at the game file
/// themselves, so it does not show Link's things while they look: in the frame the game sets them up in, or as long as
/// Link is near them. What was hidden is back before the frame is over.
/// </summary>
internal sealed class Givers(Adventure adventure, Treasury treasury)
{
    private const int Near = 40, SwordOfTheUncle = 1;

    /// <summary>Someone who must not know what Link has.</summary>
    /// <param name="Type">Who.</param>
    /// <param name="Field">What of Link's he looks at.</param>
    /// <param name="Seen">What he sees instead.</param>
    /// <param name="Always">He looks at it all the time, not only as he comes in.</param>
    /// <param name="Knows">From when on he may know.</param>
    private readonly record struct Unaware(SpriteId Type, FileField Field, int Seen, bool Always, Func<bool> Knows);

    private readonly Unaware[] _all =
    [
        new(SpriteId.KingZora, FileField.Flippers, 0, false, Gave(treasury, SpriteId.KingZora, ReceiptId.Flippers)),
        new(SpriteId.SickKid, FileField.BugNet, 0, false, Gave(treasury, SpriteId.SickKid, ReceiptId.BugNet)),
        new(SpriteId.DashItem, FileField.Book, 0, false, Gave(treasury, SpriteId.DashItem, ReceiptId.BookOfMudora)),
        new(SpriteId.LostOldMan, FileField.Mirror, 0, false, Gave(treasury, SpriteId.LostOldMan, ReceiptId.MagicMirror)),
        new(SpriteId.MedallionTablet, FileField.Ether, 0, false, Gave(treasury, SpriteId.MedallionTablet, ReceiptId.Ether)),
        new(SpriteId.MedallionTablet, FileField.Bombos, 0, false, Gave(treasury, SpriteId.MedallionTablet, ReceiptId.Bombos)),
        new(SpriteId.Elder, FileField.Boots, 0, true, Gave(treasury, SpriteId.Elder, ReceiptId.PegasusBoots)),
        new(SpriteId.Catfish, FileField.Quake, 0, true, Gave(treasury, SpriteId.Catfish, ReceiptId.Quake)),
        new(SpriteId.UncleAndPriest, FileField.Sword, SwordOfTheUncle, false, () => adventure.HasDrawnMasterSword),
        new(SpriteId.Zelda, FileField.Sword, SwordOfTheUncle, false, () => adventure.HasDrawnMasterSword),
        new(SpriteId.AgahnimBarrier, FileField.Sword, SwordOfTheUncle, true, () => adventure.HasDrawnMasterSword),
    ];

    private static Func<bool> Gave(Treasury treasury, SpriteId giver, ReceiptId gift) => () => treasury.WasFound(Treasury.PlaceOf(giver, gift));

    // What does not show in this frame, with what it is.
    private readonly Dictionary<FileField, int> _hidden = new();

    /// <summary>The smiths ask no longer whether the sword is good enough: they work on it once in each adventure, at once.</summary>
    public bool? SmithsGive() => !adventure.IsPlus || Game.File[FileField.Sword] < 3 ? null
        : !treasury.WasFound(Treasury.PlaceOf(SpriteId.Smithy, ReceiptId.TemperedSword));

    /// <summary>Before a frame of the game's.</summary>
    public void FrameStarting()
    {
        if (!adventure.IsPlus) return;
        foreach (var sprite in Game.Actors.OfType<Sprite>())
            Hide(sprite.GameType, sprite.State == SpriteState.Initializing, sprite);
    }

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
            if (Game.File[one.Field] is var level && level > one.Seen && level != Gift.WithTheSmiths && _hidden.TryAdd(one.Field, level))
                Game.File[one.Field] = one.Seen;
        }
    }

    // The catfish speaks from the middle of his pool.
    private static bool IsNear(Sprite sprite) => sprite != null && (sprite.GameType == SpriteId.Catfish || sprite.DistanceTo(Game.Link) < Near);

    public void FrameEnded()
    {
        foreach (var (field, level) in _hidden) Game.File[field] = Math.Max(level, Game.File[field]);
        _hidden.Clear();
    }

    private bool _quarter;

    /// <summary>The bat in the cave gives half magic: to Link who has it, half of that.</summary>
    public void TextShowing(MessageShowingArgs e)
    {
        if (adventure.IsPlus && e.Message.Id == MessageId.MadBatterHalfMagic && Game.File[FileField.MagicUse] > 0) _quarter = true;
    }

    public void Update()
    {
        if (!_quarter) return;
        _quarter = false;
        Game.File[FileField.MagicUse] = 2;
    }
}
