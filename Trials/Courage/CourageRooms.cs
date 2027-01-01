using Triforge.Api;

namespace NewGamePlus;

/// <summary>The rooms of the Trial of Courage, with what stands in them.</summary>
internal static class CourageRooms
{
    private const int Gust = 120, Lull = 90, Turning = 240;

    private static (int X, int Y) OnCloud(int x, int y)
    {
        (x, y) = (Math.Clamp(x, 4, 27), Math.Clamp(y, 6, 26));
        bool isOverHole = x is >= 7 and <= 12 && y is >= 7 and <= 11 || x is >= 19 and <= 25 && y is >= 19 and <= 23;
        return isOverHole ? (x, y < 15 ? 13 : 17) : (x, y);
    }

    public static Galemaw Make(TrialOfCourage trial, Adventure adventure)
    {
        var wind = trial.Wind;
        SkyRoom New(SkyRoom room)
        {
            trial.Rooms.Add(room);
            return room;
        }

        var hollow = New(new SkyRoom(trial, "Hollow", 3, 6, CourageMaps.CloudHollow) { HasSolidRim = true, Catch = OnCloud, Floor = -1 });
        var nest = New(new SkyRoom(trial, "Nest", 3, 8, CourageMaps.FeatherNest) { Catch = (_, _) => (15, 19), Under = hollow, Floor = -2 });
        var roots = New(new SkyRoom(trial, "Roots", 1, 6, CourageMaps.HangingRoots) { Catch = (_, y) => (26, Math.Clamp(y, 7, 20)), Way = Way.East, Force = Wind.Breeze, Under = hollow, Floor = -1 });
        var landing = New(new SkyRoom(trial, "Landing", 3, 4, CourageMaps.Landing) { Way = Way.East, Force = Wind.Breeze, Under = hollow });
        var court = New(new SkyRoom(trial, "Court", 3, 3, CourageMaps.Court) { Way = Way.West, Force = Wind.Breeze, Under = hollow });
        var ledge = New(new SkyRoom(trial, "Ledge", 4, 3, CourageMaps.LedgeWalk) { Way = Way.South, Under = hollow });
        var reef = New(new SkyRoom(trial, "Reef", 5, 3, CourageMaps.ArchersReef) { Way = Way.West, Force = Wind.Gale, Under = hollow });
        var leap = New(new SkyRoom(trial, "Leap", 5, 2, CourageMaps.BlindLeap) { Way = Way.South, Force = Wind.Gale, Under = hollow, IsFoggy = true });
        var yard = New(new SkyRoom(trial, "Yard", 2, 3, CourageMaps.SailYard) { Way = Way.North, Force = Wind.Air, Under = hollow });
        var loft = New(new SkyRoom(trial, "Loft", 1, 3, CourageMaps.SailLoft) { Way = Way.North, Force = Wind.Air, Under = hollow });
        var quay = New(new SkyRoom(trial, "Quay", 0, 3, CourageMaps.LanternQuay) { Way = Way.North, Force = Wind.Air, Under = hollow });
        var stair = New(new SkyRoom(trial, "Stair", 3, 2, CourageMaps.CrosswindStair) { Way = Way.North, Force = Wind.Gale, Under = hollow, Floor = 1 });
        var roost = New(new SkyRoom(trial, "Roost", 3, 1, CourageMaps.Roost) { Under = hollow, Floor = 1 });
        var eye = New(new SkyRoom(trial, "Eye", 3, 0, CourageMaps.Eye) { Floor = 2 });
        eye.Definition.PitsHurt = true;
        trial.Start = landing;
        // Keys in hand: the chests opened less the gates opened, as either key fits either gate. Counted from that, because whether the
        // game counts a key by itself differs between versions.
        trial.KeysHeld = () => new[] { loft, reef }.Sum(room => (room.HasDone("Chest") ? 1 : 0) - (room.HasDone("Gate") ? 1 : 0));

        bool HasBells() => leap.HasDone("Bell") && quay.HasDone("Bell");
        void RangABell() => Words.Say(HasBells() ? "Both bells sing. The wall of wind in the court has fallen." : "The bell sings. Another one waits at the other end of the wind.");

        // the landing: how the wind and a fall work
        landing.Add(new Tablet(13, 15, "Strike a vane on its right arm and the wind turns right. Strike its left arm and it turns left."));
        landing.Add(new Tablet(18, 15, "Fear no fall. From here it leads home, from higher islands onto clouds."));

        // the court: the wind blows to the east or to the west, the islets lie in both
        court.Add(new Weathervane(15, 14, true));
        court.Add(new Updraft(18, 14));
        court.Add(new Updraft(12, 14));
        court.Add(new Weathervane(28, 13, true));
        court.Add(new Updraft(26, 15));
        court.Add(new Weathervane(3, 13, true));
        court.Add(new Updraft(4, 15));
        court.Add(new Tablet(18, 10, "Two bells hold the wall of wind. The brave, with both rung and a great key in hand, let go of this court."));
        court.Add(new Gate(15, 4, 2, 1, GateKind.Wind, null) { IsOpenNow = HasBells });
        court.UnderNow = () => HasBells() && trial.Trial.Dungeon.HasBigKey ? nest : hollow;

        // the ledge: gusts push off it, niches behind boulders shelter
        ledge.Add(new SkyFoes((SpriteId.Keese, 12, 7), (SpriteId.Keese, 22, 8), (SpriteId.Keese, 23, 16)));
        int time = 0;
        ledge.Arrived = () => time = 0;
        ledge.Blowing = () => wind.Force = time++ % (Gust + Lull) < Lull ? 0 : Wind.Storm;
        ledge.Add(new SkyChest(28, 9, () => Game.Link.Receive(ReceiptId.Map)));

        // the reef: a gale, archers on islets
        reef.Add(new SkyChest(29, 14, () => Game.Link.Receive(ReceiptId.SmallKey)));
        reef.Add(new Gate(15, 9, 2, 2, GateKind.Locked, "Gate"));

        reef.Add(new SkyFoes((SpriteId.BlueArcher, 9, 6), (SpriteId.BlueArcher, 20, 6), (SpriteId.BlueArcher, 12, 24), (SpriteId.RedJavelinSoldier, 22, 16)));

        // the leap in the fog
        leap.Add(new Tablet(16, 18, "East, then north. The bell waits where the sun goes down."));
        leap.Add(new Weathervane(13, 20));
        leap.Add(new Updraft(17, 20));
        leap.Add(new Weathervane(28, 18));
        leap.Add(new Updraft(26, 19));
        leap.Add(new Weathervane(28, 8));
        leap.Add(new Updraft(26, 9));
        leap.Add(new Weathervane(17, 7));
        leap.Add(new Updraft(15, 9));
        leap.Add(new Bell(12, 8, "Bell") { Rung = RangABell });

        // the yards of sail crates
        var first = yard.Add(new SailBoard(9, 10, "Crates", CourageMaps.YardBoard));
        yard.Add(new Weathervane(24, 12) { MayTurn = () => first.IsStill });
        yard.Add(new Gate(4, 15, 1, 2, GateKind.Bars, "Crates"));
        var second = loft.Add(new SailBoard(7, 9, "Crates", CourageMaps.LoftBoard));
        loft.Add(new Weathervane(25, 12) { MayTurn = () => second.IsStill });
        loft.Add(new Gate(3, 15, 1, 2, GateKind.Locked, "Gate"));
        loft.Add(new SkyChest(15, 7, () => Game.Link.Receive(ReceiptId.SmallKey)) { IsThere = () => loft.HasDone("Crates") });
        loft.Add(new Tablet(25, 19, "What hangs under this loft hangs in the east."));
        loft.UnderNow = () => SkyRoom.Link.X >= 27 * 16 - 8 ? roots : hollow;
        var third = quay.Add(new SailBoard(7, 11, "Crates", CourageMaps.QuayBoard));
        quay.Add(new Weathervane(25, 12) { MayTurn = () => third.IsStill });
        quay.Add(new WindTorches(third, "Torches"));
        quay.Add(new Gate(14, 8, 4, 1, GateKind.Bars, "Torches"));
        quay.Add(new Bell(15, 5, "Bell") { Rung = RangABell });

        // under the islands
        hollow.Add(new SkyFoes((SpriteId.Wizzrobe, 7, 20), (SpriteId.Wizzrobe, 24, 12), (SpriteId.Keese, 14, 8), (SpriteId.Keese, 18, 24), (SpriteId.Keese, 6, 14)));
        bool isHollowFree = false;
        int inHollow = 0;
        hollow.Arrived = () =>
        {
            (isHollowFree, inHollow) = (false, 0);
        };
        hollow.Blowing = () => isHollowFree |= ++inHollow > 60 && !Game.Actors.OfType<Sprite>().Any(one => one.IsAlive && one.Kind == ActorKind.Enemy);
        hollow.Add(new SkyChest(25, 7, () => Game.Link.Receive(ReceiptId.Compass)) { IsThere = () => isHollowFree || hollow.HasDone("Chest") });
        hollow.Add(new Updraft(15, 15) { Blows = () => isHollowFree, Up = () => (court, 15, 20) });
        roots.Add(new Weathervane(19, 6));
        roots.Add(new Updraft(25, 14));
        roots.Add(new Updraft(28, 19) { Up = () => (loft, 25, 15) });
        roots.Add(new Updraft(4, 16) { Up = () => (loft, 25, 15) });
        roots.Add(new SkyChest(6, 12, () => Game.Link.Receive(ReceiptId.BigKey)));
        nest.Add(new SkyChest(15, 14, () => Game.Link.Receive(trial.Feather), true));
        nest.Add(new Updraft(15, 5) { Up = () => (court, 15, 20) });

        roots.Add(new SkyFoes((SpriteId.Keese, 12, 15), (SpriteId.Keese, 18, 9)));

        // up to the serpent
        int turns = 0;
        stair.Arrived = () => turns = 0;
        stair.Blowing = () =>
        {
            if (++turns % Turning == 0) wind.Way = wind.Way.Turned(1);
        };
        stair.Add(new SkyFoes((SpriteId.Keese, 20, 14), (SpriteId.Keese, 19, 8)));
        roost.Add(new SkyFoes((SpriteId.Fairy, 12, 12), (SpriteId.Fairy, 19, 12), (SpriteId.Bombs4, 12, 20), (SpriteId.Arrows10, 19, 20), (SpriteId.FullMagic, 12, 16)));
        roost.Add(new Gate(15, 6, 2, 2, GateKind.BigLocked, "Gate"));
        var galemaw = eye.Add(new Galemaw(adventure));
        eye.Add(new Gate(15, 30, 2, 2, GateKind.Wind, null) { IsOpenNow = () => !galemaw.IsOn });
        eye.Add(new Updraft(15, 11) { Blows = () => trial.Trial.IsWon && !trial.Trial.HasHeartLeft, Up = () => (landing, 15, 24) });
        trial.Trial.Dungeon.BossRoom = trial.Trial.At(eye.Column, eye.Row);
        return galemaw;
    }
}
