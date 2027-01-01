using Triforge.Api;

namespace NewGamePlus;

/// <summary>The buttons as the game gets them, after other mods: for what Link does with A before a thing of the mod.</summary>
internal static class ButtonA
{
    private static Buttons s_held, s_before;

    public static void InputRead(InputArgs input) => (s_before, s_held) = (s_held, input.Held);

    public static bool IsPressed => (s_held & ~s_before & Buttons.A) != 0;
    public static bool IsAnyHeld => s_held != 0;
}
