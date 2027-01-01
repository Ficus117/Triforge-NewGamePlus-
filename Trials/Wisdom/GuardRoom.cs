using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>The drowned guard: three waves of enemies while the floor floods and drains. They guard the big key.</summary>
internal sealed class GuardRoom : PlainRoom
{
    public GuardRoom(Temple temple, RoomId id, TrialChest key) : base(temple, id, 256, 272, 64)
    {
        Way = AddFoot(Lock.Bars);
        key.PutIn(this, 120, 72, () => Game.Link.Facing == Facing.Up);
    }

    public Way Way { get; }
}
