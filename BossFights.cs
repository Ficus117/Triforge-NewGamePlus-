using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace NewGamePlus;

/// <summary>
/// The bosses' health and rage. A boss's own health stays the game's, since its fight goes by it (the masks that break,
/// the heads that come off): what hurts it is made smaller instead. When its time is up, it enrages.
/// </summary>
internal sealed class BossFights
{
    /// <summary>A boss in New Game +.</summary>
    /// <param name="Name">Its name over its health.</param>
    /// <param name="Tougher">How many times as many strikes each of its parts takes.</param>
    /// <param name="Seconds">The time before it enrages.</param>
    private readonly record struct Fight(string Name, double Tougher, int Seconds);

    private static readonly Dictionary<BossId, Fight> s_fights = new()
    {
        [BossId.ArmosKnight] = new("Armos Knights", 1.5, 90),
        [BossId.Lanmolas] = new("Lanmolas", 5, 90),
        [BossId.Moldorm] = new("Moldorm", 12, 90),
        [BossId.Agahnim] = new("Agahnim", 2.5, 120),
        [BossId.HelmasaurKing] = new("Helmasaur King", 12, 120),
        [BossId.Arrghus] = new("Arrghus", 10, 90),
        [BossId.Arrghi] = new("Arrghus", 2, 90),
        [BossId.Mothula] = new("Mothula", 15, 90),
        [BossId.Blind] = new("Blind", 4, 120),
        [BossId.Kholdstare] = new("Kholdstare", 3, 120),
        [BossId.KholdstareShell] = new("Kholdstare", 2, 120),
        [BossId.Vitreous] = new("Vitreous", 5, 120),
        [BossId.VitreousEye] = new("Vitreous", 1.5, 120),
        [BossId.TrinexxRockHead] = new("Trinexx", 8, 150),
        [BossId.TrinexxFireHead] = new("Trinexx", 4, 150),
        [BossId.TrinexxIceHead] = new("Trinexx", 4, 150),
        [BossId.Ganon] = new("Ganon", 2.5, 180),
        [BossId.GanonInvincible] = new("Ganon", 1, 180),
    };

    private const int FramesPerSecond = 60, Angrier = 30, MostRage = 3;    // (seconds from one rage to the next)
    private const int NeverHurt = 255;
    private const string Kept = "Fight";
    private const double Fine = 1000;    // (what a part has not felt yet is kept as a whole number)

    private readonly Adventure _adventure;
    private readonly Tint _glow;
    private readonly Dictionary<Sprite, Part> _parts = new();
    private readonly Rage _anger = new();
    private int _frames, _alone, _rage;
    private bool _saidLastWords;    // (Agahnim's)
    private Fight _fight;
    private int[] _kept;            // the fight of the state just loaded, until the next frame

    // A part of the boss (one of the knights, a head): its health when it came, and the damage it has not felt yet.
    private sealed class Part
    {
        public int Full;
        public double Owed;
    }

    public BossFights(Adventure adventure)
    {
        _adventure = adventure;
        _glow = new Tint(Glowing);
    }

    public bool IsOn => _frames > 0;
    private int TimeLimit => (_fight.Seconds - 10 * (_adventure.Hardness - 1)) * FramesPerSecond;

    /// <summary>For a saved state: how long the fight has lasted, and what its parts had and have not felt yet.</summary>
    public void Keep(ModFileData file)
    {
        if (!IsOn)
        {
            file.Remove(Kept);
            return;
        }
        var fight = s_fights.First(one => one.Value == _fight).Key;
        file.Set(Kept, _parts.Where(one => one.Key.Exists).SelectMany(one => new[] { one.Key.Slot, one.Value.Full, (int)(one.Value.Owed * Fine) })
            .Prepend(_saidLastWords ? 1 : 0).Prepend(_frames).Prepend((int)fight).ToArray());
    }

    /// <summary>A saved state was loaded: its fight goes on, if there is one.</summary>
    public void GoOn(ModFileData file)
    {
        End();
        _kept = file.Get<int[]>(Kept, null);
    }

    private void PutBack(int[] kept)
    {
        if (!s_fights.TryGetValue((BossId)kept[0], out _fight)) return;
        (_frames, _saidLastWords) = (kept[1], kept[2] != 0);
        for (int i = 3; i + 2 < kept.Length; i += 3)
            if (Game.Actors.Bosses.FirstOrDefault(boss => boss.Slot == kept[i]) is { } boss)
                _parts[boss] = new Part { Full = kept[i + 1], Owed = kept[i + 2] / Fine };
    }

    /// <summary>Each frame Link plays: is there a boss, how long has it been, is it angry.</summary>
    public void Update()
    {
        if (_kept is { } kept)
        {
            _kept = null;
            PutBack(kept);
        }
        // Agahnim's and Ganon's end in a scene. Link's death ends none yet: a fairy may bring him back to it.
        if (IsOn && Game.World.Module is not (GameModule.Dungeon or GameModule.Interface or GameModule.GameOver)) End();
        if (!_adventure.IsPlus || !Game.World.IsPlaying) return;
        bool any = false;
        foreach (var boss in Game.Actors.Bosses)
        {
            if (!boss.IsAlive || !s_fights.TryGetValue((BossId)(int)boss.GameType, out var fight)) continue;
            if (IsDebris(boss)) continue;
            if (!any && _frames == 0) _fight = fight;
            any = true;
            if (boss.Health is 0 or NeverHurt && boss.GameType != (SpriteId)BossId.Ganon) continue;
            if (!_parts.TryGetValue(boss, out var part)) _parts[boss] = part = new Part();
            part.Full = Math.Max(part.Full, boss.Health);
        }
        if (!any)
        {
            if (IsOn && ++_alone > FramesPerSecond) End();    // (between two of its parts, there may be none for a moment)
            return;
        }
        _alone = 0;
        _frames++;
        int rage = _frames < TimeLimit ? 0 : Math.Min(MostRage, 1 + (_frames - TimeLimit) / (Angrier * FramesPerSecond));
        if (rage > _rage) Enrage(rage);
        if (_rage == 0) return;
        _anger.Update(_rage);
        _glow.Mix(anew: true);
        foreach (var boss in Game.Actors.Bosses) _glow.PutOn(boss);
    }

    // What a boss throws or loses may be of its own type: a shard of the mask, a rock. Kholdstare's three are made by the first.
    private static bool IsDebris(Sprite boss) => boss.IsShot ||
        boss.MakerType is { } maker && maker.Id == boss.GameType && boss.GameType != (SpriteId)BossId.Kholdstare;

    private void Enrage(int rage)
    {
        _rage = rage;
        _anger.Rise(rage);
        Game.Sound.PlayEffect(SoundEffect.Quake);
    }

    /// <summary>The fight is over, one way or another.</summary>
    public void End()
    {
        _anger.Calm();
        _glow.TakeOff();
        _parts.Clear();
        (_frames, _alone, _rage, _saidLastWords) = (0, 0, 0, false);
    }

    /// <summary>A strike on a boss: it feels a part of it, and the rest is not lost.</summary>
    public void Struck(DamageArgs hit)
    {
        if (!_adventure.IsPlus || hit.Sprite == null || !s_fights.TryGetValue((BossId)(int)hit.Sprite.GameType, out var fight) || IsDebris(hit.Sprite)) return;
        if (!_parts.TryGetValue(hit.Sprite, out var part)) _parts[hit.Sprite] = part = new Part { Full = hit.Sprite.Health };
        part.Owed += Felt(fight, hit.Amount);
        hit.Amount = (int)part.Owed;
        part.Owed -= hit.Amount;
    }

    private double Felt(Fight fight, int amount) => amount * 5 / (fight.Tougher * (4 + _adventure.Hardness));

    /// <summary>Agahnim says his last words when a strike would have been his last in the first adventure: only his last one counts.</summary>
    public void TextShowing(MessageShowingArgs e)
    {
        if (!_adventure.IsPlus || e.Message.Id != MessageId.AgahnimDefeated || !IsOn) return;
        e.Skip = _saidLastWords || _parts.Any(one => one.Key.IsAlive && one.Key.GameType == (SpriteId)BossId.Agahnim &&
            one.Key.Health > one.Value.Owed + Felt(s_fights[BossId.Agahnim], one.Key.PendingDamage));
        _saidLastWords |= !e.Skip;
    }

    /// <summary>An angry boss, and what it shoots, hurt Link twice as much, and more.</summary>
    public void Strikes(DamageArgs hit)
    {
        if (_rage > 0 && hit.Attacker is Sprite by && (by.Kind == ActorKind.Boss || by.Maker?.Kind == ActorKind.Boss))
            hit.Amount = hit.Amount * (3 + _rage) / 2;
    }

    private static uint Glowing(uint color)
    {
        int beat = (int)(20 + 20 * Math.Sin(Game.Memory.frame_counter * Math.PI / 32));    // (it glows once a second or so)
        int r = Recolor.Red(color), g = Recolor.Green(color), b = Recolor.Blue(color);
        return Recolor.Rgb(Math.Min(255, 70 + beat + r * 7 / 10), g * 5 / 10 + beat / 2, b * 5 / 10);
    }

    // What is left of the boss, 0 to 1.
    private float Left()
    {
        double full = 0, left = 0;
        foreach (var (sprite, part) in _parts)
        {
            full += part.Full;
            if (sprite.Exists && sprite.IsAlive) left += Math.Max(0, sprite.Health - part.Owed);
        }
        return full == 0 ? 0 : (float)Math.Clamp(left / full, 0, 1);
    }

    /// <summary>At the foot of the picture: the boss's name, its health, and the time before it enrages.</summary>
    public void Draw(UiPainter p)
    {
        if (!IsOn || !_adventure.IsPlus || Game.World.Module == GameModule.GameOver) return;
        var view = p.GameView;
        float s = view.Width / 640f;    // (as wide on any screen)
        int width = (int)(360 * s), height = (int)(12 * s), left = view.Center.X - width / 2, top = view.Bottom - (int)(30 * s);
        float zoom = s / p.S;
        var red = _rage > 0 ? new Color(255, 84, 40) : new Color(206, 38, 38);
        p.Round(new Rectangle(left - (int)(3 * s), top - (int)(3 * s), width + (int)(6 * s), height + (int)(6 * s)), new Color(12, 8, 8) * 0.85f, 5 * s);
        p.RoundFrame(new Rectangle(left - (int)(3 * s), top - (int)(3 * s), width + (int)(6 * s), height + (int)(6 * s)), UiTheme.Gold, 5 * s);
        p.Fill(new Rectangle(left, top, (int)(width * Left()), height), red);
        float line = p.LineHeight(UiTextSize.Small) * zoom, over = top - 6 * s - line;
        Shadowed(p, _fight.Name, left, over, Color.White, zoom, s);
        int seconds = Math.Max(0, (TimeLimit - _frames + FramesPerSecond - 1) / FramesPerSecond);
        string time = _rage > 0 ? "Enraged" + new string('!', _rage) : $"{seconds / 60}:{seconds % 60:00}";
        var color = _rage > 0 ? red : seconds <= 15 ? UiTheme.Gold : Color.White;
        Shadowed(p, time, left + width - p.Measure(time, UiTextSize.Small).X * zoom, over, color, zoom, s);
    }

    private static void Shadowed(UiPainter p, string text, float x, float y, Color color, float zoom, float s)
    {
        p.Text(text, x + s, y + s, Color.Black, UiTextSize.Small, zoom);
        p.Text(text, x, y, color, UiTextSize.Small, zoom);
    }
}
