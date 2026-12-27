using UnityEngine;

namespace Siren
{
    internal sealed partial class Siren
    {
        static bool LureSite(Vector3 position, Player target)
        {
            float depth = WaterHabitat.Depth(position);
            return Rules.Shallow(depth) || (depth > 2 && OnBank(target));
        }

        static bool SingingSite(ZDO z, Vector3 position) =>
            Settings.Shore.Value
            && Settings.Song.Value
            && z.GetBool(NetworkState.Ambush)
            && LureSite(position, FindPlayer(z.GetZDOID(NetworkState.Awareness)));

        internal static Vector3 Draw(
            Ship.Speed mode,
            Vector3 forward,
            Vector3 toward,
            Vector3 velocity,
            float strength
        )
        {
            if (mode == Ship.Speed.Half || mode == Ship.Speed.Full || strength <= 0)
                return Vector3.zero;
            if (mode == Ship.Speed.Stop && Settings.Drift.Value <= 0)
                return Vector3.zero;
            if (mode == Ship.Speed.Stop)
                return toward
                    * Mathf.Clamp(
                        Settings.Drift.Value * strength - Vector3.Dot(velocity, toward),
                        0,
                        .45f
                    );
            if (mode != Ship.Speed.Slow && mode != Ship.Speed.Back)
                return Vector3.zero;
            if (mode == Ship.Speed.Back)
                forward = -forward;
            float dot = Vector3.Dot(forward, toward);
            float speed = Vector3.Dot(velocity, forward);
            Vector3 cross = toward - forward * dot;
            float sideways = Vector3.Dot(velocity, cross.normalized);
            float lateral =
                Settings.Drift.Value <= 0
                    ? 0
                    : Mathf.Clamp(
                        Settings.Drift.Value * strength * cross.magnitude - sideways,
                        0,
                        .5f
                    );
            float longitudinal = Rules.RowBrake(dot, speed, Settings.Brake.Value, strength);
            return cross.normalized * lateral + forward * longitudinal;
        }

        static Vector3 Drag(Vector3 velocity) =>
            -velocity.normalized * Rules.HullDrag(velocity.magnitude, Settings.Brake.Value);

        static void ResistHull(Ship ship, Rigidbody hull, long age, long duration)
        {
            if (
                !Settings.ShipSong.Value
                || !hull
                || hull.isKinematic
                || (ship.GetSpeedSetting() != Ship.Speed.Stop && !Rowing(ship))
            )
                return;
            float grip = Rules.Smooth(age / 400f) * Rules.Smooth((duration - age) / 350f);
            hull.AddForce(Drag(Flat(hull.linearVelocity)) * grip, ForceMode.Acceleration);
        }

        void Current(long age)
        {
            if (
                !Settings.ShipSong.Value
                || !Settings.Song.Value
                || !Settings.Shore.Value
                || age < 0
                || age >= 4000
            )
                return;
            foreach (var item in Ship.Instances)
            {
                if (!(item is Ship ship) || !ship)
                    continue;
                Vector3 delta = Flat(transform.position - ship.transform.position);
                float dist = delta.magnitude;
                if (!ship.m_floatCollider || dist > Settings.SongRadius.Value)
                    continue;
                var mode = ship.GetSpeedSetting();
                if (mode != Ship.Speed.Stop && !Rowing(ship))
                    continue;
                if (mode == Ship.Speed.Stop && Settings.Drift.Value <= 0)
                    continue;
                var net = ship.GetComponent<ZNetView>();
                if (!net || !net.IsValid() || !net.IsOwner())
                    continue;
                var rb = ship.GetComponent<Rigidbody>();
                if (!rb || rb.isKinematic)
                    continue;
                float scale = Rules.Smooth(age / 550f) * Rules.Smooth((4000 - age) / 600f);
                var velocity = Flat(rb.linearVelocity);
                var push = Draw(
                    mode,
                    Flat(ship.transform.forward).normalized,
                    delta.normalized,
                    velocity,
                    scale
                );
                float gap = HullDistance(ship, out _);
                float closing = Mathf.Max(0, Vector3.Dot(velocity, delta.normalized));
                float arrival = Rules.ArrivalWeight(gap, closing, Settings.Brake.Value);
                push = Vector3.Lerp(push, Drag(velocity) * scale, arrival);
                rb.AddForce(push, ForceMode.Acceleration);
            }
        }
    }
}
