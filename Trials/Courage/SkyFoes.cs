using Triforge.Api;

namespace NewGamePlus;

/// <summary>The enemies of a room of islands, each drawn as in a room of the game that has it. They are there each time Link comes in.</summary>
internal sealed class SkyFoes(params (SpriteId Type, int X, int Y)[] all) : SkyThing
{
    private static readonly Dictionary<SpriteId, int> s_homes = new()
    {
        [SpriteId.Keese] = 0x64, [SpriteId.BlueArcher] = 0x40, [SpriteId.Wizzrobe] = 0xA1, [SpriteId.RedJavelinSoldier] = 0xB0,
        [SpriteId.BlueSwordSoldier] = 0x40, [SpriteId.Stalfos] = 0x45,
    };

    public override void Arrive()
    {
        foreach (var (type, x, y) in all)
        {
            var foe = Game.Sprites[type].SpawnAnyway(Room.WorldX(x * 16), Room.WorldY(y * 16));
            if (foe != null && s_homes.TryGetValue(type, out int home)) foe.PicturesFrom = Game.World.Rooms[(RoomId)home];
        }
    }
}
