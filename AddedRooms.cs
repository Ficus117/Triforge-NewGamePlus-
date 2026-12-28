using System.Collections;
using System.Reflection;
using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The rooms that mods add to the game's: Open Dungeons joins the rooms of a dungeon into larger ones, and Link opens
/// their chests and doors instead of the game's. Triforge keeps what was done in them beside the game file. The modding
/// API forgets it room by room, and has no call that tells which rooms there are: they are looked up by the engine's names.
/// </summary>
internal static class AddedRooms
{
    private static readonly Type s_store = AppDomain.CurrentDomain.GetAssemblies()
        .Select(one => one.GetType("Triforge.ZeldaGame.RoomStore")).FirstOrDefault(type => type != null);

    /// <summary>What was done in them.</summary>
    /// <param name="Flags">By room: the chests, the keys, the boss, the parts seen.</param>
    /// <param name="Doors">By room: the doors opened.</param>
    /// <param name="Chests">By room: the opened chests from the seventh on.</param>
    public sealed record State(Dictionary<int, ushort> Flags, Dictionary<int, ulong> Doors, Dictionary<int, HashSet<int>> Chests);

    private static Dictionary<int, ushort> Flags => Named<Dictionary<int, ushort>>("ExtFlags");
    private static Dictionary<int, ulong> Doors => Named<Dictionary<int, ulong>>("ExtDoors");
    private static Dictionary<int, HashSet<int>> Chests => Named<Dictionary<int, HashSet<int>>>("ExtChestsOpen");

    // Null: no mod has added a room, or this Triforge keeps it elsewhere.
    private static T Named<T>(string name) where T : class => s_store?.GetField(name, BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as T;

    /// <summary>A mod has added rooms.</summary>
    public static bool AreThere => Flags != null;

    public static State Keep() => new(Copy(Flags), Copy(Doors), Copy(Chests));

    private static Dictionary<int, T> Copy<T>(Dictionary<int, T> of) => of == null ? new() : new(of);

    /// <summary>All of them as if Link had never been there.</summary>
    public static void Forget()
    {
        foreach (int room in RoomsOf(Flags).Concat(RoomsOf(Doors)).Concat(RoomsOf(Chests)).Distinct().ToList())
            if (Game.World.Rooms.IsNewRoomId((RoomId)room)) Game.World.Rooms[(RoomId)room].ForgetState();
    }

    private static IEnumerable<int> RoomsOf(IDictionary of) => of == null ? [] : of.Keys.Cast<int>();

    public static void PutBack(State state)
    {
        Forget();
        Fill(Flags, state.Flags);
        Fill(Doors, state.Doors);
        Fill(Chests, state.Chests);
    }

    private static void Fill<T>(Dictionary<int, T> into, Dictionary<int, T> from)
    {
        if (into == null || from == null) return;
        foreach (var (room, value) in from) into[room] = value;
    }
}
