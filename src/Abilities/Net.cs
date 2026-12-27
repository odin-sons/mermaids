using UnityEngine;

namespace Siren
{
    internal sealed partial class Siren
    {
        static bool Blocked(Vector3 a, Vector3 b) =>
            Physics.Linecast(a, b, WaterHabitat.Obstacles, QueryTriggerInteraction.Ignore);

        internal bool ContactBlocked(Player player) =>
            Blocked(body.GetCenterPoint(), player.GetCenterPoint());

        Vector3 CastOrigin(Vector3 aim) =>
            transform.position
            + Vector3.up * 1.65f
            + Flat(aim - transform.position).normalized * .38f;

        // Sample the same parabola as the folded bundle. Include its width at low ceilings.
        static bool ArcBlocked(Vector3 from, Vector3 aim)
        {
            const float radius = .17f;
            if (Physics.CheckSphere(from, radius, WaterHabitat.Obstacles, QueryTriggerInteraction.Ignore))
                return true;
            var point = from;
            for (int i = 1; i <= 10; i++)
            {
                float t = i * .1f;
                var next = Vector3.Lerp(from, aim, t) + Vector3.up * Rules.NetLift(t);
                var step = next - point;
                if (
                    Physics.SphereCast(
                        point,
                        radius,
                        step.normalized,
                        out _,
                        step.magnitude,
                        WaterHabitat.Obstacles,
                        QueryTriggerInteraction.Ignore
                    )
                )
                    return true;
                point = next;
            }
            return false;
        }

        bool NetBlocked(ZDO z, Player p)
        {
            var aim = z.GetVec3(NetworkState.Aim, p.GetCenterPoint());
            return Blocked(transform.position + Vector3.up * 1.5f, p.GetCenterPoint())
                || Blocked(aim, p.GetCenterPoint())
                || ArcBlocked(z.GetVec3(NetworkState.Origin, CastOrigin(aim)), aim);
        }

        float nextSurvey;

        bool TryNet(ZDO z, Player p, float range, long now)
        {
            if (
                !Settings.Net.Value
                || now < z.GetLong(NetworkState.NetNext)
                || now < z.GetLong(NetworkState.Recover)
                || Time.time < nextSurvey
                || !WaterHabitat.CanPull(p)
                || !Rules.NetRange(range, WaterHabitat.Depth(p.transform.position), Submerged(p))
            )
                return false;
            nextSurvey = Time.time + .45f;
            if (!Route(p, out var end))
                return false;
            var origin = p.GetCenterPoint();
            if (ArcBlocked(CastOrigin(origin), origin))
                return false;
            z.Set(NetworkState.Target, p.GetZDOID());
            z.Set(NetworkState.Aim, origin);
            z.Set(NetworkState.Origin, CastOrigin(origin));
            z.Set(NetworkState.Tow, end);
            z.Set(NetworkState.Caught, false);
            z.Set(NetworkState.NetNext, now + 12500);
            z.Set(NetworkState.Hit, 0L);
            Begin(z, ActionId.Net);
            return true;
        }

        bool Route(Player p, out Vector3 end, bool bank = false, bool afloat = false)
        {
            end = p.transform.position;
            var start = p.transform.position;
            var origin = p.GetCenterPoint();
            if (Blocked(transform.position + Vector3.up * 1.5f, origin))
                return false;
            var axis = Flat(transform.position - start).normalized;
            float depth = WaterHabitat.Depth(start);
            if (bank && (depth < -.95f || WaterHabitat.Depth(transform.position) < -1.25f))
                return false;
            float best = bank ? float.NegativeInfinity : 0;
            for (int i = bank ? -9 : -3; i <= (bank ? 8 : 3); i++)
            {
                var direction = Quaternion.Euler(0, 20 * i, 0) * (bank ? Vector3.forward : axis);
                float previous = depth,
                    earlyGain = 0;
                for (int j = 1; j <= 9; j++)
                {
                    var point = start + direction * j;
                    float bottom = WaterHabitat.Depth(point);
                    if (
                        bottom
                            < (
                                afloat ? 1f
                                : bank && j <= 2 ? -.95f
                                : .1f
                            )
                        || bottom < previous - .3f
                        || bottom < depth - .12f
                    )
                        break;
                    previous = bottom;
                    if (j <= 3)
                        earlyGain += (bottom - depth) / 3;
                    if (
                        bank
                            ? bottom < .5f || bottom < depth + .25f && bottom <= Rules.DiveDepth
                            : j < 4 || bottom < depth + .65f
                    )
                        continue;
                    float score = bank
                        ? Rules.BankScore(bottom, j, earlyGain, Vector3.Dot(direction, axis))
                        : Mathf.Min(4, bottom) - (.32f * Mathf.Abs(i) + .03f * j);
                    if (score <= best)
                        continue;
                    if (Blocked(origin, origin + direction * (bank ? j + .85f : j)))
                        break;
                    best = score;
                    // Keep pulling through the sampled depth despite braking near the destination.
                    end = bank ? point + direction * .35f : point;
                    if (bank && bottom > Rules.DiveDepth)
                        break;
                }
            }
            return end != start;
        }

        static long TowDuration(ZDO data)
        {
            if (State(data) != ActionId.Haul)
                return Rules.NetEnd;
            return data.GetBool(NetworkState.BankHaul)
                ? Rules.TowLimit(
                    data.GetLong(NetworkState.BankDuration, Rules.HaulEnd),
                    data.GetLong(NetworkState.SwimTow, -1L)
                )
                : Rules.HaulEnd;
        }

        float nextChannelScan;

        long progressCast = -1,
            progressAge;
        float bestRemaining;

        bool ScanChannel(Player player, out Vector3 end)
        {
            nextChannelScan = Time.time + .4f;
            return Route(player, out end, true, true);
        }

        void ExtendShoreTow(ZDO z, long age, float remaining)
        {
            long deadline = TowDuration(z);
            long extended = Rules.ShoreDeadline(deadline, age, progressAge, remaining);
            if (extended <= deadline)
                return;
            z.Set(NetworkState.BankDuration, extended);
            z.Set(
                NetworkState.Dive,
                z.GetLong(NetworkState.Start) + extended + Delay(Settings.GrabDelay.Value)
            );
            if (Diagnostics.Enabled)
                Diagnostics.Write(
                    $"ShoreExtension ageMs={age} deadlineMs={extended} remainingM={remaining:F2}"
                );
        }

        bool Stalled(ZDO z, long age, float remaining)
        {
            long cast = z.GetLong(NetworkState.Start);
            if (progressCast != cast || remaining < bestRemaining - .15f)
            {
                progressCast = cast;
                bestRemaining = remaining;
                progressAge = age;
            }
            return Rules.BankStalled(age, progressAge);
        }

        Player watched;
        float lastProgress;

        bool Lure(ZDO z, Player p, float range, long now, Vector3 toward)
        {
            var v = Flat(p.GetVelocity());
            float approach = Vector3.Dot(v, -toward);
            if (watched != p || approach >= .35f)
            {
                watched = p;
                lastProgress = Time.time;
            }
            float stalled = Time.time - lastProgress;
            var pos = p.transform.position;
            bool shallow = WaterHabitat.Depth(pos) <= 3.15f;
            bool fleeing =
                approach < -.45f
                || v.magnitude > .45f
                    && WaterHabitat.Depth(pos + v.normalized * 2) < WaterHabitat.Depth(pos) - .35f;
            if (
                range >= 4
                && range <= Settings.SongRadius.Value
                && Settings.Song.Value
                && now >= z.GetLong(NetworkState.Song)
                && Rules.CombatSong(
                    approach,
                    fleeing,
                    v.magnitude,
                    stalled,
                    p.GetStaminaPercentage()
                )
                && now >= z.GetLong(NetworkState.Recover)
                && !Blocked(transform.position + Vector3.up * 1.6f, p.GetCenterPoint())
            )
            {
                z.Set(NetworkState.Hit, 0L);
                z.Set(NetworkState.Target, p.GetZDOID());
                z.Set(
                    NetworkState.Song,
                    now + Delay(Settings.SongDelay.Value * UnityEngine.Random.Range(.87f, 1.28f))
                );
                transform.rotation = Quaternion.LookRotation(toward);
                Plugin.Log.LogDebug(
                    $"Combat song fleeing={fleeing} stalledS={stalled:F1} stamina={p.GetStaminaPercentage():F2}"
                );
                Begin(z, ActionId.Song);
                return true;
            }
            if (!shallow)
                return false;
            if (
                Rules.LastResort(approach, fleeing, stalled, Escort(z, now, p))
                && TryNet(z, p, range, now)
            )
                return true;
            if (fleeing && Settings.Flank.Value && Intercept(p, range))
                return true;
            return false;
        }

        bool TryHaul(ZDO z, Player p, float range, long now, bool bank = false)
        {
            if (
                !Settings.Grab.Value
                || range > 1.45f
                || now < z.GetLong(NetworkState.Dive)
                || now < z.GetLong(NetworkState.Recover)
                || (!bank && WaterHabitat.Depth(p.transform.position) > 3.15f)
                || (bank && !OnBank(p))
                || !WaterHabitat.CanPull(p)
                || !bank
                    && (
                        Submerged(p) < .35f
                        || Vector3.Dot(
                            Flat(p.transform.forward).normalized,
                            Flat(transform.position - p.transform.position).normalized
                        ) > -.35f
                    )
                || !Route(p, out var end, bank)
            )
                return false;
            z.Set(NetworkState.BankHaul, bank);
            if (bank)
                z.Set(NetworkState.SwimTow, -1L);
            z.Set(NetworkState.Ambush, false);
            Plugin.Log.LogInfo($"Shallow grab fromBank={bank} range={range:F2}");
            z.Set(NetworkState.Target, p.GetZDOID());
            z.Set(NetworkState.Tow, end);
            z.Set(NetworkState.Hit, 0L);
            long duration = bank
                ? Rules.BankDuration(Flat(end - p.transform.position).magnitude)
                : Rules.HaulEnd;
            if (bank)
                z.Set(NetworkState.BankDuration, duration);
            z.Set(NetworkState.Dive, now + duration + Delay(Settings.GrabDelay.Value));
            Begin(z, ActionId.Haul);
            return true;
        }

        void Tow(ZDO z, long age)
        {
            bool haul = State(z) == ActionId.Haul;
            bool bank = haul && z.GetBool(NetworkState.BankHaul);
            var p = FindPlayer(z.GetZDOID(NetworkState.Target));
            long now = Plugin.Now;
            if (
                !haul
                && p
                && !z.GetBool(NetworkState.Caught)
                && age >= Rules.NetLaunch
                && NetBlocked(z, p)
            )
            {
                Plugin.Log.LogDebug($"Net flight obstructed ageMs={age}");
                Begin(z, ActionId.Swim);
                return;
            }
            if (!haul && p && p == Player.m_localPlayer && !z.GetBool(NetworkState.Caught))
                CheckNetGuard(p, z);
            var victimView = p ? p.GetComponent<ZNetView>() : null;
            if (!haul && victimView && victimView.IsValid() && Escaped(p, z))
            {
                if (!victimView.GetZDO().GetBool(NetworkState.NetGuard))
                {
                    Begin(z, ActionId.Swim);
                    return;
                }
                z.Set(NetworkState.Recover, now + Rules.StunDuration + 200);
                Begin(z, ActionId.Stunned);
                return;
            }
            if (
                !(haul ? Settings.Grab.Value : Settings.Net.Value)
                || !p
                || !SirenAI.MayTarget(z, p)
                || !WaterHabitat.CanPull(p)
                || Aboard(p)
                || p.IsAttached()
                || p.IsRiding()
                || Escaped(p, z)
                || Blocked(transform.position + Vector3.up * 1.5f, p.GetCenterPoint())
            )
            {
                Begin(z, ActionId.Swim);
                return;
            }
            var aim = z.GetVec3(NetworkState.Aim, p.GetCenterPoint());
            var offset = Flat(p.transform.position - transform.position);
            float range = offset.magnitude;
            var toward = range > .02f ? offset.normalized : transform.forward;
            body.SetLookDir(toward);
            if (
                !Rules.ValidTow(
                    range,
                    Flat(
                        z.GetVec3(NetworkState.Tow, p.transform.position) - p.transform.position
                    ).magnitude,
                    haul
                )
            )
            {
                Begin(z, ActionId.Swim);
                return;
            }
            if (!haul)
            {
                if (age < Rules.NetLaunch)
                {
                    if ((aim - p.GetCenterPoint()).sqrMagnitude > .01f)
                        z.Set(NetworkState.Aim, p.GetCenterPoint());
                    var from = CastOrigin(p.GetCenterPoint());
                    if ((from - z.GetVec3(NetworkState.Origin, Vector3.zero)).sqrMagnitude > .01f)
                        z.Set(NetworkState.Origin, from);
                }
                if (age < Rules.NetHit)
                    return;
                if (!z.GetBool(NetworkState.Caught))
                {
                    if (
                        !Rules.NetCatch(
                            Flat(aim - p.GetCenterPoint()).magnitude,
                            p.IsDodgeInvincible()
                        )
                    )
                    {
                        Begin(z, ActionId.Swim);
                        return;
                    }
                    // Allow the defender's perfect block to arrive before unfolding the mesh.
                    if (p != Player.m_localPlayer && age < Rules.NetHit + 150)
                        return;
                    if (Diagnostics.Enabled)
                        Diagnostics.Write(
                            $"Net caught actor={body.GetZDOID()} parried=false ageMs={age}"
                        );
                    Plugin.Log.LogDebug($"Net caught ageMs={age} distanceM={range:F2}");
                    z.Set(NetworkState.CaughtAt, now);
                    z.Set(NetworkState.Caught, true);
                    z.Set(NetworkState.NoTail, now + Rules.NetEnd);
                }
            }
            var end = z.GetVec3(NetworkState.Tow, p.transform.position);
            var delta = Flat(end - p.transform.position);
            float depth = WaterHabitat.Depth(p.transform.position);
            bool deep = depth > Rules.DiveDepth && Swimmer(p) && (!bank || p.IsSwimming());
            // Keep the original cast so accumulated resistance survives the change of grip.
            if (
                bank
                && !deep
                && p.IsSwimming()
                && age < TowDuration(z)
                && z.GetLong(NetworkState.SwimTow, -1L) < 0
                && Time.time >= nextChannelScan
                && ScanChannel(p, out var channel)
            )
            {
                z.Set(NetworkState.SwimTow, age);
                z.Set(NetworkState.Tow, channel);
                z.Set(
                    NetworkState.Dive,
                    now + TowDuration(z) - age + Delay(Settings.GrabDelay.Value)
                );
                delta = Flat(channel - p.transform.position);
                progressCast = -1;
                if (Diagnostics.Enabled)
                    Diagnostics.Write(
                        $"SwimTow actor={body.GetZDOID()} ageMs={age} routeM={delta.magnitude:F2} depthM={depth:F2}"
                    );
            }
            bool stalled = bank && !deep && Stalled(z, age, delta.magnitude);
            if (bank && !deep && !stalled && z.GetLong(NetworkState.SwimTow, -1L) < 0)
                ExtendShoreTow(z, age, delta.magnitude);
            if (!haul)
            {
                if (now - z.GetLong(NetworkState.CaughtAt) < Rules.NetTug - Rules.NetHit)
                    return;
                long cast = z.GetLong(NetworkState.Start);
                if (z.GetLong(NetworkState.TugCast) != cast && age < Rules.NetEnd)
                {
                    z.Set(NetworkState.TugVictim, p.GetZDOID());
                    z.Set(NetworkState.TugCast, cast);
                    z.Set(NetworkState.TugAt, now);
                }
            }
            if (
                deep
                && (!bank || age < TowDuration(z))
                && range <= Rules.Reach
                && Settings.Grab.Value
                && (haul || now >= z.GetLong(NetworkState.Dive))
            )
            {
                z.Set(NetworkState.Hit, 0L);
                Grab(z, p, toward);
                return;
            }
            if (
                age >= TowDuration(z)
                || stalled
                || !deep
                    && (
                        delta.magnitude < (bank ? .18f : .55f)
                        || Blocked(p.GetCenterPoint(), p.GetCenterPoint() + delta.normalized * 1.1f)
                        || WaterHabitat.Depth(p.transform.position + delta.normalized * .8f)
                            < Mathf.Max(bank ? -.95f : .1f, depth - .25f)
                    )
            )
            {
                if (bank && Diagnostics.Enabled)
                    Diagnostics.Write(
                        $"BankEnd stalled={stalled} swimming={p.IsSwimming()} ageMs={age} deadlineMs={TowDuration(z)} remainingM={delta.magnitude:F2} depthM={depth:F2}"
                    );
                z.Set(NetworkState.NoTail, now + 4200);
                if (deep && Settings.Grab.Value)
                {
                    if (haul)
                        z.Set(NetworkState.Dive, now);
                    z.Set(NetworkState.Finish, now + 3000);
                    z.Set(NetworkState.Hit, 0L);
                }
                else
                {
                    if (haul && !deep)
                    {
                        z.Set(NetworkState.PartDir, toward);
                        z.Set(NetworkState.Part, now);
                    }
                    z.Set(NetworkState.Retreat, now + 2400);
                }
                Begin(z, ActionId.Swim);
                return;
            }
            body.m_swimSpeed = Mathf.Max(Settings.Speed.Value, 3.35f);
            if (bank && !deep)
            {
                var axis = delta.normalized;
                var relative = -offset;
                var velocity = TowVelocity(z, relative, axis, age, delta.magnitude);
                body.SetMoveDir(
                    Vector3.ClampMagnitude(
                        velocity
                            / Mathf.Max(.1f, body.IsSwimming() ? body.m_swimSpeed : body.m_speed),
                        1
                    )
                );
                if (Diagnostics.Enabled && Time.time >= nextHaulTrace)
                {
                    nextHaulTrace = Time.time + .2f;
                    Diagnostics.Write(
                        $"Haul ageMs={age} leadM={Vector3.Dot(relative, axis):F2} rangeM={range:F2} remainingM={delta.magnitude:F2} depthM={depth:F2} speedMps={Vector3.Dot(p.GetVelocity(), axis):F2}"
                    );
                }
                return;
            }
            var step =
                deep ? offset
                : haul
                    ? (offset - Flat(p.transform.forward).normalized * .78f) * 1.25f
                        + delta.normalized * .87f
                : Flat(end - transform.position) + delta.normalized * .65f;
            if (bank || WaterHabitat.Depth(transform.position + step.normalized) > .9f)
                body.SetMoveDir(Vector3.ClampMagnitude(step, 1));
            else
                body.SetMoveDir(Vector3.zero);
        }

        float nextHaulTrace;

        // Circle around the legs instead of trying to pass through the player's collider.
        static Vector3 TowVelocity(
            ZDO data,
            Vector3 relative,
            Vector3 axis,
            long age,
            float remaining
        ) =>
            BankVelocity(
                relative,
                axis,
                age,
                remaining,
                data.GetLong(NetworkState.SwimTow, -1L) >= 0
            );

        static Vector3 BankVelocity(
            Vector3 relative,
            Vector3 axis,
            long age,
            float remaining,
            bool afloat
        )
        {
            float lead = Vector3.Dot(relative, axis);
            var side = relative - axis * lead;
            if (lead < .18f && relative.sqrMagnitude > .01f)
            {
                var radial = relative.normalized;
                var tangent = Vector3.Cross(Vector3.up, radial);
                if (Vector3.Dot(tangent, axis) < 0)
                    tangent = -tangent;
                return tangent * 2.6f + radial * Mathf.Clamp((.9f - relative.magnitude) * 5, -2, 2);
            }
            float pace = afloat
                ? Rules.SwimPace(lead, remaining)
                : Rules.BankPace(age, lead, remaining);
            return Vector3.ClampMagnitude(axis * (pace + (.9f - lead) * 5) - side * 5, 3.5f);
        }

        void DriveBankHaul(ZDO data)
        {
            long elapsed = Age(data);
            if (
                !View.IsOwner()
                || !Rules.ActiveWindow(elapsed, TowDuration(data))
                || !Settings.Grab.Value
                || !body
                || body.IsDead()
            )
                return;
            var target = FindPlayer(data.GetZDOID(NetworkState.Target));
            if (
                !target
                || target.IsDead()
                || !SirenAI.MayTarget(data, target)
                || !WaterHabitat.CanPull(target)
                || Escaped(target, data)
                || Aboard(target)
                || target.IsAttached()
                || target.IsRiding()
            )
                return;
            var relative = Flat(transform.position - target.transform.position);
            var delta = Flat(
                data.GetVec3(NetworkState.Tow, target.transform.position)
                    - target.transform.position
            );
            if (
                !Rules.ValidTow(relative.magnitude, delta.magnitude, true)
                || delta.magnitude < .18f
                || target.IsSwimming()
                    && WaterHabitat.Depth(target.transform.position) > Rules.DiveDepth
            )
                return;
            var rb = body.GetComponent<Rigidbody>();
            if (!rb || rb.isKinematic)
                return;
            var desired = TowVelocity(data, relative, delta.normalized, elapsed, delta.magnitude);
            if (Blocked(body.GetCenterPoint(), body.GetCenterPoint() + desired.normalized * .45f))
                return;
            float step = Time.fixedDeltaTime;
            var predicted = Flat(
                rb.linearVelocity + rb.GetAccumulatedForce(step) * (step / rb.mass)
            );
            rb.AddForce(
                Vector3.ClampMagnitude(desired - predicted, 22f * step),
                ForceMode.VelocityChange
            );
        }

        long staggeredCast = -1;
        Player tugSubject;
        float tugStart;
        bool tugSwimming,
            tugAlready;

        // A dive may begin on the same tick as the tug. Keep its event across that transition.
        void ReceiveTug(ZDO data)
        {
            var p = Player.m_localPlayer;
            if (tugSubject && p == tugSubject)
            {
                float elapsedMs = (Time.unscaledTime - tugStart) * 1000;
                bool active = p.IsStaggering();
                if (active || elapsedMs >= 850)
                {
                    Plugin.Log.Log(
                        active ? BepInEx.Logging.LogLevel.Info : BepInEx.Logging.LogLevel.Warning,
                        $"Net tug cast={staggeredCast} swimming={tugSwimming} alreadyStaggering={tugAlready} staggerTag={active} checkMs={elapsedMs:F0}"
                    );
                    tugSubject = null;
                }
            }
            if (!p || !Settings.Net.Value || !data.GetBool(NetworkState.Caught))
                return;
            long cast = data.GetLong(NetworkState.TugCast);
            long tug = data.GetLong(NetworkState.TugAt);
            long now = Plugin.Now;
            if (
                !Rules.ValidTug(cast, tug, now)
                || Flat(p.transform.position - transform.position).sqrMagnitude > 16 * 16
            )
                return;
            long elapsed = now - tug;
            if (
                !Rules.NetStagger(elapsed, cast, staggeredCast)
                || data.GetZDOID(NetworkState.TugVictim) != p.GetZDOID()
            )
                return;
            staggeredCast = cast;
            var view = p.GetComponent<ZNetView>();
            if (
                !Eligible(p)
                || !SirenAI.MayTarget(data, p)
                || p.IsAttached()
                || p.IsRiding()
                || Aboard(p)
                || Blocked(transform.position + Vector3.up * 1.5f, p.GetCenterPoint())
                || !view
                || !view.IsValid()
            )
                return;
            var mine = view.GetZDO();
            if (
                mine.GetLong(NetworkState.Escape) == cast
                && mine.GetZDOID(NetworkState.EscapedFrom) == body.GetZDOID()
            )
                return;
            tugSubject = p;
            tugStart = Time.unscaledTime;
            tugSwimming = p.IsSwimming();
            tugAlready = p.IsStaggering();
            p.Stagger(Vector3.zero);
        }

        internal bool NetPull(Player p, ZDO data, out Vector3 pull)
        {
            pull = Vector3.zero;
            bool haul = State(data) == ActionId.Haul;
            if (
                (
                    haul
                        ? !Settings.Grab.Value
                        : !Settings.Net.Value || !data.GetBool(NetworkState.Caught)
                )
                || data.GetZDOID(NetworkState.Target) != p.GetZDOID()
                || Aboard(p)
                || p.IsAttached()
                || p.IsRiding()
                || Escaped(p, data)
            )
                return false;
            var delta = Flat(
                data.GetVec3(NetworkState.Tow, p.transform.position) - p.transform.position
            );
            var relative = Flat(transform.position - p.transform.position);
            if (!Rules.ValidTow(relative.magnitude, delta.magnitude, haul))
                return false;
            long age = Age(data);
            if (!Rules.ActiveWindow(age, TowDuration(data)))
                return false;
            if (Blocked(transform.position + Vector3.up * 1.5f, p.GetCenterPoint()))
                return false;
            if (!haul)
            {
                long caught = data.GetLong(NetworkState.CaughtAt);
                if (caught < data.GetLong(NetworkState.Start) || caught > Plugin.Now)
                    return false;
                age = Rules.NetHit + Plugin.Now - caught;
            }

            if (
                WaterHabitat.Depth(p.transform.position) > Rules.DiveDepth
                && Swimmer(p)
                && (!haul || !data.GetBool(NetworkState.BankHaul) || p.IsSwimming())
            )
                delta = Flat(transform.position - p.transform.position);
            float speed = haul
                ? Mathf.Min(2.85f, delta.magnitude * 2) * Rules.Smooth(age / 250f)
                : Rules.TowSpeed(age, delta.magnitude);
            if (haul && data.GetBool(NetworkState.BankHaul))
            {
                float lead = Vector3.Dot(relative, delta.normalized);
                speed =
                    data.GetLong(NetworkState.SwimTow, -1L) >= 0
                        ? Rules.SwimPace(lead, delta.magnitude)
                        : Rules.BankPace(age, lead, delta.magnitude);
            }
            if (
                !(speed > 0)
                || delta.magnitude > 13
                || Blocked(p.GetCenterPoint(), p.GetCenterPoint() + delta.normalized * .85f)
            )
                return false;
            pull = delta.normalized * speed;
            return true;
        }
    }
}
