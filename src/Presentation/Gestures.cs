using UnityEngine;

namespace Siren
{
    internal sealed partial class Rig
    {
        internal Player lureTarget,
            swipeTarget;
        internal bool swipeContact;
        float lureBlend;
        Quaternion lureFacing;
        Vector3 swipePoint;

        void WatchPrey()
        {
            if (!lureTarget && lureBlend <= 0)
                return;
            var root = bones[0];
            float surface = Siren.Water(GetComponent<Character>());
            if (lureTarget)
            {
                var toward = Siren.Flat(lureTarget.transform.position - transform.position);
                if (toward.sqrMagnitude > .04f)
                {
                    var face = Quaternion.LookRotation(toward);
                    lureFacing =
                        lureBlend == 0
                            ? face
                            : Quaternion.RotateTowards(lureFacing, face, 180 * Time.deltaTime);
                }
                else
                    return;
            }
            lureBlend = Mathf.MoveTowards(lureBlend, lureTarget ? 1 : 0, Time.deltaTime * 3);
            if (lureBlend <= 0)
                return;
            float t = ((Plugin.Now - actionStart) % 9800) * .001f;
            float glance = Mathf.Sin(t * Mathf.PI * 2 / 9.8f);
            float gesture = Rules.Beckon(t) * lureBlend;
            float dip = Rules.LureDip(t) * lureBlend;
            root.rotation = Quaternion.Slerp(
                root.rotation,
                lureFacing * Quaternion.Euler(12, glance * 32, 7 * glance),
                lureBlend
            );
            bones[2].localRotation *= Quaternion.Euler(0, -glance * 12 * lureBlend, 0);
            bones[3].localRotation = Quaternion.Slerp(
                bones[3].localRotation,
                Quaternion.Euler(-9 - 6 * gesture, -glance * 20, 4 * glance),
                lureBlend
            );
            float eye = bones[3].TransformPoint(0, .1f, 0).y;
            if (eye > surface - .35f)
                root.position +=
                    Vector3.up
                    * Mathf.Clamp(surface + .19f - .17f * dip - eye, -.55f, .42f)
                    * lureBlend;
            float skim =
                Rules.Smooth((t - 5.4f) / .48f) * Rules.Smooth((7.7f - t) / .55f) * lureBlend;
            if (skim > 0 && Mathf.Abs(bones[10].position.y - surface) < .45f)
            {
                var point =
                    bones[10].position
                    + lureFacing * new Vector3(-.41f, 0, .33f * Mathf.Cos((t - 5.4f) * 1.5f));
                point.y = surface + .015f;
                Arm(
                    10,
                    Vector3.Lerp(bones[12].TransformPoint(Pad(10)), point, skim),
                    lureFacing,
                    Quaternion.Slerp(
                        bones[12].rotation,
                        lureFacing * Quaternion.Euler(-90, 0, 0),
                        skim
                    )
                );
            }
            if (gesture <= 0)
                return;
            float curl = .5f + .5f * Mathf.Cos(7 * (t - .95f));
            var palm = lureFacing * Quaternion.Euler(-100 - 42 * curl, 12, 15);
            var from = bones[15].TransformPoint(Pad(13));
            var target =
                bones[13].position
                + lureFacing * new Vector3(.14f, .10f + .095f * curl, .55f - .25f * curl);
            Arm(
                13,
                Vector3.Lerp(from, target, gesture),
                lureFacing,
                Quaternion.Slerp(bones[15].rotation, palm, gesture)
            );
        }

        void Claw(float t)
        {
            float wind = Rules.SwipeWind(t);
            float cross = Rules.SwipeCross(t);
            float arc = Rules.SwipeArc(t);
            var face = transform.rotation;
            var root = bones[0];
            root.rotation = Quaternion.Slerp(
                root.rotation,
                face * Quaternion.Euler(9 + 20 * arc, 43 - 82 * cross, -13 + 23 * cross),
                wind
            );
            bones[2].localRotation *= Quaternion.Euler(-9 * wind, (15 - 32 * cross) * wind, 0);
            var shoulder = bones[13].position;
            swipePoint = shoulder + face * new Vector3(0, 0, .57f);
            if (swipeTarget)
            {
                var head = Head(swipeTarget);
                swipePoint = (head ? head.position : swipeTarget.GetEyePoint()) - Vector3.up * .08f;
            }
            var reach = swipePoint - shoulder;
            root.position += Vector3.ClampMagnitude(reach - reach.normalized * .54f, .65f) * arc;
            var hand =
                bones[13].position
                + face * new Vector3(.48f - .93f * cross, .2f - .38f * cross, -.19f + .48f * cross);
            hand = Vector3.Lerp(hand, swipePoint, arc);
            var palm = face * Quaternion.Euler(-80, -30 + 55 * cross, -46);
            Arm(
                13,
                Vector3.Lerp(bones[15].TransformPoint(Pad(13)), hand, wind),
                face,
                Quaternion.Slerp(bones[15].rotation, palm, wind),
                face * new Vector3(1, -.38f, -.5f)
            );
        }
    }
}
