using Triforge.Api;

namespace NewGamePlus;

/// <summary>What goes into a bottle is enough for two: used once, the bottle still holds the other half.</summary>
internal sealed class DoubleBottles(Treasury treasury, ModFileData file, ModImage two)
{
    private const int Bottles = 4;
    private const string Kept = "SecondHelpings";
    private const int OnY = 11;                          // (the game's number of a bottle on Y)
    private const int Menus = 0x0E, ItemMenu = 1;        // (the game's module and step of its item menu)
    private const int BadgeX = 51, BadgeY = 32;          // (the item box's lower right corner on the screen)

    private readonly BottleContent[] _held = new BottleContent[Bottles];
    private HashSet<int> _doubled = new();    // the bottles (0-3) that hold two

    private bool IsEquippedDoubled => treasury[Treasure.Bottles] > 0 && Game.Items.EquippedBottle is { } bottle && _doubled.Contains(bottle.Number - 1);

    public void Read()
    {
        _doubled = file.Get(Kept, new HashSet<int>());
        for (int i = 0; i < Bottles; i++) _held[i] = Game.Items.Bottles[i].Content;
    }

    private static bool IsFull(BottleContent content) => content is >= BottleContent.RedPotion and <= BottleContent.GoodBee;

    public void Update()
    {
        if (treasury[Treasure.Bottles] == 0) return;
        for (int i = 0; i < Bottles; i++)
        {
            var (before, now) = (_held[i], Game.Items.Bottles[i].Content);
            if (now == before || now == BottleContent.None) continue;    // (none: it lies in a fairy's pond)
            if (now == BottleContent.Empty && IsFull(before) && _doubled.Contains(i))
            {
                Set(i, false);
                Game.Items.Bottles[i].Content = before;
                continue;
            }
            Set(i, IsFull(now));
            _held[i] = now;
        }
        ShowBadge();
    }

    // A small 2 on the bottle in the item box.
    private void ShowBadge()
    {
        var memory = Game.Memory;
        if (memory.current_item_y != OnY || !IsEquippedDoubled || !Game.Graphics.IsHudShown) return;
        if (memory.main_module_index == Menus && memory.submodule_index == ItemMenu) return;
        Game.Graphics.DrawHud(two, 0, BadgeX, BadgeY);
    }

    private void Set(int bottle, bool doubled)
    {
        if (doubled ? _doubled.Add(bottle) : _doubled.Remove(bottle)) file.Set(Kept, _doubled);
    }
}
