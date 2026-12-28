using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The soldier with the cannon: the game has his pictures and his behavior, and never places him. In New Game + he has
/// his posts: the castle's grounds and the road to Kakariko once Zelda is safe, and the halls of Agahnim's tower.
/// </summary>
internal sealed class Cannoneers
{
    private readonly record struct Post(int X, int Y);    // (16-pixel tiles from the area's or the room's top left)

    private const AreaId Castle = (AreaId)0x1B, RoadToKakariko = (AreaId)0x1A;

    private static readonly (AreaId Area, Post Post)[] s_outdoors =
    [
        (Castle, new(21, 29)), (Castle, new(42, 29)),    // the two sides of the courtyard
        (Castle, new(8, 28)), (Castle, new(54, 30)),     // the grounds outside of the walls
        (RoadToKakariko, new(24, 18)),
    ];

    private static readonly (RoomId Room, Post Post, bool Lower)[] s_tower =
    [
        ((RoomId)0xE0, new(7, 5), false), ((RoomId)0xD0, new(20, 26), false), ((RoomId)0xB0, new(23, 11), false), ((RoomId)0x40, new(24, 19), true),
    ];

    private readonly Adventure _adventure;
    private bool _areInTower;

    public Cannoneers(Adventure adventure)
    {
        _adventure = adventure;
        Game.Rules.Enemies.LetSpritesWorkAnywhere();
        foreach (var (area, post) in s_outdoors) Game.World.Areas[area].AddSprite(post.X, post.Y, SpriteId.CannonTrooper);
        adventure.Changed += ManTower;
    }

    /// <summary>One is about to come in outdoors: not in the first adventure, nor in the rainy night.</summary>
    public void Loading(SpriteLoadingArgs e)
    {
        if (e.Type == SpriteId.CannonTrooper && (!_adventure.IsPlus || Game.Story.Progress < StoryProgress.ZeldaRescued)) e.Cancel = true;
    }

    // The game reads a room's sprites from its definition as Link comes in.
    private void ManTower()
    {
        if (_areInTower == _adventure.IsPlus) return;
        _areInTower = _adventure.IsPlus;
        foreach (var (id, post, lower) in s_tower)
        {
            var cannoneer = new RoomSprite(SpriteId.CannonTrooper, post.X, post.Y, lower);
            Game.World.Rooms[id].Change(room =>
            {
                if (_areInTower) room.Sprites.Add(cannoneer);
                else room.Sprites.Remove(cannoneer);
            });
        }
    }
}
