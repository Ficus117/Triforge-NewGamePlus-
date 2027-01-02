using Triforge.Api;

namespace NewGamePlus.Power;

/// <summary>The crypt's own pictures: what the original game has nothing like. The rest is the player's own game's (<see cref="Game"/>).</summary>
internal sealed class CryptPictures(ModContext context)
{
    private readonly ModContext _context = context;

    /// <summary>The original game's own objects.</summary>
    public GamePictures Game { get; } = new();

    public ModImage Skeletons { get; } = Of(context, "skeletons", 24, 28);
    public ModImage Bow { get; } = Of(context, "bow", 16, 16);
    public ModImage Heap { get; } = Of(context, "heap", 24, 18);
    public ModImage CaptainsHeap { get; } = Of(context, "captains-heap", 32, 24);
    public ModImage Shots { get; } = Of(context, "shots", 16, 16);
    public ModImage Coffin { get; } = Of(context, "coffin", 32, 40);
    public ModImage BeltHole { get; } = Of(context, "belt-hole", 32, 32);
    public ModImage Stair { get; } = Of(context, "stair", 32, 32);

    public ModImage KingsSkull { get; } = Of(context, "king-skull", 80, 84);
    public ModImage KingsBody { get; } = Of(context, "king-body", 208, 120);
    public ModImage KingsHand { get; } = Of(context, "king-hand", 64, 56);
    public ModImage KingsHandHeap { get; } = Of(context, "king-hand-heap", 48, 34);
    public ModImage KingsArm { get; } = Of(context, "king-arm", 24, 24);
    public ModImage KingsRib { get; } = Of(context, "king-rib", 24, 40);
    public ModImage BoneBurst { get; } = Of(context, "bone-burst", 32, 48);

    public ModImage Captain(Rank rank) => Of(_context, $"captain-{rank.ToString().ToLowerInvariant()}", 72, 68);

    private static ModImage Of(ModContext context, string name, int width, int height) => context.LoadImage($"Content/power/{name}.png", width, height);
}
