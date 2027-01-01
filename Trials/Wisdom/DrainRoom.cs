using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>The drain under the hall: pots with fairies, and the door of the one who drank the third basin.</summary>
internal sealed class DrainRoom : PlainRoom
{
    private static readonly (int X, int Y)[] s_pots = [(32, 88), (32, 112), (208, 88), (208, 112)];

    public DrainRoom(Temple temple, RoomId id) : base(temple, id, 256, 224, 64)
    {
        Up = AddFoot();
        ToBoss = AddDoor(112, Lock.BigKey, "BossDoor");
    }

    public Way Up { get; }
    public Way ToBoss { get; }

    protected override void Placed()
    {
        for (int i = 0; i < s_pots.Length; i++)
            Props.Pot(Id, s_pots[i].X, s_pots[i].Y, i % 2 == 0 ? RoomSecretKind.Fairy : RoomSecretKind.FullMagic);
    }

    protected override void Lay()
    {
        base.Lay();
        foreach (var (x, y) in s_pots) Set(x, y, 16, 16, null);
    }
}
