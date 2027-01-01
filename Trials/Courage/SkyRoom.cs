using Triforge.Api;

namespace NewGamePlus;

/// <summary>Something that stands in a room of islands and does something there. Places are in the room's pixels.</summary>
internal abstract class SkyThing
{
    public SkyRoom Room { get; set; }

    /// <summary>The room was loaded, before Link sees it.</summary>
    public virtual void Enter() { }

    /// <summary>Link is in: the time to put sprites there.</summary>
    public virtual void Arrive() { }

    /// <summary>Each frame Link plays in the room.</summary>
    public virtual void Update() { }

    /// <summary>Each frame the room is on the screen.</summary>
    public virtual void Draw() { }

    /// <summary>For a saved state: what to remember of it, in a few numbers, and how it is as one is loaded. Comes after Enter.</summary>
    public virtual string Keep() => "";
    public virtual void Recall(string kept) { }
}

/// <summary>A room of the Trial of Courage: its islands, its wind, what stands on them.</summary>
internal sealed class SkyRoom(TrialOfCourage trial, string name, int column, int row, SkyMap map)
{
    public TrialOfCourage Trial => trial;
    public string Name => name;
    public int Column => column;
    public int Row => row;
    public SkyMap Map => map;
    public RoomId Id { get; set; }
    public List<SkyThing> Things { get; } = [];
    public RoomDefinition Definition { get; } = new() { Layout = RoomLayout.OneRoom };

    /// <summary>The wind Link finds there.</summary>
    public Way Way { get; init; }
    public double Force { get; init; }

    /// <summary>The floor of the dungeon's map it is on.</summary>
    public int Floor { get; init; }

    /// <summary>Nobody falls from it: the sky around it is closed.</summary>
    public bool HasSolidRim { get; init; }

    /// <summary>Link has come in, and the room is ready; and each frame, for a wind that changes by itself.</summary>
    public Action Arrived { get; set; }
    public Action Blowing { get; set; }

    /// <summary>The room under it: where a fall leads.</summary>
    public SkyRoom Under { get; set; }
    public Func<SkyRoom> UnderNow { get; set; }
    /// <summary>Where he comes down in it, from the cells he fell at in the room above: he is never set down in its sky.</summary>
    public Func<int, int, (int X, int Y)> Catch { get; init; } = (x, y) => (x, y);

    /// <summary>A wide fog over the islands: only what is near Link is seen.</summary>
    public bool IsFoggy { get; init; }

    public T Add<T>(T thing) where T : SkyThing
    {
        thing.Room = this;
        Things.Add(thing);
        return thing;
    }

    public int WorldX(int x) => Game.World.Rooms.WorldX(Id, x);
    public int WorldY(int y) => Game.World.Rooms.WorldY(Id, y);

    /// <summary>Link's middle, at his feet, in the room's pixels.</summary>
    public static (int X, int Y) Link => ((Game.Link.X & 511) + 8, (Game.Link.Y & 511) + 16);

    public bool HasDone(string deed) => trial.Trial.HasDone(name + "." + deed);
    public void Do(string deed) => trial.Trial.Do(name + "." + deed);

    public IEnumerable<Blow> Blows(int x, int y, int width, int height, BlowKind kinds = BlowKind.Any)
    {
        var box = new Box(WorldX(x), WorldY(y), width, height);
        return Game.World.Blows.Where(blow => blow.Is(kinds) && blow.Touches(box));
    }

    /// <summary>A picture standing on the ground: Link goes behind it and before it.</summary>
    public void Stand(ModImage picture, int x, int footY) =>
        Game.Graphics.DrawWorldStanding(picture, 0, WorldX(x), WorldY(footY) - picture.Height, WorldY(footY));

    /// <summary>A picture lying on the ground.</summary>
    public void Lay(ModImage picture, int x, int y, double opacity = 1) =>
        Game.Graphics.DrawWorld(picture, 0, WorldX(x), WorldY(y), new PictureStyle { Priority = 2, Opacity = opacity, FootY = -2000 - y });
}
