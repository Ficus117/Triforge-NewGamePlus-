using Triforge.Api;

namespace NewGamePlus.Power;

/// <summary>The crypt's own pictures. Its walls and its floor are the player's own game's.</summary>
internal sealed class CryptPictures(ModContext context)
{
    private readonly ModContext _context = context;

    public ModImage Skeletons { get; } = Of(context, "skeletons", 24, 28);
    public ModImage Bow { get; } = Of(context, "bow", 16, 16);
    public ModImage Heap { get; } = Of(context, "heap", 24, 18);
    public ModImage CaptainsHeap { get; } = Of(context, "captains-heap", 32, 24);
    public ModImage Shots { get; } = Of(context, "shots", 16, 16);
    public ModImage Gate { get; } = Of(context, "gate", 16, 24);
    public ModImage Locks { get; } = Of(context, "locks", 16, 16);
    public ModImage Plate { get; } = Of(context, "plate", 16, 16);
    public ModImage Coffin { get; } = Of(context, "coffin", 32, 40);
    public ModImage Post { get; } = Of(context, "post", 16, 24);
    public ModImage Crystal { get; } = Of(context, "crystal", 16, 24);
    public ModImage Belt { get; } = Of(context, "belt", 16, 16);
    public ModImage BeltHole { get; } = Of(context, "belt-hole", 32, 32);
    public ModImage Slab { get; } = Of(context, "slab", 16, 16);
    public ModImage Wheel { get; } = Of(context, "wheel", 24, 24);
    public ModImage Keys { get; } = Of(context, "keys", 16, 16);

    public ModImage Grave { get; } = Of(context, "grave", 32, 32);

    public ModImage KingsSkull { get; } = Of(context, "king-skull", 64, 56);
    public ModImage KingsBody { get; } = Of(context, "king-body", 176, 80);
    public ModImage KingsHand { get; } = Of(context, "king-hand", 48, 40);
    public ModImage KingsHandHeap { get; } = Of(context, "king-hand-heap", 40, 28);
    public ModImage KingsArm { get; } = Of(context, "king-arm", 16, 16);
    public ModImage KingsRib { get; } = Of(context, "king-rib", 24, 40);

    public ModImage Captain(Rank rank) => Of(_context, $"captain-{rank.ToString().ToLowerInvariant()}", 48, 48);

    private static ModImage Of(ModContext context, string name, int width, int height) => context.LoadImage($"Content/power/{name}.png", width, height);
}
