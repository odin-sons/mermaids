using UnityEngine;

namespace Siren
{
    internal static class Diagnostics
    {
        internal static bool Enabled =>
            Settings.Diagnostics?.Value == true
            && Settings.Logging.Value
            && Settings.Verbosity.Value >= Settings.Threshold.Info;

        internal static void Write(string message) =>
            Plugin.Log.LogInfo(
                $"Trace {System.DateTime.Now:HH:mm:ss.fff} frame={Time.frameCount} {message}"
            );

        static bool sampled,
            fog,
            swimming,
            submerged;
        static Color color;
        static float density,
            next;

        internal static void BeforeRender(Camera camera)
        {
            if (!Enabled || !Player.m_localPlayer || !ZoneSystem.instance || !ZNet.instance)
            {
                sampled = false;
                return;
            }
            if (camera != Utils.GetMainCamera())
                return;
            var p = Player.m_localPlayer;
            var pos = camera.transform.position;
            float water = Floating.GetLiquidLevel(pos, 1f, LiquidType.Water);
            bool valid = water > -10000f;
            bool under = valid && pos.y < water;
            bool swim = p.IsSwimming();
            var tint = RenderSettings.fogColor;
            float amount = RenderSettings.fogDensity;
            bool active = RenderSettings.fog;
            var change = tint - color;
            bool changed =
                !sampled
                || under != submerged
                || swim != swimming
                || active != fog
                || Mathf.Abs(amount - density) >= .002f
                || Mathf.Abs(change.r) + Mathf.Abs(change.g) + Mathf.Abs(change.b) >= .06f;
            if (!changed && Time.unscaledTime < next)
                return;
            sampled = true;
            color = tint;
            density = amount;
            fog = active;
            swimming = swim;
            submerged = under;
            next = Time.unscaledTime + 1;
            var env = EnvMan.instance ? EnvMan.instance.GetCurrentEnvironment()?.m_name : null;
            Write(
                $"View changed={changed} cameraY={pos.y:F3} waterY={(valid ? water : float.NaN):F3} aboveM={(valid ? pos.y - water : float.NaN):F3} under={under} swimming={swim} playerDepthM={Siren.Submerged(p):F2} fog={fog} mode={RenderSettings.fogMode} density={amount:F5} rgb={tint.r:F3},{tint.g:F3},{tint.b:F3} env={env} sirens={Siren.Active.Count}"
            );
        }
    }

    internal sealed partial class Siren
    {
        long tracedStart = -1;
        ActionId tracedAction;
        ZDOID tracedActor;
        long nextPull;
        System.Collections.Generic.Dictionary<ZDOID, (string Reason, float Time)> refusals;

        void TraceAction(ZDO data)
        {
            if (!Diagnostics.Enabled)
            {
                tracedStart = -1;
                return;
            }
            var action = State(data);
            long start = data.GetLong(NetworkState.Start);
            if (tracedStart == start && tracedAction == action)
                return;
            tracedActor = data.m_uid;
            if (tracedStart >= 0)
                Diagnostics.Write(
                    $"End actor={tracedActor} action={tracedAction} start={tracedStart} durationMs={(tracedStart > 0 && start >= tracedStart ? start - tracedStart : -1)}"
                );
            tracedStart = start;
            tracedAction = action;
            nextPull = 0;
            refusals?.Clear();
            Diagnostics.Write(
                $"Begin actor={tracedActor} action={action} start={start} ageMs={(start > 0 ? Age(data) : -1)}"
            );
        }

        bool RejectSnatch(string reason, Player p = null)
        {
            if (Diagnostics.Enabled)
            {
                var id = p ? p.GetZDOID() : default;
                refusals ??= new System.Collections.Generic.Dictionary<ZDOID, (string, float)>();
                if (
                    refusals.TryGetValue(id, out var previous)
                    && Time.unscaledTime - previous.Time < (previous.Reason == reason ? 1f : .2f)
                )
                    return false;
                refusals[id] = (reason, Time.unscaledTime);
                float distance = p
                    ? Flat(p.transform.position - transform.position).magnitude
                    : float.NaN;
                Diagnostics.Write(
                    $"Snatch skipped actor={body.GetZDOID()} candidate={id} reason={reason} rangeM={distance:F2} edgeM={Settings.EdgeDistance.Value:F2}"
                );
            }
            return false;
        }

        internal void TraceNoPull(Player p, string reason)
        {
            if (!Diagnostics.Enabled || Plugin.Now < nextPull)
                return;
            nextPull = Plugin.Now + 250;
            Diagnostics.Write(
                $"Pull actor={body.GetZDOID()} impulseMps=0 reason={reason} rangeM={Flat(transform.position - p.transform.position).magnitude:F2}"
            );
        }

        // Sample the previous completed physics step, before applying this step's impulse.
        internal void TracePull(
            Player p,
            Rigidbody rb,
            Rigidbody deck,
            Vector3 axis,
            float requested,
            float applied
        )
        {
            if (!Diagnostics.Enabled || Plugin.Now < nextPull)
                return;
            nextPull = Plugin.Now + 250;
            var actual = rb.linearVelocity;
            if (deck)
                actual -= deck.GetPointVelocity(rb.position);
            Diagnostics.Write(
                $"Pull actor={body.GetZDOID()} onDeck={(bool)deck} requestedMps={requested:F2} impulseMps={applied:F2} towardMps={Vector3.Dot(Flat(actual), axis):F2} horizontalMps={Flat(actual).magnitude:F2} swimming={p.IsSwimming()}"
            );
        }
    }
}
