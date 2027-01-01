using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>What all rooms of the trial share: what was done in it for good, its keys, the things Link uses, what it tells him.</summary>
internal sealed class Temple
{
    private const int HintAgain = 90;    // (frames before the same is said again)

    // Under all that stands in the room, over its water.
    private static readonly PictureStyle s_under = new() { Stands = true, FootY = -400 };

    private readonly Trial _trial;
    private readonly SpotKind _used;
    private readonly LinkMove _hop;
    private readonly Dictionary<string, bool> _done = [];    // (the file is asked once)
    private double _hopSpeed;
    private int _hopFrames, _hintWait;
    private bool _wasIn;

    public Temple(ModContext context, Trial trial)
    {
        _trial = trial;
        _used = context.AddSpot("WisdomThing", "A thing of the Trial of Wisdom");
        _used.Causes = SpotCause.Action;
        _used.Mode = SpotMode.Repeats;
        _used.Started = (spot, _) => ((Action)spot.Tag)();
        _hop = context.AddMove("WisdomHop");
        _hop.Over = LinkOver.Floors | LinkOver.Ledges | LinkOver.Walls;
        _hop.Started = move => (move.SpeedX, move.SpeedY, move.Gravity, move.Rise) = (0, _hopSpeed, .2, .1 * _hopFrames);
    }

    /// <summary>Link is outside of it.</summary>
    public event Action Left;

    public ModDungeon Dungeon => _trial.Dungeon;

    public bool HasDone(string deed) => _done.TryGetValue(deed, out bool known) ? known : _done[deed] = _trial.HasDone(deed);

    public void Do(string deed)
    {
        _trial.Do(deed);
        _done[deed] = true;
    }

    /// <summary>Another file, another adventure, a saved state: read all of it again.</summary>
    public void Forget() => _done.Clear();

    public void Place(TrialRoom room, Thing thing)
    {
        _used.Width = _used.Height = 16;
        var spot = _used.Place(room.Id, thing.X, thing.Y);
        spot.Tag = thing.Use;
    }

    /// <summary>Link leaps down, over whatever is there.</summary>
    public bool Hop(double speed, int frames)
    {
        if (_hop.IsRunning) return false;
        (_hopSpeed, _hopFrames) = (speed, frames);
        return _hop.Start();
    }

    /// <summary>A text, not again right after it was read.</summary>
    public void Hint(string text)
    {
        if (_hintWait == 0) Words.Say(text);
        _hintWait = HintAgain;
    }

    public void Update()
    {
        if (_wasIn && !_trial.IsHere) Left?.Invoke();
        _wasIn = _trial.IsHere;
        if (_hintWait > 0 && Game.World.IsPlaying) _hintWait--;
    }

    /// <summary>On the floor or the wall: under Link and the enemies.</summary>
    public static void Draw(ModImage picture, int x, int y, int frame = 0) => Game.Graphics.DrawWorld(picture, frame, x, y, s_under);
}
