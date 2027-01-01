using Triforge.Api;

namespace NewGamePlus;

/// <summary>
/// A room of islands, drawn with letters: 32 by 32, each 16 pixels. A blank is the sky. Any other letter than those below is a
/// thing that stands there (see <see cref="this[char]"/>), on the ground of the letter left of it.
/// </summary>
internal sealed class SkyMap
{
    public const int Cells = 32;
    public const char Sky = ' ', Grass = '.', Stone = ':', Cloud = ',', Across = '=', Down = '|', Boulder = 'O';

    private readonly char[,] _ground = new char[Cells, Cells];
    private readonly Dictionary<char, List<(int X, int Y)>> _things = new();

    public SkyMap(params string[] rows)
    {
        if (rows.Length > Cells || rows.Any(row => row.Length > Cells)) throw new ArgumentException("a room is 32 by 32");
        for (int y = 0; y < Cells; y++)
        {
            char last = Sky;
            for (int x = 0; x < Cells; x++)
            {
                char letter = y < rows.Length && x < rows[y].Length ? rows[y][x] : Sky;
                if (letter is Sky or Grass or Stone or Cloud or Across or Down) last = letter;
                else
                {
                    if (!_things.TryGetValue(letter, out var all)) _things[letter] = all = [];
                    all.Add((x, y));
                    if (last == Sky) last = Next(rows[y], x);
                }
                _ground[x, y] = last;
            }
        }
        foreach (var (x, y) in this[Boulder])
            for (int i = 0; i < 4; i++) _ground[x + i % 2, y + i / 2] = _ground[x, y];
    }

    private static char Next(string row, int from) =>
        row.Skip(from).FirstOrDefault(letter => letter is Sky or Grass or Stone or Cloud or Across or Down, Grass) is var found and not Sky ? found : Grass;

    /// <summary>Where a letter stands, in cells.</summary>
    public IReadOnlyList<(int X, int Y)> this[char letter] => _things.TryGetValue(letter, out var all) ? all : [];

    public IReadOnlyList<(int X, int Y)> Boulders => this[Boulder];

    public char Kind(int x, int y) => x < 0 || y < 0 || x >= Cells || y >= Cells ? Sky : _ground[x, y];

    public bool IsLand(int x, int y) => Kind(Math.Clamp(x, 0, Cells - 1), Math.Clamp(y, 0, Cells - 1)) != Sky;

    public bool IsBridge(int x, int y) => Kind(x, y) is Across or Down;

    public bool IsBoulder(int x, int y) => Boulders.Any(one => x >= one.X && x < one.X + 2 && y >= one.Y && y < one.Y + 2);
}
