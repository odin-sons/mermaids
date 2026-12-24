using UnityEngine;

namespace Siren
{
    internal sealed partial class Rig
    {
        Player sailor;
        Transform chest;
        Vector3 gripCenter,
            approach;
        bool hasGrip;
        float snatchWeight;
        Vector3 lastRoot;
        Quaternion[] lastPose,
            swimPose;

        internal void SetSnatch(Ship ship, Player rider, Vector3 outward, Vector3 railPoint)
        {
            hasGrip = false;
            if (
                !ship
                || !rider
                || Siren.Flat(rider.transform.position - transform.position).sqrMagnitude > 9
            )
                return;
            if (sailor != rider)
            {
                sailor = rider;
                var animator = rider.GetComponentInChildren<Animator>();
                chest =
                    animator && animator.isHuman
                        ? animator.GetBoneTransform(HumanBodyBones.Chest)
                        : null;
            }
            approach = -Siren.Flat(outward).normalized;
            if (approach.sqrMagnitude < .5f)
                return;
            var center = rider.GetCenterPoint();
            var top = ship.transform.TransformPoint(railPoint);
            gripCenter = chest ? chest.position : center;
            gripCenter.y = Mathf.Max(gripCenter.y, Rules.SnatchHeight(center.y, top.y));
            hasGrip = true;
        }

        void BlendSnatch(ActionId id, float time)
        {
            if (id == ActionId.Snatch && hasGrip)
            {
                float brace = Rules.Smooth(time / .17f) * Rules.Smooth((.37f - time) / .2f);
                bones[0].localRotation *= Quaternion.Euler(23 * brace, 0, 0);
                bones[0].localPosition -= Vector3.up * (.16f * brace);
                for (int i = 4; i <= 7; i++)
                    bones[i].localRotation *= Quaternion.Euler(-19 * brace, 0, 0);
                snatchWeight = Rules.SnatchBlend(time * 1000);
                if (snatchWeight <= 0)
                    return;
                if (lastPose == null)
                {
                    lastPose = new Quaternion[bones.Length];
                    swimPose = new Quaternion[bones.Length];
                }
                var start = bones[0].localPosition;
                for (int i = 0; i < bones.Length; i++)
                    swimPose[i] = bones[i].localRotation;
                PoseSnatch(gripCenter, approach, time);
                lastRoot = bones[0].localPosition;
                for (int i = 0; i < bones.Length; i++)
                {
                    lastPose[i] = bones[i].localRotation;
                    bones[i].localRotation = swimPose[i];
                }
                bones[0].localPosition = start;
            }
            else
            {
                // A successful pull can take the sailor off deck well before 1.45 s.
                snatchWeight =
                    id == ActionId.Swim || id == ActionId.Snatch || id == ActionId.Dive
                        ? Mathf.MoveTowards(
                            snatchWeight,
                            0,
                            Time.deltaTime * 1000 / Rules.SnatchRelease
                        )
                        : 0;
            }
            if (snatchWeight <= 0)
                return;
            var root = bones[0];
            var startRoot = root.localPosition;
            var position = Vector3.Lerp(startRoot, lastRoot, snatchWeight);
            position.y = startRoot.y + Rules.SnatchRise(snatchWeight, lastRoot.y - startRoot.y);
            root.localPosition = position;
            for (int i = 0; i < bones.Length; i++)
                bones[i].localRotation = Quaternion.Slerp(
                    bones[i].localRotation,
                    lastPose[i],
                    snatchWeight
                );
        }

        void PoseSnatch(Vector3 center, Vector3 forward, float time)
        {
            var face = Quaternion.LookRotation(forward);
            float pull = Rules.Smooth((time - Rules.SnatchContact * .001f) / .32f);
            float lean = Mathf.Lerp(38, -13, pull) + 22 * Rules.Smooth((time - 1.07f) / .42f);
            var root = bones[0];
            root.rotation = face * Quaternion.Euler(lean, 0, 0);
            bones[1].localRotation = Quaternion.identity;
            bones[2].localRotation = Quaternion.Euler(8, 0, 0);
            bones[3].localRotation = Quaternion.Euler(-lean - 6, 0, 0);
            for (int i = 4; i <= 7; i++)
                bones[i].localRotation = Quaternion.Euler(
                    9 * Mathf.Sin(10 * time - .65f * (i - 4)),
                    0,
                    0
                );

            // Place the shoulders first so both wrists stay inside the two-bone reach.
            var target = center - forward * .10f;
            var shoulders = (bones[10].position + bones[13].position) * .5f;
            root.position +=
                target
                + face
                    * new Vector3(0, Mathf.Lerp(.16f, -.12f, pull), Mathf.Lerp(-.49f, -.35f, pull))
                - shoulders;
            for (int i = 10; i <= 13; i += 3)
            {
                float side = i == 10 ? -1 : 1;
                var palm =
                    face * Quaternion.LookRotation(Vector3.up, new Vector3(side * .65f, 0, -1));
                Arm(i, target + face * Vector3.right * (side * .19f), face, palm);
            }
        }
    }
}
