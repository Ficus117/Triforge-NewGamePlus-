using Triforge.Api;

namespace NewGamePlus.Power;

/// <summary>
/// The way into the crypt, in the Dark World's cemetery: under the pile of rocks that only a dash breaks stands the one
/// gravestone there is, with a hollow for a pendant. Link pushes it with the Pendant of Power, and it gives way to a stair.
/// </summary>
internal sealed class Tomb(Trial trial, Adventure adventure, CryptPictures pictures)
{
    public const AreaId Place = (AreaId)0x54;
    public const int X = 25, Y = 11;    // its top left, in tiles of 16 pixels of the area

    private const int Size = 2, Tile = 16, AreaSize = 512;
    private const int Solid = 0x334, Ground = 0xE1;      // (the cemetery's fence and its grass: what stands there is drawn over it)
    private const int PushTime = 24, SlideTime = 40, Slide = 16;
    private const string Found = "GraveFound", Opened = "GraveOpened";

    private static readonly int s_left = ((int)Place & 7) * AreaSize + X * Tile, s_top = (((int)Place & 0x3F) >> 3) * AreaSize + Y * Tile;

    private ModImage _ground;
    private int _push, _slid;
    private bool _isLaid, _wasTold;
    private int _pile;

    /// <summary>After a saved state too.</summary>
    public void Forget() => _isLaid = false;

    public void Update()
    {
        bool isHere = adventure.IsPlus && !Game.World.IsIndoors && Game.World.Overworld.CurrentArea == Place;
        if (!isHere || Game.World.Module != GameModule.Overworld)
        {
            if (!isHere) _isLaid = false;
            else if (_isLaid && trial.HasDone(Found) && (int)Game.World.Module is > (int)GameModule.Overworld and < 0x13) Draw();    // (a text, a fade)
            return;
        }
        if (!trial.HasDone(Found))
        {
            int there = Game.World.Overworld.GetTile(X, Y);
            if (!_isLaid) (_isLaid, _pile) = (true, there);
            else if (there != _pile)
            {
                trial.Do(Found);    // (a dash has broken the pile)
                _isLaid = false;
            }
            else return;
            if (_isLaid) return;
        }
        if (!_isLaid) Lay();
        if (Game.World.IsPlaying) Play();
        Draw();
    }

    private void Lay()
    {
        _isLaid = true;
        _slid = trial.HasDone(Opened) ? SlideTime : 0;
        (_push, _wasTold) = (0, false);
        Floor();
    }

    private void Floor()
    {
        bool isOpen = _slid >= SlideTime;
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++) Game.World.Overworld.ShowTile(X + x, Y + y, isOpen && y == Size - 1 ? Ground : Solid);
        if (isOpen)
            for (int x = 0; x < Size; x++) Game.World.Overworld.ShowTile(X + x, Y - 1, Solid);
    }

    private void Play()
    {
        int x = Game.Link.X + 8 - s_left, y = Game.Link.Y + 16 - s_top;
        bool isBelow = x is > 2 and < Size * Tile - 2;
        if (trial.HasDone(Opened))
        {
            if (_slid < SlideTime)
            {
                if (_slid % 12 == 0) Game.Sound.PlayEffect(SoundEffect.MantleSlide);
                if (++_slid == SlideTime)
                {
                    Floor();
                    Game.Sound.PlayEffect(SoundEffect.Secret);
                }
            }
            else if (isBelow && y is > Tile - 4 and < 2 * Tile - 2 && Game.Link.Facing == Facing.Up) trial.Enter();
            return;
        }
        bool isPushing = isBelow && y is > Size * Tile - 8 and < Size * Tile + 14 && Game.Link.Facing == Facing.Up && Game.Link.IsWalking;
        if (!isPushing)
        {
            _push = 0;
            if (y > (Size + 1) * Tile + 8 || y < 0) _wasTold = false;
            return;
        }
        if (++_push < PushTime) return;
        _push = 0;
        if (trial.IsOpen) trial.Do(Opened);
        else if (!_wasTold)
        {
            _wasTold = true;
            Words.Say("The king lies here, and his strength with him. There is a hollow in the stone: a pendant would fit.");
        }
    }

    private void Draw()
    {
        bool isOpen = trial.HasDone(Opened);
        _ground ??= Game.World.Overworld.Map16Picture(Ground);    // (over the tiles that only stop Link)
        for (int y = isOpen ? -1 : 0; y < Size; y++)
        for (int x = 0; x < Size; x++) Game.Graphics.DrawWorld(_ground, 0, s_left + x * Tile, s_top + y * Tile, new PictureStyle { FootY = -2000 });
        if (isOpen) Game.Graphics.DrawWorld(pictures.Stair, 0, s_left, s_top, new PictureStyle { FootY = -1900 });
        int up = Slide * _slid / SlideTime;
        Game.Graphics.DrawWorldStanding(pictures.Game.Gravestone, 0, s_left, s_top - up, s_top - up + 2 * Tile - 2);
    }
}
