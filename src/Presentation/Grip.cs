using UnityEngine;

namespace Siren
{
    internal sealed partial class Rig
    {
        internal Transform rail;
        internal Vector3 leftGrip,
            rightGrip;
        internal float bank;

        internal static Vector3 Pad(int i) => new Vector3(0, -.078f, 0);

        void Reach(float t)
        {
            var outward = Rail.Out(rail, leftGrip, rightGrip, bank);
            var face = Quaternion.LookRotation(
                -Vector3.ProjectOnPlane(outward, Vector3.up),
                Vector3.up
            );
            var palm = Quaternion.LookRotation(rail.up, outward);
            float blend = Rules.Smooth(t / .4f) * Rules.Smooth((4 - t) / .35f);
            var target = rail.TransformPoint(rightGrip);
            var root = bones[0];
            root.rotation = face;
            var offset =
                target - palm * Pad(13) - bones[13].position + face * new Vector3(0, .05f, -.41f);
            root.position += offset * blend;
            var from = bones[15].TransformPoint(Pad(13));
            Arm(
                13,
                Vector3.Lerp(from, target, blend),
                face,
                Quaternion.Slerp(bones[15].rotation, palm, blend)
            );
        }

        void Hold(float t)
        {
            var left = rail.TransformPoint(leftGrip);
            var right = rail.TransformPoint(rightGrip);
            var outward = Rail.Out(rail, leftGrip, rightGrip, bank);
            var face = Quaternion.LookRotation(
                -Vector3.ProjectOnPlane(outward, Vector3.up),
                Vector3.up
            );
            var palm = Quaternion.LookRotation(rail.up, outward);
            float wave = Mathf.Sin(t * Mathf.PI);
            var root = bones[0];
            root.rotation = face;
            bones[1].localRotation = Quaternion.identity;
            bones[2].localRotation = Quaternion.Euler(6 + 5 * wave, 0, 0);
            var center = (left + right) * .5f;
            var wrist = center - palm * ((Pad(10) + Pad(13)) * .5f);
            var shoulders = (bones[10].position + bones[13].position) * .5f;
            root.position +=
                wrist
                - shoulders
                + face * new Vector3(0, .075f + .132f * wave, -.39f + .045f * wave);
            for (int i = 4; i <= 9; i++)
                bones[i].localRotation *= Quaternion.Euler(
                    8 * Mathf.Sin(3.14f * t - .55f * i),
                    0,
                    0
                );
            Arm(10, left, face, palm);
            Arm(13, right, face, palm);
        }

        void Arm(int i, Vector3 target, Quaternion face, Quaternion palm, Vector3? bend = null)
        {
            var a = bones[i];
            var b = bones[i + 1];
            var c = bones[i + 2];
            Vector3 end = target - palm * Pad(i);
            float upper = b.localPosition.magnitude,
                lower = c.localPosition.magnitude;
            Vector3 axis = (end - a.position).normalized;
            float d = Mathf.Clamp(
                Vector3.Distance(end, a.position),
                Mathf.Abs(upper - lower) + .001f,
                upper + lower - .001f
            );
            Vector3 pole = Vector3
                .ProjectOnPlane(bend ?? face * new Vector3(i == 10 ? -.62f : .62f, -1, 0), axis)
                .normalized;
            float along = (d * d + upper * upper - lower * lower) / (2 * d);
            Vector3 elbow =
                axis * along + pole * Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
            a.rotation = face * Quaternion.Euler(-50, 0, 0);
            a.rotation = Quaternion.FromToRotation(b.position - a.position, elbow) * a.rotation;
            b.localRotation = Quaternion.identity;
            b.rotation =
                Quaternion.FromToRotation(c.position - b.position, end - b.position) * b.rotation;
            c.rotation = palm;
        }

        void Lash(float t)
        {
            // Brace in the water, reverse at the hips, then let the wave run out to the fluke.
            float Pulse(float begin, float peak, float end) =>
                Rules.Smooth((t - begin) / (peak - begin)) * Rules.Smooth((end - t) / (end - peak));
            float prep = Pulse(0, .27f, .54f);
            float hit = Pulse(.27f, .55f, .97f);
            float recover = Pulse(.62f, .9f, 1.3f);
            float turn = prep - hit + .24f * recover;
            float brace = Pulse(0, .35f, 1.27f);
            bones[0].localRotation = Quaternion.Euler(
                36 * prep - 24 * hit,
                78 * prep - 32 * hit + 9 * recover,
                -24 * turn
            );
            bones[1].localRotation = Quaternion.Euler(-6 * prep + 9 * hit, -26 * turn, 5 * turn);
            bones[2].localRotation = Quaternion.Euler(6 * brace, -32 * turn, 12 * turn);
            bones[3].localRotation = Quaternion.Euler(-7 * brace, 17 * turn, -6 * turn);
            for (int i = 10; i <= 13; i += 3)
            {
                float side = i == 10 ? -1 : 1;
                float reach = side * (Pulse(.01f, .25f, .53f) - Pulse(.27f, .6f, 1.05f));
                bones[i].localRotation = Quaternion.Euler(
                    -19 * brace - 46 * reach,
                    14 * side * brace,
                    side * (36 * brace - 12 * reach)
                );
                bones[i + 1].localRotation = Quaternion.Euler(
                    -32 * brace + 15 * reach,
                    -12 * side * brace,
                    side * 7 * brace
                );
                bones[i + 2].localRotation = Quaternion.Euler(
                    15 * reach,
                    side * 23 * brace,
                    side * 9 * reach
                );
            }
            for (int i = 4; i <= 9; i++)
            {
                float u = t - .032f * (i - 4);
                float load = Pulse(.005f, .245f, .44f);
                float strike = Rules.Smooth((u - .24f) / .22f) * Rules.Smooth((.85f - u) / .33f);
                float settle = Pulse(.53f, .79f, 1.13f);
                bones[i].localRotation = Quaternion.Euler(
                    23 * load - (i == 4 ? 59 : 12) * strike + 3 * settle,
                    0,
                    -13 * load + 6 * strike - 6 * settle
                );
            }
        }
    }
}
