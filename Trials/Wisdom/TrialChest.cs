using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>A chest of the trial. What it holds is given once in each adventure.</summary>
internal sealed class TrialChest(Temple temple, string deed, Func<bool> give)
{
    private TrialRoom _room;
    private int _x, _y;
    private Func<bool> _isAtIt;

    /// <summary>It is not there yet, while this says so.</summary>
    public Func<bool> IsHidden { get; set; } = () => false;

    public bool IsOpened => temple.HasDone(deed);

    /// <summary>Where it stands, 16 x 16, and whether Link can get at it.</summary>
    public Thing PutIn(TrialRoom room, int x, int y, Func<bool> isAtIt)
    {
        (_room, _x, _y, _isAtIt) = (room, x, y, isAtIt);
        var thing = new Thing(x, y, Open);
        room.Hold(this, thing);
        return thing;
    }

    private void Open()
    {
        if (IsOpened || IsHidden() || !_isAtIt() || !give()) return;
        temple.Do(deed);
        Game.Sound.PlayEffect(SoundEffect.ChestOpen);
    }

    public void Draw()
    {
        if (!IsHidden()) Temple.Draw(IsOpened ? Props.OpenChest : Props.ClosedChest, Game.World.Rooms.WorldX(_room.Id, _x), Game.World.Rooms.WorldY(_room.Id, _y));
    }
}
