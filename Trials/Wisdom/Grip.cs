using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>Link is kept from moving while water runs or a passage goes dark. A saved state made then must not keep him so.</summary>
internal static class Grip
{
    private const string Key = "Wisdom.Holds";
    private const byte Brightest = 15;

    private static bool s_isOn;

    public static void Link()
    {
        s_isOn = true;
        Game.Memory.flag_is_link_immobilized = 1;
    }

    public static void LetGo()
    {
        s_isOn = false;
        Game.Memory.flag_is_link_immobilized = 0;
    }

    /// <summary>For a saved state.</summary>
    public static void Keep(ModFileData file)
    {
        if (s_isOn) file.Set(Key, true);
        else file.Remove(Key);
    }

    /// <summary>A saved state was loaded: what held him is over.</summary>
    public static void Forget(ModFileData file)
    {
        s_isOn = false;
        if (!file.Has(Key)) return;
        file.Remove(Key);
        Game.Memory.flag_is_link_immobilized = 0;
        Game.Memory.INIDISP_copy = Brightest;
    }
}
