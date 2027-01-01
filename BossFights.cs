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
        [BossId.Arrghus] = new("Arrghus", 14, 120),
        [BossId.Arrghi] = new("Arrghus", 4, 120),
        [BossId.Mothula] = new("Mothula", 15, 90),
        [BossId.Blind] = new("Blind", 4, 120),
        [BossId.Kholdstare] = new("Kholdstare", 5, 120),
        [BossId.KholdstareShell] = new("Kholdstare", 4, 120),
        [BossId.Vitreous] = new("Vitreous", 5, 120),
        [BossId.VitreousEye] = new("Vitreous", 1.5, 120),
        [BossId.TrinexxRockHead] = new("Trinexx", 12, 150),
        [BossId.TrinexxFireHead] = new("Trinexx", 7, 150),
        [BossId.TrinexxIceHead] = new("Trinexx", 7, 150),
        [BossId.Ganon] = new("Ganon", 2.5, 180),
        [BossId.GanonInvincible] = new("Ganon", 1, 180),
    };

    private const int FramesPerSecond = 60, Angrier = 30, MostRage = 3;    // (seconds from one rage to the next)
    private const int NeverHurt = 255;
    private const string Kept = "Fight";
    private const int Gone = -1;    // (in place of a slot: all the parts that are beaten)
    private const double Fine = 1000;    // (what a part has not felt yet is kept as a whole number)
    private const int ArrowInStrikes = 3, GoldenSword = 4;    // (what a silver arrow does to a boss, and the class of the sword's damage)

    private const int KholdstaresPieces = 3, PieceHealth = 64, Splitting = 2;    // (they come once its shell is gone)

    private readonly Adventure _adventure;
    private readonly BlindsHeads _heads;
    private readonly Tactics _tactics = new();
    private readonly Tint _glow;
    private readonly Dictionary<Sprite, Part> _parts = new();
    private readonly Rage _anger = new();
    private int _frames, _alone, _rage;
    private double _gone;           // what the parts beaten before the state just loaded had
    private bool _saidLastWords;    // (Agahnim's)
    private Fight _fight;
    private int[] _kept;            // the fight of the state just loaded, until the next frame

    // A part of the boss (one of the knights, a head): its health when it came, and the damage it has not felt yet.
    private sealed class Part
    {
        public int Full;
        public double Owed, Tougher;
        public double Weight => Full * Tougher;
        public bool IsCore;    // (Kholdstare inside its shell: it is never struck, and one of its three pieces takes its slot)

        public Part(Sprite boss, int full) => (Full, Tougher, IsCore) = (full, BossFights.Tougher(boss), BossFights.IsCore(boss));
    }

    public BossFights(Adventure adventure, Might might)
    {
        _adventure = adventure;
        _heads = new BlindsHeads(might);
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
            .Concat(new[] { Gone, (int)Math.Round(_gone + _parts.Where(one => !one.Key.Exists).Sum(one => one.Value.Weight)), 0 })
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
            if (kept[i] == Gone) _gone = kept[i + 1];
            else if (Game.Actors.Bosses.FirstOrDefault(boss => boss.Slot == kept[i]) is { } boss)
                _parts[boss] = new Part(boss, kept[i + 1]) { Owed = kept[i + 2] / Fine };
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
            if (!_parts.TryGetValue(boss, out var part)) _parts[boss] = part = new Part(boss, 0);
            part.IsCore = IsCore(boss);
            part.Full = Math.Max(part.Full, boss.Health);
            if (boss.GameType == (SpriteId)BossId.Blind) part.Owed = _heads.Strike(boss, part.Owed, part.Tougher * Harder);
            else if (boss.GameType == (SpriteId)BossId.Moldorm) _tactics.Uncover(boss);
            else if (IsFirstAgahnim(boss)) _tactics.Hurry(boss);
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
        _gone = 0;
        (_frames, _alone, _rage, _saidLastWords) = (0, 0, 0, false);
    }

    /// <summary>A strike on a boss: it feels a part of it, and the rest is not lost.</summary>
    public void Struck(DamageArgs hit)
    {
        if (!_adventure.IsPlus || hit.Sprite == null || !s_fights.ContainsKey((BossId)(int)hit.Sprite.GameType) || IsDebris(hit.Sprite)) return;
        if (!_parts.TryGetValue(hit.Sprite, out var part)) _parts[hit.Sprite] = part = new Part(hit.Sprite, hit.Sprite.Health);
        part.Owed += Felt(part, hit.Weapon == Weapon.SilverArrow ? hit.Amount * ArrowShare((int)hit.Sprite.GameType) : hit.Amount);
        int felt = (int)part.Owed;
        part.Owed -= felt;
        hit.Amount = Math.Min(felt, hit.Sprite.Health);    // (past nothing, the game's health starts again from 255)
    }

    // A silver arrow does 6 to 12 times what the Golden Sword does to the bosses it hurts. Here it is worth three strikes of that
    // sword, and more with a stronger bow. Ganon's fight has its own use for it.
    private static double ArrowShare(int boss)
    {
        if ((BossId)boss is BossId.Ganon or BossId.GanonInvincible) return 1;
        int InTheGame(int weapon) => Game.Items.Functions.OriginalWeaponDamage(weapon * 8 + (Game.Memory.Get_enemy_damage_data(boss * 16 + weapon) & 7));
        int arrow = InTheGame((int)Weapon.SilverArrow);
        return arrow == 0 ? 1 : (double)ArrowInStrikes * InTheGame(GoldenSword) / arrow;
    }

    private double Felt(Part part, double amount) => amount / (part.Tougher * Harder);

    // By the number of the New Game +: a fifth more each time.
    private double Harder => (4 + _adventure.Hardness) / 5.0;

    private static double Tougher(Sprite boss) => s_fights[(BossId)(int)boss.GameType].Tougher;

    private static bool IsCore(Sprite boss) => boss.GameType == (SpriteId)BossId.Kholdstare && (boss.AiState == Splitting ||
        Game.Actors.Bosses.Any(one => one.IsAlive && one.GameType == (SpriteId)BossId.KholdstareShell));

    private static bool IsFirstAgahnim(Sprite boss) => boss.GameType == (SpriteId)BossId.Agahnim && Game.Memory.is_in_dark_world == 0;

    /// <summary>Agahnim says his last words when a strike would have been his last in the first adventure: only his last one counts.</summary>
    public void TextShowing(MessageShowingArgs e)
    {
        if (!_adventure.IsPlus || e.Message.Id != MessageId.AgahnimDefeated || !IsOn) return;
        e.Skip = _saidLastWords || _parts.Any(one => one.Key.IsAlive && one.Key.GameType == (SpriteId)BossId.Agahnim &&
            one.Key.Health > one.Value.Owed + Felt(one.Value, one.Key.PendingDamage));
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

    // What is left of the boss, 0 to 1: by the strikes each part takes, not by its health alone.
    private float Left()
    {
        double full = _gone, left = 0;
        int pieces = 0;
        bool areToCome = false;
        foreach (var (sprite, part) in _parts)
        {
            bool isAlive = sprite.Exists && sprite.IsAlive;
            if (_fight.Name == s_fights[BossId.Blind].Name) return isAlive ? _heads.Left(part.Owed, part.Tougher * Harder) : 0;
            if (part.IsCore)
            {
                areToCome |= isAlive;
                continue;
            }
            if (sprite.GameType == (SpriteId)BossId.Kholdstare) pieces++;
            full += part.Weight;
            if (isAlive) left += Math.Max(0, sprite.Health - part.Owed) * part.Tougher;
        }
        if (areToCome)
        {
            double others = Math.Max(0, KholdstaresPieces - pieces) * PieceHealth * s_fights[BossId.Kholdstare].Tougher;
            (full, left) = (full + others, left + others);
        }
        return full == 0 ? 0 : (float)Math.Clamp(left / full, 0, 1);
    }

    /// <summary>At the foot of the picture: the boss's name, its health, and the time before it enrages.</summary>
    public void Draw(UiPainter p)
    {
        if (!IsOn || !_adventure.IsPlus || Game.World.Module == GameModule.GameOver) return;
        DrawBar(p, _fight.Name, Left(), Math.Max(0, (TimeLimit - _frames + FramesPerSecond - 1) / FramesPerSecond), _rage);
    }

    /// <summary>The same for a boss of the trials.</summary>
    /// <param name="left">What is left of its health, 0 to 1.</param>
    /// <param name="rage">How angry it is: 0 to 3.</param>
    public static void DrawBar(UiPainter p, string name, float left, int seconds, int rage)
    {
        var view = p.GameView;
        float s = view.Width / 640f;    // (as wide on any screen)
        int width = (int)(360 * s), height = (int)(12 * s), x = view.Center.X - width / 2, top = view.Bottom - (int)(30 * s);
        float zoom = s / p.S;
        var red = rage > 0 ? new Color(255, 84, 40) : new Color(206, 38, 38);
        p.Round(new Rectangle(x - (int)(3 * s), top - (int)(3 * s), width + (int)(6 * s), height + (int)(6 * s)), new Color(12, 8, 8) * 0.85f, 5 * s);
        p.RoundFrame(new Rectangle(x - (int)(3 * s), top - (int)(3 * s), width + (int)(6 * s), height + (int)(6 * s)), UiTheme.Gold, 5 * s);
        p.Fill(new Rectangle(x, top, (int)(width * left), height), red);
        float line = p.LineHeight(UiTextSize.Small) * zoom, over = top - 6 * s - line;
        Shadowed(p, name, x, over, Color.White, zoom, s);
        string time = rage > 0 ? "Enraged" + new string('!', rage) : $"{seconds / 60}:{seconds % 60:00}";
        var color = rage > 0 ? red : seconds <= 15 ? UiTheme.Gold : Color.White;
        Shadowed(p, time, x + width - p.Measure(time, UiTextSize.Small).X * zoom, over, color, zoom, s);
    }

    private static void Shadowed(UiPainter p, string text, float x, float y, Color color, float zoom, float s)
    {
        p.Text(text, x + s, y + s, Color.Black, UiTextSize.Small, zoom);
        p.Text(text, x, y, color, UiTextSize.Small, zoom);
    }
}
