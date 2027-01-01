using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The treasures' levels. What Link finds and has already is not given again (the game would put the uncle's sword in
/// place of the Golden Sword): it gains a level, until it has as many as one adventure gives. New Game + gives them all;
/// what Link misses there he finds in a later one, and rupees in place of the rest.
/// </summary>
internal sealed class Treasury(ModFileData file, Adventure adventure)
{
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

    /// <summary>
    /// The levels one adventure gives: one for each of the game's kinds of it (the uncle's sword, the pedestal's, the
    /// smiths', the fairy's), or for each of the five things that are worth magic.
    /// </summary>
    public static int HighestOf(Treasure treasure) => treasure switch
    {
        Treasure.Magic => 5,
        Treasure.Sword => 4,
        Treasure.Shield or Treasure.Mail or Treasure.Bow or Treasure.Gloves or Treasure.Boomerang => 2,
        _ => 1,
    };

    // (up to 0.2.9 every adventure gave more of them)
    public int this[Treasure treasure] => adventure.IsPlus ? Math.Min(_levels.GetValueOrDefault(treasure.ToString()), HighestOf(treasure)) : 0;

    /// <summary>It has all its levels.</summary>
    public bool IsComplete(Treasure treasure) => this[treasure] >= HighestOf(treasure);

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
        if (e.Item == ReceiptId.Mushroom) { Find(PlaceOf(SpriteId.Mushroom, e.Item), e.Item); return; }    // (for the witch: Givers)
        if (_fairyGivesBack && e.Source.SpriteType == SpriteId.FairyPond) { GivingBack(e); return; }
        if (Gift.IsBombs(e.Item)) { GivingBombs(e); return; }
        if (Gift.IsBottleTooMany(e.Item)) { GivingBottle(e); return; }
        var item = BeforeSubstitution(e);
        if (Gift.Of(item) is not { IsOwned: true } gift) return;
        bool isFirst = Find(PlaceOf(e.Source, item), item);
        if (isFirst && !IsComplete(gift.Treasure))
        {
            e.Item = item;
            GiveLevel(e, gift);
        }
        else if (item == e.Item) e.Item = isFirst ? ReceiptId.ThreeHundredRupees : ReceiptId.TwentyRupees;
    }

    // What a chest gives in place of these three, when Link has one already: rupees and arrows. The game exchanges them
    // before anyone is told of the item.
    private static readonly Dictionary<ReceiptId, ReceiptId> s_substitutes = new()
    {
        [ReceiptId.Lamp] = ReceiptId.FiveRupees, [ReceiptId.Boomerang] = ReceiptId.TenArrows, [ReceiptId.MagicBoomerang] = ReceiptId.ThreeHundredRupees,
    };

    private static ReceiptId BeforeSubstitution(ItemGivingArgs e) =>
        e.Source is { Kind: ItemSourceKind.Chest, Room: { } room } && room.Chests.ElementAtOrDefault(e.Source.ChestIndex) is { } chest &&
        s_substitutes.TryGetValue(chest.Item, out var substitute) && substitute == e.Item ? chest.Item : e.Item;

    /// <summary>
    /// The fairy of a pond says that she gives back what Link threw in: she has nothing better. And the smiths, with their
    /// work just done, that the sword can't be made stronger: its new level is told instead.
    /// </summary>
    public void TextShowing(MessageShowingArgs e)
    {
        if (e.Message.Id == MessageId.MysteriousPondGivesBack) _fairyGivesBack = true;
        if (e.Text == _told) return;
        if (e.Message.Id == MessageId.SmithyCantImprove && _told != null)
        {
            e.Text = _told;
            Words.WasSaid(_told);
        }
        _told = null;
    }

    // Link does not have it at this moment: it lies in the pond.
    private void GivingBack(ItemGivingArgs e)
    {
        _fairyGivesBack = false;
        if (!s_bestOfFairies.Contains(e.Item) || Gift.Of(e.Item) is not { } gift || IsComplete(gift.Treasure) || !Find(PlaceOf(e.Source, e.Item), e.Item)) return;
        Game.File[gift.Field] = gift.Value;
        GiveLevel(e, gift);
    }

    private void GivingBombs(ItemGivingArgs e)
    {
        if (IsComplete(Treasure.Bombs) || !Find(FirstBombs, e.Item)) return;
        Game.Link.Bombs += e.Item == ReceiptId.TenBombs ? 10 : 3;
        GiveLevel(e, Treasure.Bombs, e.Item);
    }

    // The first one too many has all four hold twice as much, the others are worth a piece of heart.
    private void GivingBottle(ItemGivingArgs e)
    {
        if (!IsComplete(Treasure.Bottles)) GiveLevel(e, Treasure.Bottles, e.Item);
        else e.Item = ReceiptId.PieceOfHeart;
    }

    /// <summary>What no place of the game gives, but a trial's chest: in every further adventure it is worth rupees.</summary>
    public void GivingOwn(ItemGivingArgs e, Treasure treasure, ReceiptId shown)
    {
        if (IsComplete(treasure)) e.Item = ReceiptId.ThreeHundredRupees;
        else GiveLevel(e, treasure, shown);
    }

    /// <summary>The magic given at this place: a bigger meter too, if Link has all the rest already.</summary>
    public void FindMagic(string place, bool isMore)
    {
        if (!_found.Add(place)) return;
        file.Set("Found", _found);
        if (isMore && !IsComplete(Treasure.Magic)) Raise(Treasure.Magic);
    }

    // The treasure held up is Link's own, a level higher.
    private void GiveLevel(ItemGivingArgs e, Gift gift) => GiveLevel(e, gift.Treasure, (Gift.BestOf(gift.Treasure) ?? gift).Receipt);

    private void GiveLevel(ItemGivingArgs e, Treasure treasure, ReceiptId shown)
    {
        e.GivesNothing = true;
        e.Picture = GreenItems.PictureOf(treasure, shown, this[treasure] + 1);
        Raise(treasure);
    }

    /// <summary>What is given at this place was found in this adventure.</summary>
    public bool WasFound(string place) => _found.Contains(place);

    /// <summary>This was found in this adventure, wherever it was.</summary>
    public bool WasFound(ReceiptId item) => _found.Contains(item.ToString());

    // Found for the first time in this adventure: true.
    private bool Find(string place, ReceiptId item)
    {
        if (!_found.Add(place)) return false;
        _found.Add(item.ToString());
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
        Words.Say(_told);
    }

    private static string PlaceOf(ItemSource source, ReceiptId item) =>
        source.Kind == ItemSourceKind.Chest ? $"{source.Room?.Id}.{source.ChestIndex}" : PlaceOf(source.SpriteType, item);

    /// <summary>The place of a gift of a person's, or of a treasure lying there.</summary>
    public static string PlaceOf(SpriteId? giver, ReceiptId item) => $"{giver}.{item}";
}
