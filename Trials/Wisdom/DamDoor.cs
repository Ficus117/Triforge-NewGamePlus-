using Triforge.Api;

namespace NewGamePlus.Wisdom;

/// <summary>
/// The door in the dam's upper room, between its two levers. In the first adventure there is plain wall; in a New Game + the
/// door shows, and the Pendant of Wisdom opens it.
/// </summary>
internal sealed class DamDoor(Trial trial, Temple temple, Func<bool> isPlus, Func<EntranceId> into)
{
    private const int X = 256, Width = 32, Y = 32, Height = 32;    // (room pixels: from one lever to the other, to the foot of the wall)
    private const int LinkWidth = 16, Near = 12, AtWall = 52;
    private const string Opened = "DamDoor";

    private static readonly ModImage s_shut = Picture(false), s_open = Picture(true);

    private bool _isFresh = true;    // (he just came, with the button still held: he is not to go right back in)
    private int _opening;    // frames since Link came to it with the pendant
    private const int Opens = 50;

    /// <summary>Where Link stands when he comes back out: tiles of 16 pixels.</summary>
    public const int TileX = 16, TileY = 5;

    private static ModImage Picture(bool open)
    {
        var canvas = new Canvas(Width, Height);
        canvas.Fill(0, 0, Width, Height, Canvas.Ink);
        canvas.Beam(0, 2, Width, 6);
        canvas.Post(0, 8, 5, Height - 8);
        canvas.Post(Width - 5, 8, 5, Height - 8);
        if (open) canvas.Each(5, 14, Width - 10, Height - 14, (_, y, _) => (y - 14) % 5 == 0 ? Canvas.Ink : Canvas.Mix(Canvas.Ink, Canvas.Stone, (y - 14) / 20.0));
        else
        {
            canvas.Each(5, 8, Width - 10, Height - 8, (x, _, _) => x is 15 or 16 ? Canvas.Ink : x % 5 == 0 ? Canvas.Pale : Canvas.Stone);
            canvas.Beam(5, 9, Width - 10, 2);
            canvas.Beam(5, Height - 4, Width - 10, 3);
            // the pendant's shape
            canvas.Each(8, 11, 16, 17, (x, y, old) => Math.Abs(x - 15.5) + Math.Abs(y - 18.5) is var from && from < 5 ? Canvas.Rgb(206, 49, 49) : from < 7 ? Canvas.Gold : from < 8.5 ? Canvas.Ink : old);
            canvas[14, 16] = canvas[14, 17] = Canvas.White;
        }
        return canvas.Picture();
    }

    private static bool IsHere => Game.World.IsIndoors && Game.World.Room == RoomId.Dam;

    private static void Show(ModImage picture, int x, int y) => Temple.Draw(picture, x, y);

    public void Update()
    {
        if (!IsHere || !isPlus())
        {
            (_opening, _isFresh) = (0, true);
            return;
        }
        var rooms = Game.World.Rooms;
        int left = rooms.WorldX(RoomId.Dam, X), top = rooms.WorldY(RoomId.Dam, Y);
        bool isOpen = temple.HasDone(Opened);
        Show(isOpen ? s_open : s_shut, left, top);
        if (!Game.World.IsPlaying) return;
        int x = Game.Link.X - left - Width / 2 + LinkWidth / 2, y = Game.Link.Y - rooms.WorldY(RoomId.Dam, 0);
        bool isUp = (Game.Memory.joypad1H_last & 8) != 0;
        _isFresh &= isUp;
        bool pushes = !_isFresh && Math.Abs(x) <= Near && y <= AtWall && Game.Link.Facing == Facing.Up && isUp;
        if (_opening > 0)
        {
            Game.Memory.flag_is_link_immobilized = 1;
            if (++_opening < Opens) return;
            _opening = 0;
            Game.Memory.flag_is_link_immobilized = 0;
            temple.Do(Opened);
            Game.Sound.PlayEffect(SoundEffect.DoorOpen);
            return;
        }
        if (!pushes) return;
        if (isOpen) Passage.Go(into(), SoundEffect.StairsDown);
        else if (trial.IsOpen)
        {
            _opening = 1;
            Game.Sound.PlayEffect(SoundEffect.Secret);
        }
        else temple.Hint("A hollow in the door has\nthe shape of a pendant:\nthe Pendant of Wisdom.");
    }
}
