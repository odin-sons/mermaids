using System;
using System.IO;
using System.Linq;
using Siren;

class Tests
{
    static int checks;

    static void Check(bool success, string label)
    {
        if (!success)
            throw new Exception(label);
        checks++;
    }

    static class TestBreath
    {
        public static float maximum,
            spent;
        public static bool infinite,
            enabled;

        public static bool IsEnabled() => enabled;

        public static float GetMaxBreath(int id) => maximum;

        public static bool HasInfiniteBreath(int id) => infinite;

        public static void DrainBreath(int id, float seconds) => spent += seconds;
    }

    static void Diving()
    {
        foreach (float start in new[] { 1.2f, 1.4f, 1.5f, 1.6f, 2f, 5f })
        {
            float depth = start,
                goal = Math.Max(start, Rules.GripDepth),
                speed = 0,
                monster = Rules.WaterDepth;
            for (int step = 0; step < 120; step++)
            {
                speed += Math.Clamp(Rules.TowVertical(depth, goal) - speed, -.108f, .108f);
                depth -= speed * .02f;
                if (step % 3 == 0)
                    monster = Rules.Follow(monster, depth, 12);
            }
            Check(
                Math.Abs(depth - goal) < .2f
                    && Rules.CanKiss(Rules.Bite, false, .9f, depth, monster),
                "contact at initial depth " + start
            );
        }
        var api = new BreathApi<int>(typeof(TestBreath), typeof(TestBreath));
        Check(api.Begin(1, 18) == null, "disabled provider");
        TestBreath.enabled = true;
        TestBreath.maximum = float.NaN;
        Check(api.Begin(1, 18) == null, "invalid capacity");
        TestBreath.maximum = 30;
        var drain = api.Begin(1, 18);
        drain(.25f);
        drain(.75f);
        drain(.2f);
        Check(Math.Abs(TestBreath.spent - 5.4f) < .001f, "seconds drain capped per kiss");
        TestBreath.maximum = 60;
        TestBreath.spent = 0;
        drain = api.Begin(1, 18);
        drain(.5f);
        TestBreath.infinite = true;
        drain(.5f);
        Check(Math.Abs(TestBreath.spent - 5.4f) < .001f, "skill capacity and temporary immunity");
        TestBreath.spent = 0;
        api.Begin(1, 18)(1);
        Check(TestBreath.spent == 0, "infinite air protects stamina too");
    }

    static void Audio()
    {
        Check(
            Rules.NetLift(0) == 0 && Rules.NetLift(1) == 0 && Rules.NetLift(.5f) == 1.25f,
            "cast arc"
        );
        Check(Rules.SingleLine("a\r\nb\nc\rd\u2028e") == "a | b | c | d e", "single-line log");
        Check(
            !Rules.LogAllowed(false, 32, 1) && !Rules.LogAllowed(true, 16, 32),
            "disabled and filtered logs"
        );
        Check(Rules.LogAllowed(true, 4, 2) && Rules.LogAllowed(true, 32, 32), "logging threshold");
        var path = Path.Combine(AppContext.BaseDirectory, "Sounds.bin");
        var bank = new SoundBank(File.OpenRead(path));
        Check(new FileInfo(path).Length < 1100000, "compact sound bank budget");
        Check(bank.Groups.Count == 12, "gameplay cues and shore phrases only");
        Check(SoundBank.SampleGroup(Cue.Kiss, true) == Cue.KissA, "underwater mix");
        Check(SoundBank.SampleGroup(Cue.Kiss, false) == Cue.Kiss, "original kiss rotation");
        Check(SoundBank.SampleGroup(Cue.Wail, true) == Cue.Wail, "unrelated sound");
        var picker = new CuePicker(new Random(5));
        foreach (
            var (cue, count) in new[]
            {
                (Cue.Hum, 3),
                (Cue.Song, 5),
                (Cue.Cry, 4),
                (Cue.Kiss, 5),
                (Cue.KissA, 1),
                (Cue.Wail, 2),
                (Cue.Rock, 3),
                (Cue.Tail, 1),
                (Cue.Dive, 1),
                (Cue.Snatch, 2),
                (Cue.NetCast, 1),
                (Cue.NetCatch, 1),
            }
        )
        {
            var group = bank.Groups[cue];
            Check(group.Count == count, "variants " + cue);
            int prev = -1;
            bool valid = true;
            for (int i = 0; i < 100; i++)
            {
                int next = picker.Pick(cue, count);
                valid &= next >= 0 && next < count && (count == 1 || next != prev);
                prev = next;
            }
            Check(valid, "variant rotation " + cue);
            foreach (var entry in group)
            {
                var data = SoundBank.Decode(File.OpenRead(path), entry);
                float duration = data.Length / (float)SoundBank.Rate;
                float peak = data.Max(x => Math.Abs(x));
                Check(
                    peak > .05f && peak < .95f && data[0] == 0 && data[^1] == 0,
                    "level and fades " + cue
                );
                if (cue == Cue.KissA)
                    Check(duration > 1.6f && duration < 1.9f, "underwater tail retained");
                if (cue == Cue.Hum)
                    Check(duration >= 4 && duration <= 6.4f, "whole humming phrase");
                if (cue == Cue.Song)
                    Check(duration == 4, "song clock");
                if (cue == Cue.Cry)
                    Check(duration * 1000 <= Rules.CryDurationMs, "uninterrupted cry");
                if (cue == Cue.Snatch || cue == Cue.Rock || cue == Cue.Tail)
                {
                    int frame = SoundBank.Rate / 50;
                    int loudest = Enumerable
                        .Range(0, data.Length / frame)
                        .MaxBy(i => data.AsSpan(i * frame, frame).ToArray().Sum(x => x * x));
                    float expected =
                        cue == Cue.Rock ? .5f
                        : cue == Cue.Snatch ? .3f
                        : .54f;
                    Check(Math.Abs((loudest + .5f) / 50 - expected) < .025f, "impact " + cue);
                }
            }
        }
        Check(Rules.CanRock(2000, 8), "longship mass and beam");
        Check(!Rules.CanRock(2001, 4), "heavy narrow ship");
        Check(!Rules.CanRock(500, 8.01f), "light wide ship");
        Check(!Rules.CanRock(0, 4) && !Rules.CanRock(500, float.NaN), "invalid hull");
        Check(Rules.ReachableGrip(0) && Rules.ReachableGrip(1.15f), "grip limits");
        Check(!Rules.ReachableGrip(1.16f) && !Rules.ReachableGrip(-.01f), "high or submerged rail");
        Check(!Rules.ReachableGrip(float.NaN), "invalid water height");
        Check(Rules.OnOuterRail(0) && Rules.OnOuterRail(.1f), "rounded outer lip");
        Check(!Rules.OnOuterRail(.11f) && !Rules.OnOuterRail(1.66f), "recessed deck");
        Check(!Rules.OnOuterRail(float.NaN), "invalid rail offset");
        Check(
            Rules.RockCycle(0) == 0
                && Rules.RockCycle(1.99f) == 0
                && Rules.RockCycle(2) == 1
                && Rules.RockCycle(4) == 2
                && Rules.RockCycle(6) == -1,
            "three rock cycles"
        );
    }

    static void HullRecovery()
    {
        Check(Rules.BrakeIntoHull(-2, -3) == 0, "receding ship leaves approach intact");
        Check(Rules.BrakeIntoHull(-3, -2) == 1, "clip only relative approach");
        Check(
            Rules.BrakeIntoHull(-1, 5) == 1 && Rules.BrakeIntoHull(0, 5) == 0,
            "passing boat cannot launch swimmer"
        );
        Check(Rules.BrakeIntoHull(2, 0) == 0, "retreat freely");
        float beam = Rules.GuardBeam(4, .34f);
        Check(
            beam >= 1.32f + .34f && beam < 1.29f + .48f,
            "Karve clearance preserves rail contact"
        );
        foreach (float side in new[] { -1f, 1f })
        {
            Check(
                Rules.HullExit(0, 0, beam, 5.34f, side, out float dx, out float dz)
                    && dx == side * beam
                    && dz == 0,
                "choose hull normal at mast"
            );
            Check(
                Rules.HullExit(-side * .005f, 0, beam, 5.34f, side, out dx, out dz)
                    && Math.Abs(dx - side * .005f - side * beam) < .0001f,
                "recover on previous side of keel"
            );
            Check(
                !Rules.HullExit(side * 1.77f, 0, beam, 5.34f, side, out _, out _),
                "stable alongside"
            );
            Check(
                Rules.HullExit(.1f * side, 5.22f, beam, 5.34f, side, out dx, out dz)
                    && dx * side > 0
                    && dz > .11f,
                "deflect at bow"
            );
            float x = side * 1.77f,
                z = 0;
            bool outside = true;
            for (int i = 0; i < 200; i++)
            {
                float drive = -side;
                if (Rules.HullExit(x + drive * .12f, z, beam, 5.34f, side, out dx, out dz))
                    drive += Math.Sign(dx) * Rules.BrakeIntoHull(drive * Math.Sign(dx), 0);
                x += drive * .03f;
                outside &= side * x >= beam - .0001f;
            }
            Check(outside, "voluntary swimming stops before entering the hull");
            foreach (int turn in new[] { -1, 1 })
            foreach (float length in new[] { 10f, 16f })
            {
                float width = .4f * length;
                x = side * (Rules.GuardBeam(width, .34f) + .05f);
                z = 0;
                int visited = 0;
                bool clear = true;
                for (int i = 0; i < 950; i++)
                {
                    Rules.PatrolPoint(x, z, width, length, turn, out float tx, out float tz);
                    float step = Math.Min(
                        1,
                        .105f
                            / (float)
                                Math.Max(.001, Math.Sqrt((tx - x) * (tx - x) + (tz - z) * (tz - z)))
                    );
                    x += (tx - x) * step;
                    z += (tz - z) * step;
                    clear &=
                        Math.Abs(x) >= Rules.GuardBeam(width, .34f)
                        || Math.Abs(z) >= length * .5f + .34f;
                    if (Math.Abs(x) < .2f)
                        visited |= z > 0 ? 1 : 2;
                    if (Math.Abs(z) < .2f)
                        visited |= x > 0 ? 4 : 8;
                }
                Check(clear && visited == 15, "patrol clears all four faces");
                Rules.PatrolPoint(
                    side * 1.77f,
                    0,
                    width,
                    length,
                    -turn,
                    out float reverseX,
                    out float reverseZ
                );
                Check(
                    reverseX * side > 0 && reverseZ * side * turn < 0,
                    "shallow reversal stays on same bank"
                );
            }
        }
    }

    static void RailApproach()
    {
        HullRecovery();
        Check(
            !Rules.GuardContact(1099, false) && Rules.GuardContact(1100, false),
            "guard on impact only"
        );
        Check(
            !Rules.GuardContact(1100, true) && !Rules.GuardContact(1250, false),
            "no guard after catch"
        );
        Check(
            Rules.CutsNet(.1f, 0, 0, 0, 0) && Rules.CutsNet(0, 1, 0, 0, 0),
            "slash or pierce cuts"
        );
        Check(Rules.CutsNet(0, 0, 1, 0, 0) && Rules.CutsNet(0, 0, 0, 1, 0), "tool damage cuts");
        Check(
            Rules.CutsNet(0, 0, 0, 0, 1) && !Rules.CutsNet(0, 0, 0, 0, 0),
            "electricity cuts, unrelated damage ignored"
        );
        Check(
            !Rules.NetStagger(-1, 10, 9) && Rules.NetStagger(0, 10, 9),
            "stagger after escape window"
        );
        Check(
            !Rules.NetStagger(20, 10, 10)
                && !Rules.NetStagger(600, 10, 9)
                && !Rules.NetStagger(0, 0, -1),
            "single stagger per active net"
        );
        Check(!Rules.LastResort(.6f, true, 10, true), "do not net a follower");
        Check(
            !Rules.LastResort(0, false, 2, false) && Rules.LastResort(0, false, 4, false),
            "wait for failed lure"
        );
        Check(
            Rules.LastResort(-1, true, 0, false) && Rules.LastResort(0, false, 1.5f, true),
            "escape or distracted"
        );
        Check(
            Rules.NetTug - Rules.NetHit == 800
                && Rules.TowSpeed(1899, 5) == 0
                && Rules.HaulEnd <= 3000,
            "cut window and haul limit"
        );
        Check(
            Rules.ArrivalWeight(8, 3, .45f) == 0 && Rules.ArrivalWeight(.2f, .2f, .45f) == 1,
            "brake at the hull"
        );
        Check(
            Rules.ArrivalWeight(2, 1.5f, .45f) > Rules.ArrivalWeight(2, .5f, .45f),
            "brake sooner at speed"
        );
        Check(
            Rules.ArrivalWeight(0, 2, 0) == 1 && Rules.HullDrag(2, 0) == 0,
            "drop attraction at hull even without braking"
        );
        Check(Rules.HullDrag(0, .45f) == 0 && Rules.HullDrag(3, .45f) == .45f, "bounded hold drag");
        float coast = .85f,
            gap = 2;
        for (int tick = 0; tick < 200; tick++)
        {
            float mix = Rules.ArrivalWeight(gap, coast, .45f);
            coast +=
                .02f * ((1 - mix) * Math.Max(0, .85f - coast) - mix * Rules.HullDrag(coast, .45f));
            gap -= .02f * coast;
        }
        Check(gap > 0 && gap < 1 && coast < .2f, "coasting boat settles before passing the singer");
        Check(
            Rules.PursuitSpeed(2.1f, 2.5f, false) == 5 && Rules.PursuitSpeed(2.1f, 2.5f, true) < 4,
            "sprint then match oars"
        );
        Check(
            Rules.PursuitSpeed(2.1f, 8, false) == 5.8f && Rules.PursuitSpeed(4, 0, true) == 4,
            "bounded pursuit speed"
        );
        Check(
            Rules.RowBrake(1, 2, .45f, 1) == 0 && Rules.RowBrake(.4f, 0, .45f, 1) == 0,
            "no forward rowing boost"
        );
        Check(
            Rules.RowBrake(-1, 5, .45f, 1) == -.45f && Rules.RowBrake(-1, -1, .45f, 1) == 0,
            "bounded braking"
        );
        Check(Rules.RowBrake(0, 2, .45f, 1) == 0, "lateral song does not change thrust");
        Check(
            Rules.NetRange(5, .35f, .2f) && Rules.NetRange(10, 3.15f, 1.3f),
            "wading and swimming net targets"
        );
        Check(
            !Rules.NetRange(5, .8f, 0) && !Rules.NetRange(5, 3.16f, 1),
            "dry and deep exclusions"
        );
        Check(
            Rules.ValidTow(2.3f, 13, true) && Rules.ValidTow(15, 13, false),
            "tow range boundaries"
        );
        Check(
            !Rules.ValidTow(2.31f, 1, true)
                && !Rules.ValidTow(15.1f, 1, false)
                && !Rules.ValidTow(1, 13.1f, false),
            "out of range tow"
        );
        Check(
            !Rules.ValidTow(float.NaN, 1, true)
                && !Rules.ValidTow(1, float.NaN, false)
                && !Rules.ValidTow(1, float.PositiveInfinity, true),
            "invalid tow geometry"
        );
        Check(!Rules.NetRange(2, 1, .4f) && !Rules.NetRange(10.1f, 1, .4f), "net standoff range");
        Check(
            Rules.NetCatch(1, false) && !Rules.NetCatch(1.4f, false) && !Rules.NetCatch(0, true),
            "dodge and miss"
        );
        Check(
            Rules.TowSpeed(1050, 6) == 0 && Rules.TowSpeed(4500, 6) == 0,
            "no early or late pull"
        );
        Check(
            Rules.TowSpeed(2100, 6) > Rules.TowSpeed(2600, 6) && Rules.TowSpeed(2100, .5f) == 1,
            "tow slows at destination"
        );
        Check(
            Rules.BankPace(350, -1, 5) == 0 && Rules.BankPace(350, 0, 5) == 0,
            "circle before towing"
        );
        Check(
            Rules.BankPace(350, .9f, 5) > 2.84f && Rules.BankPace(750, .9f, 5) < .33f,
            "shore stroke and recovery"
        );
        Check(
            Rules.BankPace(350, .9f, .2f) <= .4f && Rules.BankPace(10000, 1, 6) == 0,
            "shore pull ends"
        );
        Check(
            Rules.BankDuration(1) == 3000
                && Rules.BankDuration(4) == 4600
                && Rules.BankDuration(9) == 6000,
            "distance-based bank grab"
        );
        Check(
            Rules.TowLimit(6000, 5160) == 9160 && Rules.TowLimit(6000, 5999) == 9999,
            "swim extension"
        );
        Check(
            Rules.TowLimit(6000, 6000) == 6000 && Rules.TowLimit(90000, -1) == 10000,
            "expired bank"
        );
        Check(
            Rules.SwimPace(-.1f, 4) == 0
                && Rules.SwimPace(.9f, 4) == 2.5f
                && Rules.SwimPace(.9f, .25f) == .5f,
            "swim lead and braking"
        );
        Check(
            Rules.ShoreProgress(8, 7.8f, -.01f) && Rules.ShoreProgress(8, 7.94f, .1f),
            "shore progress"
        );
        Check(
            !Rules.ShoreProgress(8, 8.5f, .1f) && !Rules.ShoreProgress(8, 8, .01f),
            "sideways or backwards"
        );
        // Replay the shallow beach approach after the initial turn around the player.
        long extendedShore = Rules.ShoreDeadline(6000, 5340, 5100, 2.09f);
        Check(
            extendedShore > 7500 && Rules.BankPace(6350, .85f, 1.35f) > 2,
            "shore pull continues before swimming"
        );
        Check(Rules.TowLimit(extendedShore, 7200) == 10000, "shared haul budget");
        Check(
            Rules.ShoreDeadline(6000, 5600, 4600, 2) == 6000
                && Rules.ShoreDeadline(6000, 6000, 5900, 2) == 6000,
            "no extension after stall or expiry"
        );
        Check(Rules.ShoreDeadline(9800, 9500, 9400, 2) == 10000, "hard shore deadline");
        float channelLeft = 9.35f;
        for (int tick = 0; tick < Rules.SwimTowLimit; tick += 20)
            channelLeft -= Rules.SwimPace(.9f, channelLeft) * .02f;
        Check(channelLeft < .35f, "cross last depth sample before swim deadline");
        Check(Rules.BankPace(3350, .9f, 5) > 2.8f, "late bank stroke");
        Check(Rules.BankScore(3.2f, 5, 0, -1) > Rules.BankScore(4, 6, 2, 1), "nearest dive site");
        Check(
            Rules.BankScore(3.2f, 6, 0, -1) > Rules.BankScore(3, 2, 2, 1),
            "prefer a reachable dive"
        );
        Check(Rules.BankScore(2, 4, 1, -1) > Rules.BankScore(2, 4, 0, 1), "earlier depth gain");
        Check(
            Rules.BankScore(2.5f, 6, 0, 0) > Rules.BankScore(1.5f, 3, 1, 1),
            "deeper shallow fallback"
        );
        Check(
            !Rules.BankStalled(1700, 500) && Rules.BankStalled(1750, 500),
            "stall grace covers recovery"
        );
        Check(
            Rules.BankBlend(false, 1, .1f) == 0
                && Rules.BankBlend(true, 0, .15f) == .5f
                && Rules.BankBlend(true, .9f, .1f) == 1,
            "hands stay low until swimming"
        );
        Check(
            Rules.ReturnScore(1.6f, 20, 0, -1) > Rules.ReturnScore(1, 1, 1, 1),
            "channel over puddle"
        );
        Check(Rules.ReturnScore(2, 3, 0, 1) > Rules.ReturnScore(2, 9, 0, 1), "nearby swimming");
        Check(Rules.BankPace(350, .9f, 5) == Rules.BankPace(1100, .9f, 5), "shore phase repeats");
        Check(!Rules.CombatSong(.6f, true, 1, 6, .1f), "do not sing at an approaching player");
        Check(Rules.CombatSong(-2, true, 2, 0, 1), "prioritize a fleeing swimmer");
        Check(
            Rules.CombatSong(0, false, 0, .8f, .1f) && !Rules.CombatSong(0, false, 0, .8f, .9f),
            "fatigue speeds up song choice"
        );
        Check(!Rules.CombatSong(0, false, 1, 4, 0), "do not sing at a sidestepping player");
        Check(Rules.Counter(1, 0, .1f) == ActionId.Evade, "sidestep");
        Check(Rules.Counter(1, 0, .4f) == ActionId.Swipe, "poison swipe");
        Check(
            Rules.Counter(1, 1, .4f) == ActionId.Tail && Rules.Counter(2, 0, .4f) == ActionId.Tail,
            "no distant swipe"
        );
        Check(Rules.Counter(1, 0, .8f) == ActionId.Tail, "keep sweep available");
        foreach (long seed in new long[] { 0, 359, 2375 })
        {
            long last = -1;
            int kicks = 0,
                previous = 0;
            for (long ms = 0; ms < 29000; ms += 50)
            {
                long clock = Rules.BeachClock(ms, seed);
                if (clock <= last)
                    throw new Exception("kick clock reversed");
                last = clock;
                int pulse = Rules.Kick(clock);
                if (pulse != 0 && previous == 0)
                    kicks++;
                previous = pulse;
            }
            Check(kicks == 20, "two impulses per cycle");
        }
        Check(
            Rules.Kick(180) == 1
                && Rules.Kick(1800) == 2
                && Rules.Kick(2800) == 0
                && Rules.Kick(4000) == 1,
            "beached kick rhythm"
        );
        Check(
            Rules.LeechName("Leech")
                && Rules.LeechName("Leech(Clone)")
                && Rules.LeechName("Leech_Brood(Clone)"),
            "wail recognizes leeches"
        );
        Check(
            !Rules.LeechName("Serpent(Clone)") && !Rules.LeechName("Draugr(Clone)"),
            "wail only calls leeches"
        );
        Check(
            Rules.Stranded(false, true, false, 0) && Rules.Stranded(false, true, true, .9f),
            "shore and deck"
        );
        Check(
            !Rules.Stranded(false, false, false, 0) && !Rules.Stranded(true, true, true, 1.4f),
            "air and keel"
        );
        Check(
            !Rules.Stranded(false, true, false, .8f)
                && Rules.Stranded(true, true, false, .8f)
                && Rules.Stranded(true, true, false, 1f)
                && !Rules.Stranded(true, true, false, Rules.WaterDepth),
            "return to swimming without flicker"
        );
        Check(
            Rules.Flop(.3f) > .9f
                && Rules.Flop(1.3f) == 0
                && Rules.Flop(1.9f) > .5f
                && Rules.Flop(3) == 0,
            "tail flicks and rest"
        );
        Check(
            Rules.ApproachSide(-.08f, 1) == 1 && Rules.ApproachSide(.05f, -1) == -1,
            "steady side near keel"
        );
        Check(Rules.ApproachSide(-1, 1) == -1, "switch on opposite side");
        Check(
            Rules.HullRelativePose(ActionId.RailSong)
                && Rules.HullRelativePose(ActionId.Rock)
                && Rules.HullRelativePose(ActionId.Snatch)
                && !Rules.HullRelativePose(ActionId.Swim),
            "anchored head clearance"
        );
        Check(!Rules.RoundEnd(1.8f, 0, 4, 10, 1, out _, out _), "already at gunwale");
        foreach (float side in new[] { -1f, 1f })
        foreach (float end in new[] { -1f, 1f })
        foreach (float length in new[] { 10f, 16f })
        {
            float width = length * .4f,
                x = side * .05f,
                z = end * (length * .5f + .6f);
            int steps = 0;
            bool cleared = false;
            while (
                Rules.RoundEnd(x, z, width, length, side, out float tx, out float tz)
                && steps++ < 100
            )
            {
                if (tz != z && x * side < width * .5f)
                    throw new Exception("cut across stem");
                cleared |= x * side >= width * .5f;
                float dx = tx - x,
                    dz = tz - z;
                float scale = Math.Min(1, .105f / (float)Math.Sqrt(dx * dx + dz * dz));
                x += dx * scale;
                z += dz * scale;
            }
            Check(
                cleared
                    && steps < 100
                    && x * side >= width * .5f
                    && Math.Abs(z) <= length * .25f + .18f,
                "round hull to a side grip"
            );
        }
    }

    static void WaterCombat()
    {
        Check(
            Rules.Release == 3000 && Rules.Bite == 2400 && Rules.Face(240),
            "three second phases"
        );
        Check(
            Math.Abs(Rules.ResistanceTime(3) - 1.8f) < .001f
                && Rules.ResistanceTime(3.8f) == 2.15f
                && Rules.ResistanceTime(1.4f) == 1.4f,
            "legacy escape window"
        );
        Check(
            Rules.TailImpact == 740 && Rules.SnatchContact == 600 && Rules.StunDuration == 1600,
            "telegraphs"
        );
        Check(Rules.TailPush(0) == 0 && Rules.TailPush(12) == 36, "native tail impulse");
        Check(
            Rules.Surge(12, 0) == 6 && Rules.Surge(12, .46f) == 0 && Rules.Surge(0, 0) == 0,
            "underwater impulse"
        );
        Check(
            Rules.Surge(12, .2f) > Rules.Surge(12, .4f) && Rules.Surge(40, 0) == 8,
            "bounded impulse"
        );
        Check(
            Rules.Beckon(0) == 0 && Rules.Beckon(1) == 1 && Rules.Beckon(3) == 0,
            "hand invitation"
        );
        Check(
            Rules.LureDip(3) == 0 && Rules.LureDip(4) == 1 && Rules.LureDip(5) == 0,
            "brief eye-level dip"
        );
        Check(Rules.SwipeWind(.24f) == 1 && Rules.SwipeWind(.9f) == 0, "claw windup and release");
        Check(
            Rules.SwipeArc(.37f) > .99f && Rules.SwipeArc(.2f) == 0 && Rules.SwipeArc(.6f) == 0,
            "claw impact timing"
        );
        Check(
            Rules.Feint(0) == 0 && Rules.Feint(920) == 1 && Rules.Feint(2300) == 0,
            "approach and retreat"
        );
        Check(!Rules.RailLost(.91f, 0) && !Rules.RailLost(.91f, 499), "brief hull drift");
        Check(
            Rules.RailLost(.91f, 500) && Rules.RailLost(1.41f, 0),
            "sustained or abrupt hull separation"
        );
        Check(!Rules.RailLost(.88f, 1200), "rail reacquired");
        foreach (float height in new[] { 0f, .45f, .85f, 1.4f, 1.6f })
        {
            float velocity = Rules.LaunchSpeed(height, -9.81f);
            Check(
                Math.Abs(velocity * velocity / 19.62f - height - .27f) < .001f,
                "lift above gunwale"
            );
        }
        Check(
            Rules.TailContact(3.4f, 3.4f, 1, 0) && Rules.TailContact(6, 6, 1, 0),
            "custom tail radius extends beyond the animation"
        );
        Check(
            !Rules.TailContact(1.86f, Rules.DefaultTailRadius, 1, 0)
                && !Rules.TailContact(3.41f, 3.4f, 1, 0),
            "tail misses beyond the configured radius"
        );
        Check(!Rules.TailContact(1.4f, 1.3f, 1, 0), "shorter custom radius respected");
        Check(
            !Rules.TailContact(1.5f, 3.4f, .55f, 0) && !Rules.TailContact(1.5f, 3.4f, 1, 1.1f),
            "outside swing arc"
        );
        Check(Rules.TailContact(1.85f, 2, .8f, 1), "forward tail hit");
        Check(
            !Rules.TailContact(1.5f, 2, -1, 0) && !Rules.TailContact(1.5f, 2, .2f, 0),
            "clear rear and side"
        );
        Check(
            !Rules.TailContact(2.1f, 2, 1, 0) && !Rules.TailContact(1, 2, 1, -1.7f),
            "tail reach"
        );
        Check(Rules.ContactWeight(0) == 0 && Rules.ContactWeight(3) < .001f, "release endpoints");
        Check(Rules.ContactWeight(1) == 1 && Rules.ContactWeight(2.6f) == 1, "continuous hold");
        Check(
            Rules.KissLean(1.8f) == 0
                && Rules.KissLean(Rules.Bite * .001f) > .999f
                && Rules.KissLean(2.95f) == 0,
            "lip contact timing"
        );
        Check(
            Rules.Reinforcements(true, 0, 4, 30) == 3 && Rules.Reinforcements(true, 0, 1, 30) == 1,
            "spawn cap"
        );
        Check(
            Rules.Reinforcements(false, 0, 4, 30) == 0 && Rules.Reinforcements(true, 1, 4, 30) == 0,
            "reuse and opt out"
        );
        Check(Rules.Reinforcements(true, 0, 4, 6) == 0, "no point blank summons");
        Check(
            Rules.OffensiveRange(true, true, 16, 30) && !Rules.OffensiveRange(true, true, 17, 30),
            "swimmer aggro"
        );
        Check(
            !Rules.OffensiveRange(true, false, 2, 30) && !Rules.OffensiveRange(false, true, 2, 30),
            "no offensive call"
        );
        Check(Rules.EscortTime(45) == 8500 && Rules.EscortTime(5) == 3000, "attack between calls");
    }

    static void Measure()
    {
        var roster = Summons.Parse("Leech:3, Serpent:1", msg => throw new Exception(msg));
        var inputs = new[] { "Leech(Clone)", "Serpent(Clone)", "Draugr(Clone)", "Neck(Clone)" };
        int hits = 0;
        var watch = new System.Diagnostics.Stopwatch();
        for (int pass = 0; pass < 6; pass++)
        {
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            watch.Restart();
            for (int i = 0; i < 1000000; i++)
                if (roster.Contains(inputs[i & 3]))
                    hits++;
            watch.Stop();
            long used = GC.GetAllocatedBytesForCurrentThread() - bytes;
            if (pass > 0)
                Console.WriteLine(
                    $"1000000 summon matches {watch.Elapsed.TotalMilliseconds:F3} ms, allocated {used} bytes"
                );
        }
        Check(hits == 3000000, "roster benchmark");
        byte[] raw = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Sounds.bin"));
        var bank = new SoundBank(new MemoryStream(raw));
        for (int pass = 0; pass < 6; pass++)
        {
            int clips = 0,
                samples = 0;
            watch.Restart();
            foreach (var group in bank.Groups.Values)
            foreach (var clip in group)
            {
                samples += SoundBank.Decode(new MemoryStream(raw), clip).Length;
                clips++;
            }
            watch.Stop();
            if (pass > 0)
                Console.WriteLine(
                    $"Decoded {clips} clips {samples} samples in {watch.Elapsed.TotalMilliseconds:F3} ms"
                );
        }
    }

    static void RewardAssets()
    {
        using var file = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "rewards.bin.gz"));
        using var stream = new System.IO.Compression.GZipStream(
            file,
            System.IO.Compression.CompressionMode.Decompress
        );
        using var reader = new BinaryReader(stream);
        foreach (var name in new[] { "tail", "necklace" })
        {
            int faces = reader.ReadInt32();
            Check(faces > 0 && faces <= 21845, name + " mesh fits 16-bit indices");
            bool valid = true;
            for (int i = 0; i < faces * 9; i++)
                valid &= Math.Abs(reader.ReadSingle()) < 1;
            Check(valid, name + " mesh bounds");
            Check(reader.ReadBytes(faces * 3).Length == faces * 3, name + " palette");
            byte[] icon = reader.ReadBytes(128 * 128 * 4);
            Check(
                icon.Length == 65536
                    && icon[3] == 0
                    && icon.Where((_, i) => i % 4 == 3).Count(alpha => alpha > 128) > 1024,
                name + " icon"
            );
        }
        int fittedFaces = reader.ReadInt32();
        Check(fittedFaces > 0 && fittedFaces <= 21845, "wearable necklace fits 16-bit indices");
        bool fittedValid = true;
        for (int i = 0; i < fittedFaces * 9; i++)
            fittedValid &= Math.Abs(reader.ReadSingle()) < .4f;
        Check(fittedValid, "wearable necklace bounds");
        Check(stream.ReadByte() == -1, "reward stream complete");
    }

    static void Main(string[] args)
    {
        TranslationTests.Run(Check);
        var actions =
            "Swim Dive Death Song Rock Tail Wail Wait Snatch RailSong Stunned Stranded Net Haul Swipe Evade".Split(
                ' '
            );
        for (int i = 0; i < actions.Length; i++)
            Check(((ActionId)i).ToString() == actions[i], "wire id " + actions[i]);
        Check(
            Rules.CanHunt(false, false) && Rules.CanHunt(true, true) && !Rules.CanHunt(true, false),
            "passive enemies only retaliate"
        );
        Check(Rules.RemembersAttacker(29999, false), "briefly lost attacker");
        Check(!Rules.RemembersAttacker(30000, false), "forget unseen attacker");
        Check(Rules.RemembersAttacker(31000, true), "can still hear or see attacker");
        Check(!Rules.RemembersAttacker(-1, false), "reject future sighting");
        Check(Rules.CanJoin("1.0.0", "1.0.0"), "matching Mermaids versions");
        foreach (
            var other in new string[] { null, "", "1.0", "1.0.1", "1.0.0 ", "0.9.0", "1.0.0-beta" }
        )
            Check(!Rules.CanJoin("1.0.0", other), "reject missing or mismatched version " + other);
        Check(!Rules.CanJoin(null, null), "missing version on both sides");
        Check(
            !Rules.Fresh(101, 0, 100) && !Rules.Fresh(10, 10, 100),
            "reject future or duplicate effects"
        );
        Check(PeerVersion.DependencyNotice("local.required16", "1.0.0") == "local.required16 ≥ 1.0.0",
            "show additional ServerSync minimum");
        Check(PeerVersion.DependencyNotice("optional", "0.0.0") == null, "skip zero minimum");
        Check(PeerVersion.DependencyNotice("<b>spoof</b>", "1.0") == null, "reject rich text");
        Check(PeerVersion.DependencyNotice("bad", "one") == null, "ignore invalid version");
        Check(PeerVersion.DependencyNotice(new string('a', 81), "1.0") == null, "limit identifier length");
        foreach (var provider in Enum.GetValues<SyncProvider>())
        {
            foreach (var other in Enum.GetValues<SyncProvider>())
            {
                var peer = new PeerVersion(server: true);
                peer.Receive(PeerVersion.Hello("1.1.0", other));
                Check(peer.Matches("1.1.0") && !peer.Matches("1.0.0"), "independent version check");
                var client = new PeerVersion(server: false);
                client.Receive(PeerVersion.Hello("1.1.0", provider));
                bool allowed = provider == SyncProvider.ServerSync || provider == other;
                Check(peer.AcceptsProvider(provider) == allowed, $"server {provider} vs {other}");
                Check(client.AcceptsProvider(other) == allowed, $"client {other} vs {provider}");
                Check(client.NeedsCcs("1.1.0", other) == !allowed, "CCS notice only for incompatible clients");
                Check(!client.NeedsCcs("1.0.0", other), "preserve real version errors");
                Check(!peer.NeedsCcs("1.1.0", provider), "server never queues client notice");
                Check(!peer.Receive(PeerVersion.Hello("1.1.0", provider)) && peer.RemoteProvider == other,
                    "duplicate cannot replace provider");
            }
        }
        foreach (var hello in new[] { null, "1.1.0", "1.1.0|", "1.1.0|0", "1.1.0|Local", "1.1.0|Local|ServerSync" })
        {
            var peer = new PeerVersion(server: true);
            peer.Receive(hello);
            Check(!Enum.GetValues<SyncProvider>().Any(peer.AcceptsProvider), "invalid provider rejected");
            var client = new PeerVersion(server: false);
            client.Receive(hello);
            Check(!client.NeedsCcs("1.1.0", SyncProvider.ServerSync), "no CCS notice for unknown provider");
        }
        var handshake = new PeerVersion(server: false);
        Check(!handshake.Matches("1.0.0"), "client missing handshake");
        Check(handshake.Receive("1.0.0") && handshake.Matches("1.0.0"), "client version accepted");
        Check(
            !handshake.Receive("1.0.1") && handshake.Matches("1.0.0"),
            "duplicate cannot replace version"
        );
        Check(!new PeerVersion(server: false).Matches("1.0.0"), "new connections start unverified");
        Check(
            !Rules.ActiveWindow(-1, 500)
                && Rules.ActiveWindow(0, 500)
                && Rules.ActiveWindow(499, 500)
                && !Rules.ActiveWindow(500, 500),
            "network window boundaries"
        );
        Check(
            !Rules.ValidTug(0, 0, 10)
                && Rules.ValidTug(1000, 2900, 3000)
                && !Rules.ValidTug(1000, 900, 1000)
                && !Rules.ValidTug(1000, 6000, 6001),
            "reject stale cast and invalid order"
        );
        Check(!Rules.ValidTug(1000, 2900, 3500), "expired net tug");
        Check(
            Rules.CanRespond(3, 0, false) == false
                && Rules.CanRespond(3, 0, true)
                && !Rules.CanRespond(3, 8, true),
            "new owner may respond until processed"
        );
        if (args.Contains("--measure"))
            Measure();
        int warnings = 0;
        var roster = Summons.Parse(
            "Leech:3, Serpent:1, FishMod, Siren:1, Player, :3, Troll:0, Leech:2, Boss:13, Foo:bad",
            _ => warnings++
        );
        Check(roster.Counts.Count == 3 && warnings == 7, "skip invalid summon entries");
        Check(
            roster.Counts["Leech"] == 3
                && roster.Counts["Serpent"] == 1
                && roster.Counts["FishMod"] == 1,
            "mixed roster"
        );
        Check(
            roster.Contains("Leech_Brood(Clone)")
                && roster.Contains("Serpent(Clone)")
                && !roster.Contains("SerpentBoss(Clone)"),
            "exact roster names"
        );
        Check(Summons.Parse("", _ => { }).Counts.Count == 0, "empty summons");
        Check(
            Rules.Reinforcements(true, 0, 9, 30, 7) == 7
                && Rules.Reinforcements(true, 0, 2, 30, 7) == 2,
            "shared summon cap"
        );

        WaterCombat();
        RewardAssets();
        Diving();
        Audio();
        RailApproach();
        bool Coast(float water, float shore) =>
            Rules.CoastalHabitat(0, 0, (x, z) => x >= shore ? -.1f : x >= shore - 2 ? .5f : water);
        Check(Coast(12, 48), "coast at both limits");
        Check(!Coast(12.01f, 20), "deep ocean next to land");
        Check(!Coast(4, 49), "submerged shelf without nearby land");
        Check(!Coast(26, 100), "open ocean");
        Check(!Coast(1.9f, 12), "shallow coastline");
        Check(Rules.CoastalHabitat(0, 0, (x, z) => Math.Min(6, Math.Abs(x - 20) * .4f - .1f)), "island");
        Check(!Rules.CoastalHabitat(0, 0, (x, z) => Math.Max(0, 6 - x * .5f)), "level shelf");
        Check(!Rules.CoastalHabitat(0, 0, (x, z) => Math.Max(-.000002f, 6 - x * .5f)), "level interpolation");
        Check(!Rules.CoastalHabitat(0, 0, (x, z) => x >= 20 ? -1 : 6), "cliff");
        Check(Rules.HasShallows(0, 0, (x, z) => x == 48 ? .8f : 24), "rest at range limit");
        int probes = 0;
        Check(Rules.HasShallows(0, 0, (x, z) =>
        {
            probes++;
            return x == 0 && z == 0 ? .4f : 24;
        }) && probes == 1, "check nearest foothold first");
        var visited = new System.Collections.Generic.HashSet<(float, float)>();
        bool ordered = true;
        float previousDistance = -1;
        Check(!Rules.HasShallows(0, 0, (x, z) =>
        {
            float distance = x * x + z * z;
            ordered &= distance >= previousDistance && visited.Add((x, z));
            previousDistance = distance;
            return 24;
        }), "no foothold");
        Check(ordered, "shore grid visits each sample once in distance order");
        for (int x = -48; x <= 48; x += 2)
            for (int z = -48; z <= 48; z += 2)
                if (x * x + z * z <= 48 * 48)
                    ordered &= visited.Remove((x, z));
        Check(ordered && visited.Count == 0, "no points beyond original shore grid");
        Check(!Rules.HasShallows(0, 0, (x, z) => x >= 48 && z >= 2 ? .2f : 24), "outside radius");
        Check(!Rules.HasShallows(0, 0, (x, z) => .81f), "too deep to rest");
        Check(!Rules.HasShallows(0, 0, (x, z) => -3), "land alone is not shallow water");
        Check(Rules.HasShallows(0, 0, (x, z) => x > 12 ? .1f : 24), "vertical shelf");
        Check(Rules.HasShallows(0, 0, (x, z) => x == 16 && z == 8 ? .2f : x == 8 ? -3 : 24),
            "shoal behind an obstacle");
        Check(Rules.BoardingLadder("Ladder", 2, 48 * 48), "boarding ladder at range limit");
        Check(Rules.BoardingLadder("Hull", 3, 10), "custom boarding ladder");
        Check(!Rules.BoardingLadder("$lu_box_name", 1.5f, 10), "deck storage is not a boarding ladder");
        Check(!Rules.BoardingLadder("Ladder", 0, 10), "unusable ladder");
        Check(!Rules.BoardingLadder("Ladder", 2, 48 * 48 + 1), "ladder beyond range");
        Check(Rules.BankHeight(-.8f) && Rules.BankHeight(1.25f), "low support");
        Check(!Rules.BankHeight(1.26f) && !Rules.BankHeight(-.81f), "out of reach");
        Check(!Rules.CoastalHabitat(0, 0, (x, z) => x*x + z*z < 49 ? 5 : -1), "pond");
        Check(Rules.HasExit(0, 0, (x, z) => 4), "open water");
        Check(!Rules.HasExit(0, 0, (x, z) => 2), "no deep endpoint");
        Check(!Rules.HasExit(0, 0, (x, z) => x*x + z*z < 49 ? 5 : 0), "isolated pit");
        Check(!Rules.HasExit(0, 0, (x, z) => x*x + z*z < 4 ? 1.99f : 5), "shallow origin");
        Check(!Rules.HasExit(0, 0, (x, z) => Math.Abs(x) < .8 ? 5 : 0), "narrow ditch");
        Check(!Rules.HasExit(0, 0, (x, z) => x*x + z*z > 50 && x*x + z*z < 100 ? 1.59f : 5), "shoal");
        Check(Rules.HasExit(0, 0, (x, z) => z >= 36 ? 3.25f : z < 1 ? 2 : 1.6f), "passage boundaries");
        Check(Rules.Choose(2, true, 0, 0, 0) == ActionId.Dive, "close swimmer");
        Check(Rules.Choose(2, false, 0, 0, 0) == ActionId.Song, "pull from deck");
        Check(Rules.Choose(16, false, 10, 11, 0) == ActionId.Swim, "song cooldown");
        Check(Rules.Choose(2, true, 10, 11, 11) == ActionId.Swim, "release grace");
        Check(Rules.Choose(19, false, 20, 0, 0) == ActionId.Swim, "chase");
        Check(Rules.CanKiss(2400, false, 1, 3, 3), "underwater contact");
        Check(!Rules.CanKiss(2399, false, 1, 3, 3), "windup");
        Check(!Rules.CanKiss(2500, true, 1, 3, 3), "no replay");
        Check(!Rules.CanKiss(2701, false, 1, 3, 3), "expired");
        Check(!Rules.CanKiss(2500, false, 1, 1, 3), "target above water");
        Check(!Rules.CanKiss(2500, false, 1, 3, 1), "singer above water");
        Check(!Rules.CanKiss(2500, false, 3, 3, 3), "out of range");
        Check(Rules.Song(249, 10, 1) == 0, "warning");
        Check(Rules.Song(275, 18, -2) < .01, "gentle onset");
        Check(Rules.Song(1000, 18, 1) < Rules.Song(1700, 18, 1), "gradual pull");
        Check(Rules.Song(3700, 18, 1) < Rules.Song(2700, 18, 1), "release");
        Check(Rules.Song(4000, 12, 1) == 0, "song ends");
        Check(Rules.Song(700, 20, 1) == 0, "outside");
        Check(Rules.Song(700, 12, 7) == 0, "above");
        Check(Rules.Song(700, 1, 0) == 0, "stop");
        float held = 0;
        for (int i = 0; i < 89; i++)
            held = Rules.InputTime(held, true, .02f);
        Check(held < 1.799f, "1.78 seconds");
        Check(Rules.InputTime(held, true, .02f) >= 1.799f, "1.8 seconds");
        Check(Rules.InputTime(held, false, .02f) == 0, "continuous effort");
        Check(!Rules.Face(239) && Rules.Face(240), "turn window");
        Check(Rules.Face(Rules.Bite) && !Rules.Face(Rules.Release), "lock bounded");
        Check(Rules.Cry(true, false, 2100, true), "escape cry");
        Check(!Rules.Cry(true, true, 2450, true), "no cry after contact");
        Check(!Rules.Cry(false, false, 1000, true), "no song cry");
        Check(!Rules.Cry(true, false, 5000, false), "no timeout cry");
        Check(Rules.Fresh(100, 0, 999), "recent cry");
        Check(!Rules.Fresh(100, 0, 1000) && !Rules.Fresh(100, 100, 101), "no replay");
        Check(!Rules.Fresh(100, 0, 99), "clock skew");
        Check(Rules.Maneuver(8199, 14) && !Rules.Maneuver(8200, 14), "bounded retreat");
        Check(!Rules.Maneuver(500, 14.1f), "far attacker");
        Check(!Rules.Approach(1599, -1, 2), "circle first");
        Check(Rules.Approach(1600, -.8f, 3), "rear approach");
        Check(!Rules.Approach(1600, .7f, 3), "continue around front");
        Check(!Rules.Behind(0) && Rules.Behind(-.55f), "rear cone");
        Check(
            !Rules.Shallow(.99f) && Rules.Shallow(1) && Rules.Shallow(2) && !Rules.Shallow(2.01f),
            "shore bounds"
        );
        Check(
            Rules.RollTorque(-1, 1, 1, 20, 1, .001f, 2) == 0
                && Rules.RollTorque(6000, 1, 1, 20, 1, .001f, 2) == 0,
            "stop controller"
        );
        Check(
            Rules.Slide(.2f, 2) == 0 && Rules.Slide(.35f, 2) == -2 && Rules.Slide(-.35f, 2) == 2,
            "downhill only"
        );
        foreach (float side in new[] { 1f, -1f })
        {
            float angle = 0,
                rate = 0,
                low = 0,
                high = 0;
            var peaks = new float[6];
            float maxTorque = 0;
            for (int t = 0; t < 6000; t += 20)
            {
                float torque = Rules.RollTorque(t, angle, rate, 20, side, 1f / 1320, 2);
                rate += .02f * torque / 1320;
                maxTorque = Math.Max(maxTorque, Math.Abs(torque));
                peaks[t / 1000] = Math.Max(peaks[t / 1000], Math.Abs(angle));
                angle += rate * .02f * 57.29578f;
                low = Math.Min(angle, low);
                high = Math.Max(angle, high);
            }
            Check(maxTorque <= 8000, "limited grip force");
            Check(peaks[0] < peaks[2] && peaks[2] < peaks[4], "successive roll peaks");
            Check(low < -14 && high > 14 && high < 23 && low > -23, "bounded alternating roll");
            Check(
                Rules.RollTorque(500, 0, 0, 20, side, .001f, 2) * side / 1000
                    > Rules.RollTorque(500, 0, 0, 20, side, .0005f, 2) * side / 2000,
                "same beam and grip, heavier hull accelerates less"
            );
        }
        Check(
            Rules.RockSwing(.5f) < Rules.RockSwing(2.5f)
                && Rules.RockSwing(2.5f) < Rules.RockSwing(4.5f),
            "pulls build up over three cycles"
        );
        Check(Rules.RollTorque(500, 0, 0, 20, 1, 0, 2) == 0, "locked axis");
        Check(Rules.RollTorque(500, 0, 0, 20, 1, .001f, 0) == 0, "no leverage");
        Check(Rules.Exposed(false, 2) && !Rules.Exposed(false, 2.2f), "arm reach");
        Check(!Rules.Exposed(true, 1), "secured rider");
        Check(
            Rules.Yank(600, 4) == 0 && Rules.Yank(700, 4) > 0 && Rules.Yank(700, 4) < 4,
            "snatch windup"
        );
        Check(Rules.Yank(1050, 4) == 4 && Rules.Yank(1750, 4) == 0, "snatch release");
        Check(Rules.SnatchBlend(0) == 0 && Rules.SnatchBlend(390) == .5f, "leap from the water");
        Check(Rules.SnatchBlend(600) == 1 && Rules.Yank(601, 4) > 0, "grip before pull");
        Check(Rules.SnatchBlend(860) == 1 && Rules.SnatchBlend(1460) == 1, "hold at full pull");
        Check(Rules.SnatchBlend(1605) == .5f && Rules.SnatchBlend(1750) == 0, "return to swim");
        Check(Rules.SnatchHeight(2, 1) > 2 && Rules.SnatchHeight(2, 1) < 2.2f, "low gunwale");
        Check(
            Rules.SnatchHeight(2, 2.1f) > 2.25f && Rules.SnatchHeight(2, 4) < 2.4f,
            "high rail and torso limit"
        );
        Check(
            Math.Abs(Rules.SnatchHeight(3, 3.1f) - Rules.SnatchHeight(2, 2.1f) - 1) < .001f,
            "ship heave"
        );
        Check(Rules.SnatchRise(0, 2) == 0 && Rules.SnatchRise(1, 2) == 2, "jump endpoints");
        Check(
            Rules.SnatchRise(.5f, 2) == 1.5f && Rules.SnatchRise(.5f, 1) == .75f,
            "clear rail before reaching"
        );
        Check(Rules.Duel(true, true, ActionId.Dive) == ActionId.Tail, "sweep after kiss");
        Check(Rules.Duel(true, true, ActionId.Tail) == ActionId.Dive, "grab after sweep");
        Check(Rules.Duel(false, true, ActionId.Tail) == ActionId.Tail, "grab disabled");
        Check(Rules.Duel(true, false, ActionId.Dive) == ActionId.Dive, "tail unavailable");
        Check(Rules.Duel(false, false, ActionId.Dive) == ActionId.Swim, "both cooling down");
        float depth = Rules.WaterDepth;
        for (int i = 0; i < 20; i++)
            depth = Rules.Follow(depth, 5, 12);
        Check(Math.Abs(depth - 5.55f) < .001f, "follow diver");
        Check(Rules.Follow(depth, 7, 5) == 4.75f, "bottom clearance");
        Check(Rules.Follow(depth, 0, 9) == Rules.WaterDepth, "surface");
        Check(!Rules.Dislodge(true, 450, 9) && Rules.Dislodge(true, 450, -13), "helm threshold");
        Check(!Rules.Dislodge(false, 450, 19) && Rules.Dislodge(false, 1400, -17), "hold fast");
        Check(
            !Rules.Dislodge(false, 1500, 14) && !Rules.Dislodge(true, 6000, 20),
            "weak and finished rolls"
        );
        Console.WriteLine(checks + " checks passed");
    }
}
