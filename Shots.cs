using System.Reflection;
using Triforge.Api;

namespace NewGamePlus;

/// <summary>The rods shoot three at once, and a block of Somaria bursts in eight directions: the game's own shots, more of them.</summary>
internal sealed class Shots
{
    private const int GameSlots = 5;                   // (the game's for shots: the next five share some of their memory)
    private const int Slots = 26;                      // for all that Link's items put in the world (the game's: 10)
    private const double Aside = 0.35, Slanted = 0.7;  // (a rod's shots at the sides; a burst's between two others)

    // The modding API has a limit to raise, and the game then takes the new places by itself; no call asks for one.
    private static readonly MethodInfo s_freeSlot = AppDomain.CurrentDomain.GetAssemblies()
        .Select(one => one.GetType("Triforge.ZeldaGame.ExtAncillaSlots")).FirstOrDefault(type => type != null)?
        .GetMethod("FreeAncilla", BindingFlags.Public | BindingFlags.Static, Type.EmptyTypes);

    private readonly Treasury _treasury;
    private readonly List<Ancilla> _shot = new();
    private readonly HashSet<int> _added = new();    // the slots of those added in the last frame: the game tells of them too

    private int? _slotsBefore;                       // the limit there is without the mod, while it has raised it

    public Shots(Treasury treasury)
    {
        _treasury = treasury;
        treasury.Changed += MakeRoom;
        foreach (var id in new[] { AncillaId.FireRodShot, AncillaId.IceRodShot, AncillaId.SomariaBullet })
            Game.Ancillas[id].Spawned.Subscribe(e =>
            {
                if (e.Actor is Ancilla shot && !_added.Contains(shot.Slot) && treasury[TreasureOf(id)] > 0) _shot.Add(shot);
            });
    }

    private static Treasure TreasureOf(AncillaId shot) => shot switch
    {
        AncillaId.FireRodShot => Treasure.FireRod, AncillaId.IceRodShot => Treasure.IceRod, _ => Treasure.Somaria,
    };

    private void MakeRoom()
    {
        var limits = Game.Link.Limits;
        bool isNeeded = _treasury[Treasure.FireRod] + _treasury[Treasure.IceRod] + _treasury[Treasure.Somaria] > 0;
        if (isNeeded && _slotsBefore == null)
        {
            _slotsBefore = limits.MaxAncillas;
            limits.MaxAncillas = Math.Max(limits.MaxAncillas, Slots);
        }
        else if (!isNeeded && _slotsBefore is { } before)
        {
            limits.MaxAncillas = before;
            _slotsBefore = null;
        }
    }

    // One of the places past the game's, or one of the game's own for shots; -1: none.
    private static int FreeSlot()
    {
        if (s_freeSlot?.Invoke(null, null) is int slot and >= 0) return slot;
        for (int k = GameSlots - 1; k >= 0; k--)
            if (Game.Memory.ancilla_type[k] == 0) return k;
        return -1;
    }

    /// <summary>After a frame: the others leave beside those the game has just shot.</summary>
    public void Update()
    {
        _added.Clear();
        if (!Game.World.IsPlaying) _shot.Clear();    // (as Link dies, the letters of "Game over" stand in the places of the shots)
        foreach (var shot in _shot.Where(s => s.Exists))
        {
            int x = shot.VelocityX, y = shot.VelocityY;
            if (shot.Id != AncillaId.SomariaBullet)
            {
                Add(shot, x - (int)(y * Aside), y + (int)(x * Aside));
                Add(shot, x + (int)(y * Aside), y - (int)(x * Aside));
            }
            else Add(shot, (int)((x - y) * Slanted), (int)((x + y) * Slanted));    // (each of the four, and one an eighth of a turn on)
        }
        _shot.Clear();
    }

    public void Forget()
    {
        _shot.Clear();
        _added.Clear();
    }

    // The same shot once more, flying another way. None when the game has no place left for it.
    private void Add(Ancilla shot, int velocityX, int velocityY)
    {
        var memory = Game.Memory;
        int free = FreeSlot();
        if (free < 0) return;
        foreach (var field in new[]
                 {
                     memory.ancilla_x_lo, memory.ancilla_x_hi, memory.ancilla_y_lo, memory.ancilla_y_hi, memory.ancilla_z, memory.ancilla_dir,
                     memory.ancilla_floor, memory.ancilla_floor2, memory.ancilla_step, memory.ancilla_timer, memory.ancilla_aux_timer,
                     memory.ancilla_item_to_link, memory.ancilla_numspr, memory.ancilla_objprio, memory.ancilla_arr3, memory.ancilla_arr4,
                     memory.ancilla_arr25, memory.ancilla_L, memory.ancilla_U, memory.ancilla_tile_attr, memory.ancilla_type,
                 })
            field[free] = field[shot.Slot];
        memory.ancilla_x_vel[free] = (byte)velocityX;
        memory.ancilla_y_vel[free] = (byte)velocityY;
        _added.Add(free);
    }
}
