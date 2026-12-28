using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The treasures' levels. What Link finds and has already is not given again (the game would put the uncle's sword in
/// place of the Golden Sword): it gains a level, once at each place in each adventure.
/// </summary>
internal sealed class Treasury(ModFileData file, Adventure adventure)
{
    private const int Highest = 5;
    private const string FirstBombs = "Bombs";    // (they are found in many places: the first of each adventure count)

    // What the fairies of the ponds make better: of the best there is, they give the same back.
    private static readonly HashSet<ReceiptId> s_bestOfFairies =
        [ReceiptId.MagicBoomerang, ReceiptId.FireShield, ReceiptId.MirrorShield, ReceiptId.BowAndSilverArrows, ReceiptId.GoldenSword];

    private Dictionary<string, int> _levels = new();
    private HashSet<string> _found = new();
    private bool _fairyGivesBack;
    private string _told;    // the text of the level gained last, until another text shows

    /// <summary>A treasure has gained a level.</summary>
    public event Action Changed;

    /// <summary>The mirror and the bottles do all they can at their first level.</summary>
    public static int HighestOf(Treasure treasure) => treasure is Treasure.Mirror or Treasure.Bottles ? 1 : Highest;

    public int this[Treasure treasure] => adventure.IsPlus ? _levels.GetValueOrDefault(treasure.ToString()) : 0;

    public void Read()
    {
        _levels = file.Get("Levels", new Dictionary<string, int>());
        _found = file.Get("Found", new HashSet<string>());
        Changed?.Invoke();
    }

    /// <summary>The game is about to give Link an item.</summary>
    public void Giving(ItemGivingArgs e)
    {
        if (!adventure.IsPlus || e.ModItem != null || e.GivesNothing) return;
        if (_fairyGivesBack && e.Source.SpriteType == SpriteId.FairyPond) { GivingBack(e); return; }
        if (Gift.IsBombs(e.Item)) { GivingBombs(e); return; }
        if (Gift.IsBottleTooMany(e.Item)) { GivingBottle(e); return; }
        if (Gift.Of(e.Item) is not { IsOwned: true } gift) return;
        if (!Find(PlaceOf(e.Source, e.Item))) { e.Item = ReceiptId.TwentyRupees; return; }
        if (this[gift.Treasure] >= HighestOf(gift.Treasure)) { e.Item = ReceiptId.ThreeHundredRupees; return; }
        GiveLevel(e, gift);
    }

    /// <summary>
    /// The fairy of a pond says that she gives back what Link threw in: she has nothing better. And the smiths, with their
    /// work just done, that the sword can't be made stronger: its new level is told instead.
    /// </summary>
    public void TextShowing(MessageShowingArgs e)
    {
        if (e.Message.Id == MessageId.MysteriousPondGivesBack) _fairyGivesBack = true;
        if (e.Text == _told) return;
        if (e.Message.Id == MessageId.SmithyCantImprove && _told != null) e.Text = _told;
        _told = null;
    }

    // Link does not have it at this moment: it lies in the pond.
    private void GivingBack(ItemGivingArgs e)
    {
        _fairyGivesBack = false;
        if (!s_bestOfFairies.Contains(e.Item) || Gift.Of(e.Item) is not { } gift || this[gift.Treasure] >= HighestOf(gift.Treasure) || !Find(PlaceOf(e.Source, e.Item))) return;
        Game.File[gift.Field] = gift.Value;
        GiveLevel(e, gift);
    }

    private void GivingBombs(ItemGivingArgs e)
    {
        if (this[Treasure.Bombs] >= Highest || !Find(FirstBombs)) return;
        Game.Link.Bombs += e.Item == ReceiptId.TenBombs ? 10 : 3;
        GiveLevel(e, Treasure.Bombs, e.Item);
    }

    // The first one too many has all four hold twice as much, the others are worth a piece of heart.
    private void GivingBottle(ItemGivingArgs e)
    {
        if (this[Treasure.Bottles] < HighestOf(Treasure.Bottles)) GiveLevel(e, Treasure.Bottles, e.Item);
        else e.Item = ReceiptId.PieceOfHeart;
    }

    // The treasure held up is Link's own, a level higher.
    private void GiveLevel(ItemGivingArgs e, Gift gift) => GiveLevel(e, gift.Treasure, (Gift.BestOf(gift.Treasure) ?? gift).Receipt);

    private void GiveLevel(ItemGivingArgs e, Treasure treasure, ReceiptId shown)
    {
        e.GivesNothing = true;
        e.Picture = Game.Items.ReceiptIcon(shown);
        Raise(treasure);
    }

    /// <summary>What is given at this place was found in this adventure.</summary>
    public bool WasFound(string place) => _found.Contains(place);

    // Found for the first time in this adventure: true.
    private bool Find(string place)
    {
        if (!_found.Add(place)) return false;
        file.Set("Found", _found);
        return true;
    }

    private void Raise(Treasure treasure)
    {
        int level = this[treasure] + 1;
        _levels[treasure.ToString()] = level;
        file.Set("Levels", _levels);
        Changed?.Invoke();
        string name = level == 1 && Might.NameOf(treasure, level) is var now && now != Might.NameOf(treasure, 0)
            ? $"The {Might.NameOf(treasure, 0)} became the {now}!" : $"{Might.NameOf(treasure, level)} +{level}!";
        _told = $"{name} {Might.Tell(treasure, level)}";
        Game.Texts.Show(_told);
    }

    private static string PlaceOf(ItemSource source, ReceiptId item) =>
        source.Kind == ItemSourceKind.Chest ? $"{source.Room?.Id}.{source.ChestIndex}" : PlaceOf(source.SpriteType, item);

    /// <summary>The place of a gift of a person's, or of a treasure lying there.</summary>
    public static string PlaceOf(SpriteId? giver, ReceiptId item) => $"{giver}.{item}";
}
