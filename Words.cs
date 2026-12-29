using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The mod's texts, each shown once the frame is over and no other text is open. The game opens its own at any moment of a
/// frame, also after a person has given something: over a text that is open already, it would never leave that one again.
/// </summary>
internal static class Words
{
    private static readonly Queue<string> s_waiting = new();

    public static void Say(string text) => s_waiting.Enqueue(text);

    /// <summary>It was said in place of one of the game's.</summary>
    public static void WasSaid(string text)
    {
        var others = s_waiting.Where(one => one != text).ToList();
        s_waiting.Clear();
        foreach (string one in others) s_waiting.Enqueue(one);
    }

    /// <summary>Another game file is opened, or a saved state loaded.</summary>
    public static void Forget() => s_waiting.Clear();

    public static void FrameEnded()
    {
        if (s_waiting.Count > 0 && Game.World.IsPlaying) Game.Texts.Show(s_waiting.Dequeue());
    }
}
