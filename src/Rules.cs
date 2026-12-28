using System;

namespace Siren
{
    // Numeric values are shared by network state and animation data. Append new IDs.
    internal enum ActionId
    {
        Swim = 0,
        Dive = 1,
        Death = 2,
        Song = 3,
        Rock = 4,
        Tail = 5,
        Wail = 6,
        Wait = 7,
        Snatch = 8,
        RailSong = 9,
        Stunned = 10,
        Stranded = 11,
        Net = 12,
        Haul = 13,
        Swipe = 14,
        Evade = 15,
    }

    internal static class Rules
    {
        internal static bool CanHunt(bool passive, bool provoked) => !passive || provoked;

        internal static bool CanJoin(string local, string remote) =>
            !string.IsNullOrEmpty(local) && string.Equals(local, remote, StringComparison.Ordinal);

        internal static bool LogAllowed(bool enabled, int threshold, int level) =>
            enabled && level > 0 && level <= threshold;

        internal static string SingleLine(string text) =>
            text.Replace("\r\n", " | ")
                .Replace("\r", " | ")
                .Replace("\n", " | ")
                .Replace('\u0085', ' ')
                .Replace('\u2028', ' ')
                .Replace('\u2029', ' ');

        internal const long RushTime = 3500,
            RushRest = 3200;

        internal static float PursuitSpeed(float normal, float boat, bool holding) =>
            Math.Max(normal, Math.Min(5.8f, boat + (holding ? .85f : 2.5f)));

        internal static float ArrivalWeight(float gap, float speed, float limit)
        {
            float stopping = limit > 0 ? Math.Min(4, speed * speed / (2 * limit)) : 0;
            return Smooth((.35f + stopping + 1.2f - gap) / 1.2f);
        }

        internal static float HullDrag(float speed, float limit) => Math.Min(limit, speed * 1.6f);

        internal static float RowBrake(float dot, float speed, float limit, float strength) =>
            Math.Min(0, dot) * Math.Min(Math.Max(0, speed) * .2f, limit) * strength;

        internal const long NetLaunch = 600,
            NetHit = 1100,
            NetTug = NetHit + 800,
            NetEnd = 4500,
            HaulEnd = 3000,
            BankLimit = 6000;

        internal const float DiveDepth = 3.15f;

        // Measured progress is about one metre per second, including recovery between strokes.
        internal static long BankDuration(float distance) =>
            Math.Min(BankLimit, Math.Max(HaulEnd, (long)Math.Ceiling(distance * 1000) + 600));

        internal const long SwimTowLimit = 4000;

        internal const long TowBudget = BankLimit + SwimTowLimit;

        // Borrow time from the swimming phase only while closing on the waypoint.
        internal static long ShoreDeadline(
            long deadline,
            long age,
            long lastAdvance,
            float remaining
        )
        {
            if (
                deadline >= TowBudget
                || age >= deadline
                || deadline - age > 850
                || age - lastAdvance > 750
                || remaining <= .18f
            )
                return deadline;
            long estimate = age + (long)Math.Ceiling(remaining * 1100) + 650;
            return estimate <= deadline
                ? deadline
                : Math.Min(TowBudget, Math.Max(deadline + 750, estimate));
        }

        internal static long TowLimit(long bank, long swimStart)
        {
            long limit = Math.Min(TowBudget, Math.Max(HaulEnd, bank));
            return swimStart >= 0 && swimStart < limit
                ? Math.Min(TowBudget, swimStart + SwimTowLimit)
                : limit;
        }

        internal static float SwimPace(float lead, float remaining) =>
            Math.Min(remaining * 2, 2.5f * Smooth((lead - .12f) / .62f));

        internal static float BankScore(float depth, int metres, float earlyGain, float alignment)
        {
            // Prefer the nearest dive site. On shallow shelves prefer depth over extra travel.
            float tie = .25f * Math.Min(2f, earlyGain) + .1f * alignment;
            return depth > DiveDepth ? 20 - metres + tie : depth - .025f * metres + tie;
        }

        internal static bool BankStalled(long age, long lastAdvance) => age - lastAdvance >= 1250;

        internal static float BankBlend(bool swimming, float previous, float dt) =>
            swimming ? Math.Min(1, previous + dt / .3f) : 0;

        // Use positive bounds so invalid network coordinates cannot propagate into physics.
        internal static bool ValidTow(float range, float remaining, bool haul) =>
            range >= 0 && range <= (haul ? 2.3f : 15f) && remaining >= 0 && remaining <= 13f;

        internal static bool NetRange(float range, float depth, float immersion) =>
            range >= 3 && range <= 10 && depth > .1f && depth <= 3.15f && immersion > .08f;

        internal static float NetLift(float flight) => 5 * flight * (1 - flight);

        internal static bool NetCatch(float miss, bool dodge) => !dodge && miss <= 1.35f;

        internal static bool GuardContact(long age, bool caught) =>
            !caught && age >= NetHit && age <= NetHit + 140;

        internal static bool CutsNet(
            float slash,
            float pierce,
            float chop,
            float pickaxe,
            float lightning
        ) => slash > 0 || pierce > 0 || chop > 0 || pickaxe > 0 || lightning > 0;

        internal const int SongDurationMs = 4000;

        internal static bool RemembersAttacker(long elapsed, bool sensed) =>
            sensed || ActiveWindow(elapsed, 30000);

        internal static bool ActiveWindow(long elapsed, long duration) =>
            elapsed >= 0 && elapsed < duration;

        internal static bool ValidTug(long cast, long tug, long now) =>
            cast > 0 && tug >= cast && tug - cast < NetEnd && ActiveWindow(now - tug, 600);

        internal static bool CanRespond(int index, int handled, bool owner) =>
            owner && index >= 0 && index < 12 && (handled & (1 << index)) == 0;

        internal static bool NetStagger(long elapsed, long start, long previous) =>
            elapsed >= 0 && elapsed < 600 && start > 0 && start != previous;

        internal static bool LastResort(float approach, bool escaping, float stalled, bool busy) =>
            approach < .35f && (escaping || stalled >= (busy ? 1.4f : 3.5f));

        internal static float TowSpeed(long age, float remaining)
        {
            if (age < NetTug || age >= NetEnd)
                return 0;
            float jerk = 1.6f * Smooth((age - NetTug) / 120f) * Smooth((NetTug + 440 - age) / 300f);
            return Math.Min(3.2f + jerk, Math.Max(0, remaining) * 2)
                * Smooth((age - NetTug) / 180f)
                * Smooth((NetEnd - age) / 360f);
        }

        // One clock drives the tail, the owner and the victim, even on different peers.
        internal static float BankStroke(float seconds)
        {
            float phase = seconds % .75f;
            return Smooth((phase - .16f) / .19f) * Smooth((.75f - phase) / .40f);
        }

        internal static float BankPace(long age, float lead, float remaining)
        {
            if (age <= 0 || age >= TowBudget || remaining <= 0)
                return 0;
            float grip = Smooth((lead - .12f) / .62f);
            float speed = .32f + 2.53f * BankStroke(age * .001f);
            return Math.Min(remaining * 2, speed * grip) * Smooth(age / 240f);
        }

        internal static bool CombatSong(
            float approach,
            bool escaping,
            float speed,
            float stalled,
            float stamina
        ) => approach < .35f && (escaping || speed < .38f && stalled > .45f + 1.35f * stamina);

        internal static ActionId Counter(float range, float vertical, float roll) =>
            roll < .22f ? ActionId.Evade
            : range <= 1.55f && vertical < .85f && roll < .66f ? ActionId.Swipe
            : ActionId.Tail;

        // Both the physics owner and the rig use the same irregular kick clock.
        internal static long BeachClock(long age, long seed)
        {
            long cycle = age / 2900,
                ms = age % 2900;
            long split = 1260 + (seed + cycle * 173) % 360;
            return cycle * 3800
                + (ms < split ? ms * 1600 / split : 1600 + (ms - split) * 2200 / (2900 - split));
        }

        internal static int Kick(long age)
        {
            long phase = age % 3800;
            return phase >= 1750 && phase < 2050 ? 2
                : phase >= 160 && phase < 520 ? 1
                : 0;
        }

        internal static bool ShoreProgress(float before, float after, float depthGain) =>
            before - after >= .12f || depthGain >= .08f && after <= before + .03f;

        internal static float ReturnScore(float depth, int distance, float firstGain, float heading)
        {
            // A swimmable channel beats a nearby puddle. Keep a heading across flat sand.
            float progress = Math.Max(-1, Math.Min(1, firstGain));
            return (
                    depth >= WaterDepth + .2f
                        ? 12 - distance * .35f
                        : Math.Min(WaterDepth, depth) - .025f * distance
                )
                + .75f * progress
                + .45f * heading;
        }

        internal static bool LeechName(string name) =>
            name == "Leech"
            || name == "Leech(Clone)"
            || name.StartsWith("Leech_", StringComparison.Ordinal);

        internal static bool Stranded(bool previous, bool ground, bool deck, float submerged) =>
            ground
            && submerged
                < (
                    deck ? 1.1f
                    : previous ? WaterDepth
                    : .72f
                );

        internal static float Flop(float t)
        {
            float phase = t % 3.8f;
            return Smooth((phase + .08f) / .22f) * Smooth((1.17f - phase) / .48f)
                + .6f * Smooth((phase - 1.6f) / .18f) * Smooth((2.32f - phase) / .35f);
        }

        internal static float LureDip(float t) =>
            Smooth((t - 3.1f) / .48f) * Smooth((4.8f - t) / .55f);

        internal static float Beckon(float t) =>
            Smooth((t - .35f) / .55f) * Smooth((2.8f - t) / .55f);

        internal static float SwipeWind(float t) => Smooth(t / .24f) * Smooth((.72f - t) / .24f);

        internal static float SwipeCross(float t) => Smooth((t - .24f) / .26f);

        internal static float SwipeArc(float t)
        {
            float u = SwipeCross(t);
            return 4 * u * (1 - u);
        }

        internal static float Feint(long now)
        {
            long phase = now % 4900;
            return Smooth(phase / 580f) * Smooth((1950 - phase) / 520f);
        }

        internal static long EscortTime(float cooldown) => Math.Min(8500, (long)(cooldown * 600));

        internal static int Reinforcements(
            bool enabled,
            int nearby,
            int limit,
            float radius,
            int requested = 3
        ) => enabled && nearby == 0 && radius >= 10 ? Math.Min(requested, limit) : 0;

        internal static bool OffensiveRange(
            bool enabled,
            bool swimming,
            float distance,
            float radius
        ) => enabled && swimming && distance <= Math.Min(16, radius);

        internal static bool RailLost(float gap, long outside) =>
            gap > 1.4f || gap > .88f && outside >= 500;

        internal static float LaunchSpeed(float railHeight, float gravity) =>
            (float)
                Math.Sqrt(2 * Math.Abs(gravity) * (Math.Min(1.6f, Math.Max(0, railHeight)) + .27f));

        // The animated fluke reaches about 1.4 m from the root, plus the swimmer's body radius.
        internal const float DefaultTailRadius = 1.85f;

        internal static bool TailContact(
            float distance,
            float range,
            float alignment,
            float height
        ) => distance <= range && alignment >= .64f && Math.Abs(height) <= 1.05f;

        internal static float ContactWeight(float seconds) =>
            Smooth(seconds / .24f) * Smooth((Release * .001f - seconds) / .30f);

        internal static float KissLean(float seconds) =>
            Smooth((seconds - 1.8f) / .60f) * Smooth((2.9f - seconds) / .20f);

        internal const int SnatchDuration = 1750;
        internal const int TailImpact = 740;
        internal const int StunDuration = 1600;

        internal static float ResistanceTime(float configured) =>
            configured > 2.15f ? Math.Min(2.15f, configured * .6f) : configured;

        // A larger vanilla impulse lasts longer as Valheim dissipates push force each tick.
        internal static float TailPush(float configured) => configured * 3f;

        internal static float Surge(float force, float elapsed) =>
            Math.Min(8, force * .5f) * Smooth((.46f - elapsed) / .35f);

        internal const int SnatchContact = 600;
        internal const int SnatchRelease = 290;

        internal static float SnatchBlend(float age) =>
            Smooth((age - 180) / (SnatchContact - 180))
            * Smooth((SnatchDuration - age) / SnatchRelease);

        internal static float SnatchHeight(float center, float rail) =>
            Math.Min(center + .38f, Math.Max(center + .14f, rail + .18f));

        // Rise before leaning over the gunwale and clear it again on the way back.
        internal static float SnatchRise(float jump, float height) =>
            jump * height + jump * (1 - jump) * Math.Max(.6f, height);

        internal static float Yank(long age, float speed) =>
            speed
            * Smooth((age - SnatchContact) / 260f)
            * Smooth((SnatchDuration - age) / SnatchRelease);

        internal static bool Exposed(bool secured, float reach) => !secured && reach <= 2.15f;

        // Depth is measured from the local water surface, independent of the mod's swim setpoint.
        internal static float TowVertical(float depth, float goal) =>
            Math.Max(-2.2f, Math.Min(.85f, (depth - goal) * 1.7f));

        internal static float Follow(float current, float target, float bottom) =>
            Math.Max(WaterDepth, Math.Min(Math.Min(target + .55f, bottom - .25f), current + .31f));

        internal static ActionId Duel(bool grab, bool sweep, ActionId previous)
        {
            if (sweep && (!grab || previous == ActionId.Dive))
                return ActionId.Tail;
            return grab ? ActionId.Dive : ActionId.Swim;
        }

        internal const int RockDuration = 6000;

        // Use the vanilla longship as the upper limit for mass and beam.
        internal const float MaxRockMass = 2000f;
        internal const float MaxRockBeam = 8f;
        internal const float MaxGripHeight = 1.15f;

        internal static bool CanRock(float mass, float beam) =>
            mass > 0 && mass <= MaxRockMass && beam > 0 && beam <= MaxRockBeam;

        internal static bool ReachableGrip(float height) => height >= 0 && height <= MaxGripHeight;

        // Allow a rounded lip, but never follow a sloped collider into the deck.
        internal static bool OnOuterRail(float inset) => inset >= 0 && inset <= .1f;

        // The tall posts at either end do not provide a usable grip.
        internal static float RailLimit(float length) => length * .25f;

        internal static float ApproachSide(float x, float previous) =>
            Math.Abs(x) < .35f && previous != 0 ? previous
            : x < 0 ? -1
            : 1;

        // Clip only motion into the hull. A receding rail must not stop a swimmer
        // following it, and an approaching rail must not launch her at ship speed.
        internal static float BrakeIntoHull(float normalSpeed, float hullSpeed) =>
            Math.Max(0, Math.Min(0, hullSpeed) - normalSpeed);

        internal static float GuardBeam(float width, float radius) => width * .34f + radius;

        // A floating hull needs a horizontal escape even when the swimmer's head
        // has already cleared the planks. Preserve a clear route around either end.
        internal static bool HullExit(
            float x,
            float z,
            float halfBeam,
            float halfLength,
            float side,
            out float dx,
            out float dz
        )
        {
            dx = dz = 0;
            float across = halfBeam - Math.Abs(x);
            float along = halfLength - Math.Abs(z);
            if (across <= 0 || along <= 0)
                return false;
            if (along < across)
            {
                dz = (z < 0 ? -1 : 1) * along;
                // Shear off a moving bow instead of being pushed along its centreline.
                dx = (Math.Abs(x) < .01f ? side : Math.Sign(x)) * Math.Min(across, along * .7f);
            }
            else
                dx = (Math.Abs(x) < .01f ? side : Math.Sign(x)) * halfBeam - x;
            return true;
        }

        // Follow one edge of the rectangle at a time. Re-evaluate the closest
        // edge as the boat moves instead of pursuing an old corner through the deck.
        internal static void PatrolPoint(
            float x,
            float z,
            float width,
            float length,
            int turn,
            out float tx,
            out float tz
        )
        {
            float a = width * .5f + .74f,
                b = length * .5f + .85f;
            int sx = x < 0 ? -1 : 1,
                sz = z < 0 ? -1 : 1;
            bool along = Math.Abs(x) - a >= Math.Abs(z) - b;
            if (Math.Abs(z) < length * .5f + .34f)
                along = true;
            else if (Math.Abs(x) < width * .5f + .34f)
                along = false;
            if (Math.Abs(x) >= a - .36f && Math.Abs(z) >= b - .36f)
                along = sx * sz != turn;
            tx = along ? sx * a : -sz * turn * a;
            tz = along ? sx * turn * b : sz * b;
        }

        internal static bool RoundEnd(
            float x,
            float z,
            float width,
            float length,
            float side,
            out float nextX,
            out float nextZ
        )
        {
            nextX = side * (width * .5f + .25f);
            nextZ = z;
            if (Math.Abs(z) <= RailLimit(length) + .18f)
                return false;
            // Clear the stem laterally before turning parallel to the planks.
            if (x * side >= width * .5f)
                nextZ = Math.Sign(z) * RailLimit(length);
            return true;
        }

        internal static bool HullRelativePose(ActionId id) =>
            id == ActionId.RailSong || id == ActionId.Rock || id == ActionId.Snatch;

        const float WadingDepth = .8f;

        internal static bool BankHeight(float height) => height >= -WadingDepth && height <= 1.25f;

        internal static bool Shallow(float depth) => depth >= 1 && depth <= 2;

        internal static bool Dislodge(bool helm, long age, float roll) =>
            age >= 350
            && age < RockDuration
            && Math.Abs(roll) >= (helm ? 12 : 16)
            && (helm || age >= 1000);

        internal static float Slide(float slope, float speed) =>
            -Math.Sign(slope) * speed * Smooth((Math.Abs(slope) - .208f) / .134f);

        // A pull and a push share a two-second cycle with the grip animation and sound.
        internal static float RockSwing(float seconds)
        {
            float strength = .22f + .78f * Smooth(seconds / 4.4f);
            return strength * (float)Math.Sin(seconds * Math.PI);
        }

        internal static float RollTorque(
            long age, float angle, float speed, float limit, float side,
            float inverseInertia, float lever
        )
        {
            if (age < 0 || age >= RockDuration || !(inverseInertia > 0) || !(lever > 0))
                return 0;

            float target = side * limit * RockSwing(age * .001f);
            // Roll is in degrees, angular velocity in radians per second.
            float drive = (target - angle) * .82f - speed * 8.5f;
            if (Math.Abs(angle) >= limit && drive * angle > 0)
                return 0;

            // Limit both hand force and acceleration on light hulls. Blend out the
            // grip without resetting the ship's angular velocity on release.
            const float maxForce = 4000f;
            float grip = Smooth(age / 450f) * Smooth((RockDuration - age) / 550f);
            float maxTorque = Math.Min(maxForce * lever, 16f / inverseInertia);
            float torque = drive / (inverseInertia + 1f / (2000f * lever));
            return grip * Math.Max(-maxTorque, Math.Min(maxTorque, torque));
        }

        internal const float Reach = 2.15f;
        internal const float Radius = 18f;
        internal const float WaterDepth = 1.36f;
        internal const float GripDepth = 3.55f;
        internal const long Bite = 2400;
        internal const long Release = 3000;

        internal const long CircleTime = 1600,
            FlankTime = 8200;

        internal static bool Face(long age) => age >= 240 && age < Release;

        internal static bool Cry(bool dive, bool spent, long age, bool interrupted) =>
            dive && !spent && age >= 0 && age < Release && interrupted;

        internal const int CryDurationMs = 1250;

        internal static int RockCycle(float age) =>
            age >= 0 && age < RockDuration / 1000f ? (int)(age / 2) : -1;

        internal static bool Fresh(long stamp, long last, long now) =>
            stamp > last && stamp > 0 && now >= stamp && now - stamp < 900;

        internal static bool Behind(float dot) => dot <= -.55f;

        internal static bool Maneuver(long elapsed, float range, long duration = FlankTime) =>
            elapsed >= 0 && elapsed < duration && range <= 14f;

        internal static bool Approach(long elapsed, float dot, float range) =>
            elapsed >= CircleTime && (Behind(dot) || range > 5f);

        internal const float SpawnDepth = 2f;
        internal const float PassageDepth = 1.6f;
        internal const float ExitDepth = 3.25f;
        internal const int ExitDistance = 36;

        internal const float MaxSpawnDepth = 12f;
        internal const int ShoreRadius = 48;

        // Longship Upgrades also uses Ladder for climbing storage boxes on deck.
        internal static bool BoardingLadder(string name, float useDistance, float distanceSquared) =>
            name != "$lu_box_name" && useDistance > 0 && distanceSquared <= ShoreRadius * ShoreRadius;

        // Sample actual terrain regardless of the biome ID or who supplied the spawn rule.
        internal static bool CoastalHabitat(float x, float z, Func<float, float, float> depth) =>
            depth(x, z) <= MaxSpawnDepth
            && HasExit(x, z, depth)
            && HasShallows(x, z, depth, requireShore: true);

        // Keep the same circular grid for every query, checking the closest footholds first.
        static readonly (int x, int z)[] ShoreSamples = BuildShoreSamples();

        static (int x, int z)[] BuildShoreSamples()
        {
            const int step = 2;
            var samples = new System.Collections.Generic.List<(int x, int z)>();
            for (int x = -ShoreRadius; x <= ShoreRadius; x += step)
                for (int z = -ShoreRadius; z <= ShoreRadius; z += step)
                    if (x * x + z * z <= ShoreRadius * ShoreRadius)
                        samples.Add((x, z));
            samples.Sort((a, b) => (a.x * a.x + a.z * a.z).CompareTo(b.x * b.x + b.z * b.z));
            return samples.ToArray();
        }

        // A bend or an obstacle between samples does not rule out a place to rest.
        internal static bool HasShallows(
            float x, float z, Func<float, float, float> depth, bool requireShore = false
        )
        {
            bool shore = !requireShore, shallows = false;
            foreach (var offset in ShoreSamples)
            {
                float sample = depth(x + offset.x, z + offset.z);
                // Level terrain may interpolate a few micrometres above the waterline.
                if (Math.Abs(sample) < .0001f)
                    sample = 0;
                shore |= sample < 0;
                shallows |= sample >= 0 && sample <= WadingDepth;
                if (shore && shallows)
                    return true;
            }
            return false;
        }

        // A straight, two-metre-wide corridor suits the local steering used by Sirens.
        internal static bool HasExit(float x, float z, Func<float, float, float> depth)
        {
            bool Clear(float u, float v) =>
                depth(u + 1, v) >= PassageDepth && depth(u - 1, v) >= PassageDepth
                && depth(u, v + 1) >= PassageDepth && depth(u, v - 1) >= PassageDepth;

            if (!(depth(x, z) >= SpawnDepth) || !Clear(x, z))
                return false;
            for (int i = 0; i < 12; i++)
            {
                float dx = (float)Math.Sin(i * Math.PI / 6);
                float dz = (float)Math.Cos(i * Math.PI / 6);
                if (!(depth(x + dx * ExitDistance, z + dz * ExitDistance) >= ExitDepth))
                    continue;
                for (int step = 1; step <= ExitDistance; step++)
                {
                    float u = x + dx * step, v = z + dz * step;
                    if (!(depth(u, v) >= PassageDepth) || !Clear(u, v))
                        break;
                    if (step == ExitDistance)
                        return true;
                }
            }
            return false;
        }

        internal static ActionId Choose(
            float distance,
            bool afloat,
            long now,
            long song,
            long dive,
            float radius = Radius
        )
        {
            if (afloat && distance <= Reach && now >= dive)
                return ActionId.Dive;
            if (distance <= radius && (!afloat || distance > Reach) && now >= song)
                return ActionId.Song;
            return ActionId.Swim;
        }

        internal static bool CanKiss(
            long age,
            bool spent,
            float distance,
            float targetDepth,
            float monsterDepth
        ) =>
            !spent
            && age >= Bite
            && age <= Bite + 300
            && distance <= 1.75f
            && targetDepth >= 2.2f
            && monsterDepth >= 2.2f
            && Math.Abs(targetDepth - monsterDepth) < 1.55f;

        internal static float InputTime(
            float held,
            bool resisting,
            float dt,
            float duration = 1.8f
        ) => resisting ? Math.Min(duration, held + dt) : 0;

        internal static float Smooth(float value)
        {
            value = Math.Max(0, Math.Min(1, value));
            return value * value * (3 - 2 * value);
        }

        internal static float Song(
            long age,
            float distance,
            float height,
            float radius = Radius,
            float pull = 3.9f
        )
        {
            if (distance > radius || Math.Abs(height) > 6)
                return 0;
            return Math.Min(pull, Math.Max(0, (distance - 1.1f) * 2))
                * Smooth((age - 250) / 1750f)
                * Smooth((SongDurationMs - age) / 650f);
        }
    }
}
