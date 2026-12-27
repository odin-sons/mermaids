using System.Reflection;
using BepInEx.Bootstrap;
using UnityEngine;

namespace Siren
{
    internal static class Breath
    {
        static FieldInfo air;
        static BreathApi<Player> seconds;
        static string provider;

        internal static void Discover()
        {
            seconds = null;
            air = null;
            provider = null;
            foreach (
                var id in new[]
                {
                    "VitByr.VBDiving",
                    "dzk.SwimmingReworked",
                    "MainStreetGaming.BetterDiving",
                }
            )
            {
                if (!Chainloader.PluginInfos.TryGetValue(id, out var info) || !info.Instance)
                    continue;
                if (provider != null)
                {
                    Plugin.Log.LogWarning(
                        $"Multiple diving mods detected. Using {provider} only for kiss drain. Also found {id}."
                    );
                    continue;
                }
                try
                {
                    var plugin = info.Instance.GetType();
                    var assembly = plugin.Assembly;
                    if (id == "MainStreetGaming.BetterDiving")
                    {
                        air = BetterDiving(assembly);
                        if (air == null)
                            throw new System.MissingFieldException("remainingDiveTime");
                    }
                    else
                    {
                        // Utills is the spelling exported by VBDiving 0.0.6 and 0.1.1.
                        var type = assembly.GetType(
                            id == "VitByr.VBDiving"
                                ? "VBDiving.Utills.SwimAPI"
                                : "SwimmingReworked.SwimAPI",
                            true
                        );
                        seconds = new BreathApi<Player>(type, plugin);
                    }
                    provider = id;
                    Plugin.Log.LogInfo(
                        $"Kiss resource provider={id} version={info.Metadata.Version}"
                    );
                }
                catch (System.Exception e)
                {
                    Plugin.Log.LogWarning($"Cannot bind {id} breath API: {e.Message}");
                }
            }
            if (provider == null)
                Plugin.Log.LogInfo("Kiss resource provider=stamina");
        }

        static void Disable(System.Exception error)
        {
            seconds = null;
            Plugin.Log.LogWarning(
                $"Disabled {provider} breath integration. Future kisses use stamina. {error.Message}"
            );
        }

        static FieldInfo BetterDiving(Assembly assembly)
        {
            var type = assembly.GetType("BetterDiving.Patches.BetterDivingExtension");
            var field = type?.GetField(
                "remainingDiveTime",
                BindingFlags.Public | BindingFlags.Instance
            );
            return field?.FieldType == typeof(float) && !field.IsInitOnly ? field : null;
        }

        // Select one resource per contact, even if a component disappears mid-kiss.
        internal static System.Action<float> Begin(Player player)
        {
            if (seconds != null)
            {
                try
                {
                    var use = seconds.Begin(player, Settings.Oxygen.Value);
                    if (use != null)
                    {
                        Plugin.Log.LogDebug(
                            $"Kiss drain provider={provider} percent={Settings.Oxygen.Value}"
                        );
                        return fraction =>
                        {
                            if (seconds == null || !player)
                                return;
                            try
                            {
                                use(fraction);
                            }
                            catch (System.Exception e)
                            {
                                Disable(e);
                            }
                        };
                    }
                }
                catch (System.Exception e)
                {
                    Disable(e);
                }
            }
            if (air != null)
            {
                var state = player.GetComponent(air.DeclaringType);
                if (state)
                {
                    float ceiling = (float)air.GetValue(state);
                    float cost = Settings.Oxygen.Value * .01f;
                    if (!float.IsNaN(ceiling) && !float.IsInfinity(ceiling))
                        return fraction =>
                        {
                            if (!state || cost <= 0)
                                return;
                            // Forced immersion can leave BetterDiving in surface regeneration mode.
                            // Preserve natural losses but prevent recovery during contact.
                            float current = (float)air.GetValue(state);
                            if (float.IsNaN(current) || float.IsInfinity(current))
                                return;
                            ceiling = Mathf.Max(0, Mathf.Min(current, ceiling) - cost * fraction);
                            if (current > ceiling)
                                air.SetValue(state, ceiling);
                        };
                }
            }
            float stamina = Settings.Stamina.Value;
            return fraction =>
            {
                if (fraction > 0 && stamina > 0 && player)
                    player.UseStamina(stamina * fraction);
            };
        }
    }

    internal sealed partial class Siren
    {
        long contact;
        float drained;
        System.Action<float> drain;

        void DrainVictim(ZDO z)
        {
            var p = Player.m_localPlayer;
            if (
                !Settings.Grab.Value
                || !Settings.Kiss.Value
                || !Settings.Drain.Value
                || !p
                || State(z) != ActionId.Dive
                || !SirenAI.MayTarget(z, p)
                || !WaterHabitat.CanPull(p)
                || !z.GetBool(NetworkState.Spent)
                || z.GetZDOID(NetworkState.Target) != p.GetZDOID()
            )
            {
                drain = null;
                return;
            }
            long time = z.GetLong(NetworkState.Kiss);
            if (
                time < z.GetLong(NetworkState.Start)
                || time <= 0
                || !Rules.ActiveWindow(Plugin.Now - time, 1501)
                || !Eligible(p)
                || Aboard(p)
                || Submerged(p) < 1
                || ContactBlocked(p)
                || Escaped(p, z)
                || (p.transform.position - transform.position).sqrMagnitude > 16
            )
                return;
            if (time != contact)
            {
                contact = time;
                drained = 0;
                drain = Breath.Begin(p);
            }
            float progress = Rules.Smooth((Plugin.Now - time) / 250f);
            drain?.Invoke(Mathf.Max(0, progress - drained));
            drained = Mathf.Max(progress, drained);
        }
    }
}
