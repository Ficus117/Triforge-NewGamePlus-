using System.Reflection;
using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// The mod Open Dungeons draws the dark of its joined rooms itself, and the lamp's cone of light in it and wherever Link has
/// the lamp in hand. This takes the cone away, and puts a light all around him in its place, which its walls stop as they stop
/// the lights of fires. That mod has no call for it: they are looked up by its names. With other names the cone stays.
/// </summary>
internal sealed class OpenDungeonsLamp(Action<string> log)
{
    private const string Id = "OpenDungeons";
    private const int Reach = 84, MostLights = 16;    // (its largest light, and how many it can show)
    private const int LampLight = 1, OfLink = 0;      // (a light with no color of its own; it moves with him)
    private const float FirstLight = 4;               // (how far the bright part reaches: twice as much each level)
    private const int Cell = 2, Across = 86;          // (it knows how lit it is around a light by squares of so many pixels, so many to a side)
    private const uint Green = 0x143810;              // (what the lamp in his hand adds where it is not dark)
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private readonly PictureStyle _style = new() { Priority = 3, InFront = true, Adds = true, Scale = Cell, PivotX = 0, PivotY = 0 };
    private readonly uint[] _pixels = new uint[Across * Across];
    private bool _isKnown;
    private Names _its;        // null: that mod is not there, or is not as known
    private Array _with;       // its lights with Link's among them, as last put there

    /// <summary>What is used of that mod's drawing of light and dark.</summary>
    private sealed class Names
    {
        public readonly object Shade;
        public readonly FieldInfo On, Lamp, Lights, Shown, Grids, Bodies, Joined, Left, Top;
        public readonly PropertyInfo Flicker, InHand;
        public readonly ConstructorInfo Light;
        public readonly Func<int, float, float, float> LightAt;

        public Names(Mod mod)
        {
            object director = Field(mod, "_director")?.GetValue(mod);
            Shade = Field(director, "_shade")?.GetValue(director);
            (Lamp, Lights, Shown, Grids, Bodies) = (Field(Shade, "_still"), Field(Shade, "_flying"), Field(Shade, "_sparks"), Field(Shade, "_fields"), Field(Shade, "_by"));
            (On, Joined, Left, Top) = (Field(Shade, "_on"), Field(Shade, "_map"), Field(Shade, "_ox"), Field(Shade, "_oy"));
            (Flicker, InHand) = (Lamp?.FieldType.GetProperty("Flicker"), Lamp?.FieldType.GetProperty("InHand"));
            Type[] parts = [typeof(int), typeof(int), null, typeof(float), typeof(int), typeof(int), typeof(bool), typeof(int)];    // (null: its colors)
            Light = Lights?.FieldType.GetElementType()?.GetConstructors().FirstOrDefault(c => c.GetParameters() is var p && p.Length == parts.Length &&
                p.Zip(parts).All(one => one.Second == null ? one.First.ParameterType.IsEnum : one.First.ParameterType == one.Second));
            if (Shade?.GetType().GetMethod("SparkAt", Any, [typeof(int), typeof(float), typeof(float)]) is { } method && method.ReturnType == typeof(float))
                LightAt = method.CreateDelegate<Func<int, float, float, float>>(Shade);
        }

        private static FieldInfo Field(object of, string name) => of?.GetType().GetField(name, Any);

        public bool AreAll => On?.FieldType == typeof(bool) && Light != null && LightAt != null && Shown?.FieldType == Lights.FieldType && Grids?.FieldType == typeof(float[][]) &&
            Bodies?.FieldType.GetElementType()?.IsArray == true && Joined != null && Left?.FieldType == typeof(int) && Top?.FieldType == typeof(int) &&
            Flicker is { CanWrite: true } && Flicker.PropertyType == typeof(float) && InHand?.PropertyType == typeof(float);
    }

    /// <summary>After that mod's own frame.</summary>
    /// <param name="night">How dark it is outdoors, 0 to 1: there the night's own light shows.</param>
    public void MakeRound(int level, float night)
    {
        if (!_isKnown) Look();
        if (_its == null || !(bool)_its.On.GetValue(_its.Shade)!) return;
        object lamp = _its.Lamp.GetValue(_its.Shade);
        if ((float)_its.Flicker.GetValue(lamp)! > 0)
        {
            _its.Flicker.SetValue(lamp, 0f);
            _its.Lamp.SetValue(_its.Shade, lamp);
        }
        float inHand = (float)_its.InHand.GetValue(lamp)! * (1 - night);
        if (inHand <= 0 && _its.Joined.GetValue(_its.Shade) == null) return;
        int x = Game.Link.X + 8, y = Game.Link.Y + 12;
        AddLight(level, x, y);
        if (inHand > 0) ShowInHand(inHand, x, y);
    }

    private void Look()
    {
        _isKnown = true;
        if (Game.Mods.Find(Id) is not { } mod) return;
        var names = new Names(mod);
        if (names.AreAll) _its = names;
        else log($"Open Dungeons {mod.Version} draws the lamp's light in another way: its cone stays");
    }

    private void AddLight(int level, int x, int y)
    {
        if (_its.Lights.GetValue(_its.Shade) is not Array lights || lights == _with) return;    // (no new frame of its)
        int count = Math.Min(lights.Length, MostLights - 1);
        _with = Array.CreateInstance(_its.Light.DeclaringType!, count + 1);
        Array.Copy(lights, _with, count);
        x -= (int)_its.Left.GetValue(_its.Shade)!;
        y -= (int)_its.Top.GetValue(_its.Shade)!;
        object color = Enum.ToObject(_its.Light.GetParameters()[2].ParameterType, LampLight);
        int floor = Game.Memory.link_is_on_lower_level != 0 ? 1 : 0;
        _with.SetValue(_its.Light.Invoke([x, y, color, FirstLight * (1 << level - 1), floor, OfLink, true, Reach]), count);
        _its.Lights.SetValue(_its.Shade, _with);
    }

    // The lamp in his hand where it is not dark: a green light, as far as the walls let that mod's light come. It is asked now for
    // the lights it will show; it begins them anew for its own picture.
    private void ShowInHand(float much, int x, int y)
    {
        if (_with == null) return;
        int index = _with.Length - 1;
        _its.Shown.SetValue(_its.Shade, _with);
        if (((float[][])_its.Grids.GetValue(_its.Shade))![index] is { } grid) Array.Clear(grid);
        var bodies = (Array)_its.Bodies.GetValue(_its.Shade);
        bodies!.SetValue(Array.CreateInstance(bodies.GetType().GetElementType()!.GetElementType()!, 0), index);
        int half = Across / 2 * Cell, left = x - (int)_its.Left.GetValue(_its.Shade)! - half, top = y - (int)_its.Top.GetValue(_its.Shade)! - half;
        for (int row = 0; row < Across; row++)
            for (int column = 0; column < Across; column++)
            {
                float across = (column + 0.5f) * 2 / Across - 1, down = (row + 0.5f) * 2 / Across - 1, near = 1 - across * across - down * down;
                float lit = near <= 0 ? 0 : near * _its.LightAt(index, left + column * Cell, top + row * Cell);
                _pixels[row * Across + column] = (uint)(lit * 255) << 24 | Green;
            }
        _style.Opacity = much;
        Game.Graphics.DrawWorld(new ModImage(Across, Across, _pixels), 0, x - half, y - half, _style);
    }
}
