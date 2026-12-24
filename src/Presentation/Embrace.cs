using UnityEngine;

namespace Siren
{
    internal sealed partial class Rig
    {
        internal Player captive;
        Player heldPlayer;
        long measuredKiss = -1;
        Transform heldLeft,
            heldRight;
        static readonly HarmonyLib.AccessTools.FieldRef<Character, Transform> Head =
            HarmonyLib.AccessTools.FieldRefAccess<Character, Transform>("m_head");
        bool holding,
            eyesLit,
            hauling;
        float holdTime;
        float swimBlend;
        long blendCast = -1;

        Transform heldSpine;

        // Only undo our own offsets. The animator or another mod may already have replaced them.
        struct OffsetPose
        {
            Transform bone;
            Quaternion original,
                applied;

            internal void Apply(Transform joint, Vector3 axis, float angle)
            {
                if (!joint)
                    return;
                bone = joint;
                original = bone.localRotation;
                bone.rotation = Quaternion.AngleAxis(angle, axis) * bone.rotation;
                applied = bone.localRotation;
            }

            internal void Restore()
            {
                if (bone && bone.localRotation == applied)
                    bone.localRotation = original;
                bone = null;
            }
        }

        OffsetPose spinePose,
            leftPose,
            rightPose;

        void OnDisable() => RestoreBrace();

        void Update() => RestoreBrace();

        void RestoreBrace()
        {
            spinePose.Restore();
            leftPose.Restore();
            rightPose.Restore();
        }

        void BracePlayer(float t, Vector3 away, float weight)
        {
            if (!heldSpine || captive.IsDead() || captive.IsAttached())
                return;
            float pull = Rules.BankStroke(Mathf.Max(0, t - .08f));
            float balance = Mathf.Sin(2 * Mathf.PI * t / 1.5f);
            float strength = weight * Rules.Smooth(t / .24f);
            var tilt = Vector3.Cross(Vector3.up, away) * (8 + 11 * pull) + away * (5 * balance);
            spinePose.Apply(heldSpine, tilt.normalized, tilt.magnitude * strength);
            var axis = captive.transform.forward;
            leftPose.Apply(heldLeft, -axis, (15 + 14 * pull + 8 * balance) * strength);
            rightPose.Apply(heldRight, axis, (15 + 14 * pull - 8 * balance) * strength);
        }

        // Sample after the player animator so the wrists follow the swimming pose.
        void LateUpdate()
        {
            if (!holding || !captive || bones == null)
                return;
            if (heldPlayer != captive)
            {
                heldPlayer = captive;
                var animator = captive.GetComponentInChildren<Animator>();
                heldLeft = heldRight = heldSpine = null;
                if (animator && animator.isHuman)
                {
                    heldSpine = animator.GetBoneTransform(HumanBodyBones.Spine);
                    heldLeft = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                    heldRight = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                }
            }
            float t = holdTime,
                weight = Rules.ContactWeight(t);
            var forward = Siren.Flat(captive.transform.position - transform.position).normalized;
            if (forward.sqrMagnitude < .5f)
                forward = transform.forward;
            var face = Quaternion.LookRotation(forward);
            if (hauling && bankHaul)
            {
                if (blendCast != actionStart)
                {
                    blendCast = actionStart;
                    swimBlend = 0;
                }
                swimBlend = Rules.BankBlend(captive.IsSwimming(), swimBlend, Time.deltaTime);
                weight = Rules.Smooth(swimBlend);
                if (weight < 1)
                {
                    BracePlayer(t, forward, 1 - weight);
                    ShoreGrip(t, face, captive.transform.position);
                    BankSplash(t, bones[9].position);
                }
            }
            if (weight <= 0)
                return;
            var root = bones[0];
            var start = root.position;
            float lean = !hauling && Settings.Kiss.Value ? Rules.KissLean(t) : 0;
            float pitch = 12 + lean * 19;
            root.rotation = Quaternion.Slerp(
                root.rotation,
                face * Quaternion.Euler(pitch, 0, 0),
                weight
            );
            for (int i = 1; i <= 3; i++)
            {
                var pose = i == 3 ? Quaternion.Euler(-pitch + 3, 0, lean * 9) : Quaternion.identity;
                bones[i].localRotation = Quaternion.Slerp(bones[i].localRotation, pose, weight);
            }
            for (int i = 4; i <= 9; i++)
            {
                float phase = 10 * t - .75f * (i - 4);
                var beat = Quaternion.Euler(14 * Mathf.Sin(phase), 0, 6 * Mathf.Cos(phase));
                bones[i].localRotation = Quaternion.Slerp(bones[i].localRotation, beat, weight);
            }
            var eye = captive.GetEyePoint();
            var facing = Siren.Flat(captive.transform.forward).normalized;
            var mouth = eye + facing * .065f - Vector3.up * .09f;
            // Follow the animated skull when the swimming pose moves it away from the camera anchor.
            var head = Head(captive);
            if (head)
            {
                var animated = head.position + Vector3.up * .085f + facing * .125f;
                // Keep vertical contact on the animated skull when a diving mod offsets the swimmer.
                var correction = animated - mouth;
                mouth +=
                    Vector3.ClampMagnitude(Siren.Flat(correction), .32f)
                    + Vector3.up * Mathf.Clamp(correction.y, -.75f, .75f);
            }
            var lips = bones[3].TransformPoint(0, .072f, .123f);
            var aim = mouth - forward * (hauling ? .50f : Mathf.Lerp(.33f, .027f, lean));
            root.position = start + Vector3.ClampMagnitude(aim - lips, 1.65f) * weight;
            if (
                !hauling
                && Settings.Kiss.Value
                && holdTime >= Rules.Bite * .001f
                && holdTime < 2.58f
                && measuredKiss != actionStart
                && captive == Player.m_localPlayer
                && Settings.Logging.Value
                && Settings.Verbosity.Value == Settings.Threshold.Debug
            )
            {
                measuredKiss = actionStart;
                var gap = bones[3].TransformPoint(0, .072f, .123f) - mouth;
                Plugin.Log.LogDebug(
                    $"Kiss pose verticalGapM={gap.y:F3} totalGapM={gap.magnitude:F3} depthM={Siren.Submerged(captive):F2} swimSetpointM={captive.m_swimDepth:F2}"
                );
            }
            var shoulders = mouth - facing * .1f - Vector3.up * .21f - forward * .085f;
            if (heldLeft && heldRight)
                shoulders = (heldLeft.position + heldRight.position) * .5f - forward * .065f;
            for (int i = 10; i <= 13; i += 3)
            {
                float side = i == 10 ? -1 : 1;
                var a = bones[i].localRotation;
                var b = bones[i + 1].localRotation;
                var c = bones[i + 2].localRotation;
                var palm =
                    face * Quaternion.LookRotation(Vector3.up, new Vector3(side * .65f, 0, -1));
                var grip = shoulders + face * Vector3.right * (side * .19f);
                if (i == 13 && Settings.Turn.Value)
                    grip = Vector3.Lerp(grip, mouth - Vector3.up * .067f - forward * .015f, lean);
                Arm(i, grip, face, palm);
                bones[i].localRotation = Quaternion.Slerp(a, bones[i].localRotation, weight);
                bones[i + 1].localRotation = Quaternion.Slerp(
                    b,
                    bones[i + 1].localRotation,
                    weight
                );
                bones[i + 2].localRotation = Quaternion.Slerp(
                    c,
                    bones[i + 2].localRotation,
                    weight
                );
            }
        }
    }
}
