using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The buttons Link uses his items with: Y, and X, L and R with the items the player has put on them. Triforge's own event
/// tells of Y only, and also when Link has no hand free (the flute's bird has him, he swims, he was just hit).
/// </summary>
internal sealed class ItemButtons
{
    /// <summary>The game's numbers of the items.</summary>
    public const int Bombs = 1, Flute = 8, Bombos = 15, Ether = 16, Quake = 17, Mirror = 20;

    // Where the game keeps the item of each button: its place in the item menu.
    private static readonly (Buttons Button, int Address)[] s_others = [(Buttons.X, 0x656), (Buttons.L, 0x657), (Buttons.R, 0x658)];
    private const int Features = 0x64C, ItemsOnLR = 2;    // (the player's option)

    // The items of the menu's places, from the bow on.
    private static readonly int[] s_items = [0, 3, 2, 14, Bombs, 10, 5, 6, Bombos, Ether, Quake, 9, 4, Flute, 7, 12, 11, 18, 13, 19, Mirror];

    private readonly List<(int Item, Func<bool> Takes)> _takers = new();
    private Buttons _before, _taken;    // held a frame ago; pressed for the mod, and not let go yet

    /// <summary>The item used last.</summary>
    public int Last { get; private set; }

    /// <summary>What the mod does as Link is about to use an item. It returns true when the game must not use it as well.</summary>
    public void When(int item, Func<bool> takes) => _takers.Add((item, takes));

    /// <summary>Before a frame.</summary>
    public void InputRead(InputArgs e)
    {
        Buttons held = e.Held, pressed = held & ~_before;
        _before = held;
        _taken &= held;
        if (pressed != 0 && IsFree)
        {
            Press(pressed, Buttons.Y, Game.Memory.current_item_y);
            if ((Game.Memory.Byte(Features) & ItemsOnLR) != 0)
                foreach (var (button, address) in s_others) Press(pressed, button, s_items.ElementAtOrDefault(Game.Memory.Byte(address)));
        }
        e.Held = held & ~_taken;
    }

    private void Press(Buttons pressed, Buttons button, int item)
    {
        if ((pressed & button) == 0 || item == 0) return;
        Last = item;
        foreach (var (one, takes) in _takers)
            if (one == item && takes())
            {
                _taken |= button;
                return;
            }
    }

    // As the game has it, before it looks at the items.
    private static bool IsFree
    {
        get
        {
            var memory = Game.Memory;
            return Game.World.IsPlaying && Game.Link.State == LinkState.Ground && memory.flag_is_link_immobilized == 0 && memory.link_auxiliary_state == 0 &&
                memory.link_incapacitated_timer == 0 && (memory.link_state_bits | memory.link_grabbing_wall | memory.link_unk_master_sword) == 0 &&
                (memory.link_item_in_hand | memory.link_position_mode) == 0 && memory.is_archer_or_shovel_game == 0 && memory.button_b_frames is 0 or >= 9;
        }
    }
}
