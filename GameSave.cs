using System.Reflection;
using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// Writes the game file played, with every mod's data of it, as the game's own "save and quit" does. The modding API has
/// no call for it: the game's own is looked up by its name.
/// </summary>
internal static class GameSave
{
    private static readonly MethodInfo s_save = AppDomain.CurrentDomain.GetAssemblies()
        .Select(one => one.GetType("Triforge.ZeldaGame.Messaging"))
        .FirstOrDefault(type => type != null)?
        .GetMethod("SaveGameFile", BindingFlags.Public | BindingFlags.Static, Type.EmptyTypes);

    public static Action<string> Log { get; set; }

    /// <summary>Saves now. Where this Triforge has no such method, the game saves in its own time.</summary>
    public static void Write()
    {
        if (s_save == null) Log("this version of Triforge can't be told to save: the game saves with the names of its credits");
        else s_save.Invoke(null, null);
    }
}
