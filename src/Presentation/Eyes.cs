using UnityEngine;

namespace Siren
{
    internal sealed partial class Rig
    {
        Texture2D glow;

        // Use the original face atlas projection and preserve both lid margins.
        internal static byte[] Illuminate(byte[] pixels)
        {
            var mask = new byte[pixels.Length];
            for (int y = 381; y <= 402; y++)
            for (int x = 109; x <= 402; x++)
            {
                float t = (Mathf.Abs(x - 255.5f) / 2200f - .039f) / .027f;
                if (Mathf.Abs(t) >= 1)
                    continue;
                float dy = .169f - (y - 256) * .00125f - .003f * t;
                float arc = 1 - t * t;
                float top = .0092f * Mathf.Pow(arc, .84f) - dy;
                float bottom = dy + .009f * Mathf.Pow(arc, .85f);
                if (top <= .00155f || bottom <= .0011f)
                    continue;
                float value =
                    .62f + .38f * Rules.Smooth(Mathf.Min(top - .00155f, bottom - .0011f) / .004f);
                int p = 3 * (y * 512 + x);
                pixels[p] = (byte)(68 * value);
                pixels[p + 1] = (byte)(239 * value);
                pixels[p + 2] = (byte)(149 * value);
                mask[p] = pixels[p];
                mask[p + 1] = pixels[p + 1];
                mask[p + 2] = pixels[p + 2];
            }
            return mask;
        }

        void LightEyes()
        {
            if (!material.HasProperty("_EmissionMap") || !material.HasProperty("_EmissionColor"))
                return;
            material.EnableKeyword("_EMISSION");
            material.SetTexture("_EmissionMap", glow);
            material.SetColor("_EmissionColor", Color.white * .32f);
        }
    }
}
