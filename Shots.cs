using Triforge.Api;

namespace NewGamePlus;

/// <summary>The rods shoot three at once, and a block of Somaria bursts in eight directions: the game's own shots, more of them.</summary>
internal sealed class Shots
{
    private const int Slots = 10;                      // (the game's, for all that Link's items put in the world)
    private const double Aside = 0.35, Slanted = 0.7;  // (a rod's shots at the sides; a burst's between two others)

    private readonly Treasury _treasury;
    private readonly List<Ancilla> _shot = new();
    private readonly HashSet<int> _added = new();    // the slots of those added in the last frame: the game tells of them too

    public Shots(Treasury treasury)
    {
        _treasury = treasury;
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

    /// <summary>After a frame: the others leave beside those the game has just shot.</summary>
    public void Update()
    {
        _added.Clear();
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
        int free = -1;
        for (int k = Slots - 1; k >= 0 && free < 0; k--)
            if (memory.ancilla_type[k] == 0) free = k;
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
