using Triforge.Api;

namespace NewGamePlus;

/// <summary>"New Game +" in a file's row on the file select: under its hearts, beside the time played, which has the game's own line for this.</summary>
internal sealed class FileSelect(ModFileData data)
{
    private const int Files = 3, FirstRow = 88, RowHeight = 32, Left = 145;    // (pixels of the game's picture)

    private readonly Dictionary<string, ModImage> _names = new();

    /// <summary>After each frame.</summary>
    public void Draw()
    {
        if (Game.World.Module != GameModule.FileSelect) return;
        for (int file = 1; file <= Files; file++)
        {
            if (!Game.File.HasSave(file) || Adventure.NameOf(data.GetOf(file, "Plus", 0)) is not { } name) continue;
            if (!_names.TryGetValue(name, out var image)) _names[name] = image = ModImage.Text(name.ToUpperInvariant());
            Game.Graphics.DrawHud(image, 0, Left, FirstRow + RowHeight * (file - 1));
        }
    }
}
