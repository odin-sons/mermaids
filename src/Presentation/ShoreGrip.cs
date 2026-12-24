using UnityEngine;

namespace Siren
{
    internal sealed partial class Rig
    {
        internal bool bankHaul;
        Quaternion[] bankEntry;
        Vector3 bankRoot;
        long bankStart = -1;

        void RememberBankPose()
        {
            bankStart = actionStart;
            bankRoot = bones[0].localPosition;
            bankEntry ??= new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; ++i)
                bankEntry[i] = bones[i].localRotation;
        }

        // Brace the flukes, drive the hips forward, then fold back into the next stroke.
        void ShoreGrip(float seconds, Quaternion face, Vector3 feet)
        {
            var forward = face * Vector3.forward;
            var hips = feet - forward * .85f;
            hips.y = transform.position.y;
            float slope = 0;
            if (
                ZoneSystem.instance
                && ZoneSystem.instance.GetGroundHeight(hips, out float ground)
                && ZoneSystem.instance.GetGroundHeight(hips - forward * 1.1f, out float rear)
            )
            {
                hips.y += Mathf.Clamp(ground - hips.y, -.25f, .35f);
                slope = Mathf.Clamp(Mathf.Atan2(rear - ground, 1.1f) * Mathf.Rad2Deg, -30, 30);
            }
            PoseShoreGrip(seconds, face, feet, hips.y, slope);
        }

        void PoseShoreGrip(float seconds, Quaternion face, Vector3 feet, float floor, float slope)
        {
            float phase = Mathf.Repeat(seconds, .75f);
            float drive = Rules.BankStroke(seconds);
            float coil = Rules.Smooth(phase / .15f) * Rules.Smooth((.34f - phase) / .19f);
            var forward = face * Vector3.forward;
            var right = face * Vector3.right;
            var root = bones[0];
            float reach = .85f + .065f * coil - .13f * drive;
            float height = floor - feet.y;
            reach -= Mathf.Min(.15f, Mathf.Abs(height) * .38f);
            var hips = feet - forward * reach;
            hips.y = floor + (reach - .85f) * Mathf.Tan(slope * Mathf.Deg2Rad);
            root.position = hips + Vector3.up * (.24f + .085f * coil + .04f * drive);
            float pitch = 65 + 9 * drive - 8 * coil + Mathf.Clamp((hips.y - feet.y) * 55, -22, 12);
            root.rotation = face * Quaternion.Euler(pitch, 0, 0);
            bones[1].localRotation = Quaternion.Euler(-12, 0, 0);
            bones[2].localRotation = Quaternion.Euler(-10, 0, 0);
            bones[3].localRotation = Quaternion.Euler(32 - pitch, 0, 0);

            // Keep the face clear of the legs even when driving downhill.
            float space = Vector3.Dot(feet - bones[3].position, forward);
            if (space < .32f)
                root.position -= forward * (.32f - space);

            // Keep the visual close to its hitbox while the body catches up to the victim.
            var shift = Siren.Flat(root.position - transform.position);
            root.position += Vector3.ClampMagnitude(shift, .45f) - shift;

            // Absolute pitch accounts for the rest bend of each link without accumulating it.
            for (int i = 4; i <= 9; ++i)
            {
                float bend =
                    i == 4 ? 81
                    : i <= 6 ? 68
                    : i == 7 ? 84
                    : 102;
                float wave = Mathf.Sin(2 * Mathf.PI * phase / .75f - (i - 4) * .85f);
                bones[i].rotation =
                    face * Quaternion.Euler(bend + slope + 5 * wave, (9 + 38 * coil) * wave, 0);
            }
            for (int i = 10; i <= 13; i += 3)
            {
                float side = i == 10 ? -1 : 1;
                var grip =
                    feet
                    + right * (.16f * side)
                    + Vector3.up * (.61f + .055f * drive)
                    - forward * .065f;
                Arm(
                    i,
                    grip,
                    face,
                    face * Quaternion.LookRotation(Vector3.up, new Vector3(side * .65f, 0, -1)),
                    face * new Vector3(side, -.35f, 0)
                );
            }
            if (bankStart != actionStart || bankEntry == null || seconds >= .24f)
                return;
            float blend = Rules.Smooth(seconds / .24f);
            root.localPosition = Vector3.Lerp(bankRoot, root.localPosition, blend);
            for (int i = 0; i < bones.Length; ++i)
                bones[i].localRotation = Quaternion.Slerp(
                    bankEntry[i],
                    bones[i].localRotation,
                    blend
                );
        }
    }
}
