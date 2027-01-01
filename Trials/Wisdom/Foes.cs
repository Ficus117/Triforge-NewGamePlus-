using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>The enemies of a room: they come when it calls them, in the look of the game's water palace.</summary>
internal sealed class Foes(TrialRoom room)
{
    private static readonly RoomId s_water = (RoomId)0x26, s_cells = (RoomId)0x80;    // (rooms of the game that have their pictures: the Swamp Palace, the castle's cells)

    private readonly List<Sprite> _there = [];
    private bool _called;

    /// <summary>Those called are beaten.</summary>
    public bool AreBeaten => _called && _there.All(one => !one.Exists);

    public void Call(EnemyId id, int x, int y)
    {
        _called = true;
        var rooms = Game.World.Rooms;
        var pictures = rooms[id == EnemyId.BallAndChainTrooper ? s_cells : s_water];
        if (Game.Enemies[id].Spawn(rooms.WorldX(room.Id, x), rooms.WorldY(room.Id, y), one => one.NeverStaysDead = true) is not { } foe) return;
        foe.PicturesFrom = pictures;
        _there.Add(foe);
    }

    /// <summary>They are gone at once, without a fight: their water ran off, or came.</summary>
    public void Dismiss()
    {
        foreach (var foe in _there.Where(one => one.Exists)) foe.Remove();
        Forget();
    }

    /// <summary>Another room, another time: the game has taken them away.</summary>
    public void Forget()
    {
        _there.Clear();
        _called = false;
    }
}
