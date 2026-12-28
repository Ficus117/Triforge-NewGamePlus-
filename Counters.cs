using System.Reflection;
using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// Link's hearts and magic past the game's limits. Triforge counts past them in the game files that are opened after a mod
/// has raised them, and then in all files. New Game + raises them for its own files, once it knows that the file opened is
/// one of them: the engine's own opening of a file is looked up by its name.
/// </summary>
internal static class Counters
{
    private const int GameHealth = 160;
    private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    // What Triforge has a stand-in of in the game file, in the game's range.
    private static readonly FileField[] s_counted = [FileField.HealthCapacity, FileField.Health, FileField.Magic, FileField.Bombs, FileField.Arrows];
    private const int Rupees = 0x360, RupeesShown = 0x362;    // (words)

    private static readonly Type s_stats = AppDomain.CurrentDomain.GetAssemblies()
        .Select(one => one.GetType("Triforge.ZeldaGame.ExtStats")).FirstOrDefault(type => type != null);
    private static readonly FieldInfo s_isOn = s_stats?.GetField("On", Any), s_lifted = typeof(LinkLimits).GetField("s_lifted", Any);
    private static readonly MethodInfo s_fromFile = s_stats?.GetMethod("FromGame", Any), s_open = typeof(LinkLimits).GetMethod("FileStarted", Any, Type.EmptyTypes);

    private static (int Hearts, int Magic)? s_before;    // the limits there are without the mod, while it has raised them
    private static bool s_onlyOurs;                      // no other mod has raised any

    private static bool IsOn => s_isOn?.GetValue(null) is true;

    /// <summary>In the file played there can be this many hearts, and this much magic.</summary>
    public static void Raise(int hearts, int magic)
    {
        var limits = Game.Link.Limits;
        if (s_before == null)
        {
            s_before = (limits.MaxHearts, limits.MaxMagic);
            s_onlyOurs = s_lifted?.GetValue(limits) is false;
        }
        (limits.MaxHearts, limits.MaxMagic) = (hearts, magic);
        if (!IsOn) Open();
    }

    /// <summary>The limits are again as without the mod.</summary>
    public static void Lower()
    {
        if (s_before is { } before) (Game.Link.Limits.MaxHearts, Game.Link.Limits.MaxMagic) = before;
        s_before = null;
    }

    /// <summary>The file played is left: the next one is counted as the game does, if no other mod wants more.</summary>
    public static void LetGo()
    {
        Lower();
        if (s_onlyOurs) s_lifted.SetValue(Game.Link.Limits, false);
        s_onlyOurs = false;
    }

    private static int[] Counted => [.. s_counted.Select(field => Game.File[field]), Game.File.Words[Rupees], Game.File.Words[RupeesShown]];

    // The counts are kept beside the game file. A file that was played since without them (New Game + 0.1) has newer ones itself.
    private static void Open()
    {
        if (s_open == null || s_fromFile == null) return;
        var newest = Counted;
        s_open.Invoke(Game.Link.Limits, null);
        if (newest.SequenceEqual(Counted)) return;
        int hearts = Game.Link.MaxHealth;
        for (int i = 0; i < s_counted.Length; i++) Game.File[s_counted[i]] = newest[i];
        (Game.File.Words[Rupees], Game.File.Words[RupeesShown]) = (newest[^2], newest[^1]);
        TakeFromFile(hearts);
    }

    /// <summary>The game file was written over: its counts are the ones to go by, and so many hearts (in eighths) if it is full of them.</summary>
    public static void TakeFromFile(int maxHealth)
    {
        if (!IsOn || s_fromFile == null) return;
        s_fromFile.Invoke(null, null);
        if (maxHealth <= GameHealth || Game.Link.MaxHealth < GameHealth) return;
        int health = Game.Link.Health;
        Game.Link.MaxHealth = maxHealth;
        Game.Link.Health = health * maxHealth / GameHealth;
    }
}
