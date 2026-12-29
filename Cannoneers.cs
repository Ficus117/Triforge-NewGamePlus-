using System.Reflection;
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
        (Castle, new(23, 29)), (Castle, new(39, 33)),    // the two sides of the courtyard
        (Castle, new(8, 28)), (Castle, new(54, 30)),     // the grounds outside of the walls
        (RoadToKakariko, new(24, 18)),
    ];

    private static readonly (RoomId Room, Post Post, bool Lower)[] s_tower =
    [
        ((RoomId)0xE0, new(7, 5), false), ((RoomId)0xE0, new(21, 11), false), ((RoomId)0xB0, new(23, 11), false), ((RoomId)0x40, new(22, 25), true),
    ];

    // His pictures are among those the game loads for the ball and chain's soldier, in a part of the tower and nowhere outdoors.
    // The game can draw a sprite with its own pictures anywhere; the modding API's call for it does so for all sprites at once.
    private static readonly MethodInfo s_give = AppDomain.CurrentDomain.GetAssemblies()
        .Select(one => one.GetType("Triforge.Modding.OwnGraphics")).FirstOrDefault(type => type != null)?
        .GetMethod("Give", BindingFlags.Public | BindingFlags.Static, [typeof(SpriteId)]);

    private readonly Adventure _adventure;
    private readonly Action<string> _log;
    private bool _areReady, _canBeDrawn, _areInTower;

    public Cannoneers(Adventure adventure, Action<string> log)
    {
        _adventure = adventure;
        _log = log;
        adventure.Changed += ManTower;
    }

    /// <summary>A file is about to be played: he gets his pictures, and only then his posts. (The game takes a sprite's pictures
    /// from where it finds one; as long as he stands nowhere, that is the room of the ball and chain's soldier.)</summary>
    public void MakeReady()
    {
        if (_areReady) return;
        _areReady = true;
        _canBeDrawn = s_give?.Invoke(null, [SpriteId.CannonTrooper]) is true;
        if (_canBeDrawn)
            foreach (var (area, post) in s_outdoors) Game.World.Areas[area].AddSprite(post.X, post.Y, SpriteId.CannonTrooper);
        else _log("The cannon soldiers have no pictures in this version of Triforge: there are none.");
    }

    /// <summary>One is about to come in outdoors: not in the first adventure, nor in the rainy night.</summary>
    public void Loading(SpriteLoadingArgs e)
    {
        if (e.Type == SpriteId.CannonTrooper && (!_adventure.IsPlus || Game.Story.Progress < StoryProgress.ZeldaRescued)) e.Cancel = true;
    }

    // The game reads a room's sprites from its definition as Link comes in.
    private void ManTower()
    {
        if (!_canBeDrawn || _areInTower == _adventure.IsPlus) return;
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
