using UnityEngine;

namespace Siren
{
    internal sealed partial class Rig
    {
        Material foam;
        ParticleSystem bubbles;
        Texture2D dot;
        float nextSpray,
            nextDrip,
            nextVenom;
        long venomStart = -1;
        long splashed = -1;
        bool leapPending;
        float leapUntil;
        Vector3 previousTip;
        long wakeStart = -1;

        internal void Mark(Transform target)
        {
            var obj = new GameObject("Siren call");
            obj.transform.SetParent(target, false);
            var light = obj.AddComponent<Light>();
            light.color = new Color(.18f, 1, .62f);
            light.intensity = 2.2f;
            light.range = 2.4f;
            Destroy(obj, 1.8f);
        }

        void PrepareFoam(Shader shader)
        {
            if (!bubbles)
            {
                dot = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float d = new Vector2(x - 15.5f, y - 15.5f).magnitude / 16;
                    dot.SetPixel(x, y, new Color(1, 1, 1, Rules.Smooth(1 - d)));
                }
                dot.Apply(false, true);
                foam = new Material(shader) { mainTexture = dot };
                var obj = new GameObject("Siren spray");
                obj.transform.SetParent(transform, false);
                bubbles = obj.AddComponent<ParticleSystem>();
                bubbles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = bubbles.main;
                main.loop = false;
                main.playOnAwake = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var emission = bubbles.emission;
                emission.enabled = false;
                var shape = bubbles.shape;
                shape.enabled = false;
                obj.GetComponent<ParticleSystemRenderer>().sharedMaterial = foam;
            }
        }

        void Emit(Vector3 pos, Vector3 velocity, float size, float life, Color color)
        {
            var particle = new ParticleSystem.EmitParams
            {
                position = pos,
                velocity = velocity,
                startColor = color,
                startSize = size,
                startLifetime = life,
            };
            bubbles.Emit(particle, 1);
        }

        static Vector3 Radial(int i) => Quaternion.Euler(0, i * 137.508f, 0) * Vector3.forward;

        void Splash(Vector3 pos, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var dir = Radial(i);
                Emit(
                    pos + dir * (.12f + .25f * (i % 7) / 7),
                    dir * (1 + i % 6 * .26f) + Vector3.up * (.45f + i % 9 * .23f),
                    .11f + .045f * (i % 5),
                    .19f + .038f * (i % 7),
                    new Color(.72f, .91f, 1, .69f)
                );
            }
        }

        void Pulse(Vector3 origin, float surface)
        {
            bool deep = origin.y < surface - .32f;
            if (!deep)
            {
                origin.y = surface - .03f;
                for (int band = 0; band < 3; band++)
                for (int i = 0; i < 91; i++)
                {
                    float angle = i * 2 * Mathf.PI / 91 + band * .53f;
                    float crest = Mathf.Sin(5 * angle + band) + .58f * Mathf.Cos(9 * angle - band);
                    if (crest < -.34f || i % 11 == 0)
                        continue;
                    var along = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    float speed = 5.1f - band * 1.04f + .68f * Mathf.Sin(3 * angle) + .25f * crest;
                    Emit(
                        origin + along * (.14f + band * .06f),
                        along * speed + Vector3.up * .067f,
                        .22f + .12f * crest,
                        1.15f + .22f * crest,
                        new Color(.18f, .89f, .6f, .2f + .1f * crest)
                    );
                    if (i % 13 == 0 && band == 0)
                        Splash(origin + along * (1.2f + .52f * crest), 9);
                    if (i % 3 == 0)
                        Emit(
                            origin,
                            along * (speed - .35f),
                            .52f,
                            1.05f,
                            new Color(.09f, .76f, .48f, .19f)
                        );
                }
                return;
            }
            for (int i = 0; i < 320; i++)
            {
                float y = 1 - 2 * (i + .5f) / 320;
                var dir = Radial(i);
                dir = dir * Mathf.Sqrt(1 - y * y) + Vector3.up * y;
                float variation = Mathf.Sin(i * 13.174f);
                float life = 1.35f + .32f * variation;
                float speed = 3.5f + .22f * variation;
                if (dir.y > 0)
                    life = Mathf.Min(life, (surface - origin.y) / (dir.y * speed));
                Emit(
                    origin + dir * .15f,
                    dir * speed,
                    .15f + .09f * variation,
                    life,
                    new Color(.19f, 1, .63f, .44f + .18f * variation)
                );
                if (i % 4 == 0)
                    Emit(
                        origin,
                        dir * (speed - .5f),
                        .055f,
                        life * .84f,
                        new Color(.55f, 1, .7f, .88f)
                    );
            }
        }

        long splashCast = -1;
        int splashStroke = -1;

        // Sample the tail after ShoreGrip has posed it in LateUpdate.
        void BankSplash(float seconds, Vector3 tip)
        {
            int stroke = Mathf.FloorToInt(seconds / .75f);
            float phase = seconds - stroke * .75f;
            if (
                !foam
                || phase < .2f
                || phase > .39f
                || (splashCast == actionStart && splashStroke == stroke)
            )
                return;
            splashCast = actionStart;
            splashStroke = stroke;
            float water = Siren.Water(GetComponent<Character>());
            if (
                tip.y > water + .22f
                || tip.y < water - .9f
                || !ZoneSystem.instance
                || !ZoneSystem.instance.GetGroundHeight(tip, out float bottom)
                || bottom >= water
            )
                return;
            tip.y = water;
            for (int i = 0; i < 15; i++)
            {
                var dir = Radial(i);
                Emit(
                    tip + dir * (.08f + .055f * (i % 6)),
                    dir * (.85f + .24f * (i % 7)) + Vector3.up * (.35f + .18f * (i % 6)),
                    .035f + .012f * (i % 5),
                    .14f + .03f * (i % 6),
                    new Color(.56f, .75f, .79f, .26f + .035f * (i % 4))
                );
            }
        }

        void WaterEffects(ActionId id, float t)
        {
            if (
                id != ActionId.Swipe
                && id != ActionId.Stranded
                && !(id == ActionId.Haul && bankHaul)
                && id != ActionId.Net
                && id != ActionId.Tail
                && id != ActionId.Wail
                && id != ActionId.Snatch
                && !leapPending
            )
                return;
            if (!foam)
            {
                var shader = EffectShader();
                if (!shader)
                    return;
                PrepareFoam(shader);
                var fade = bubbles.colorOverLifetime;
                fade.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(
                    new[]
                    {
                        new GradientColorKey(Color.white, 0),
                        new GradientColorKey(Color.white, 1),
                    },
                    new[]
                    {
                        new GradientAlphaKey(1, 0),
                        new GradientAlphaKey(.75f, .45f),
                        new GradientAlphaKey(0, 1),
                    }
                );
                fade.color = gradient;
            }
            float water = Siren.Water(GetComponent<Character>());
            if (id == ActionId.Swipe)
            {
                if (t >= .22f && t < .54f && Time.time >= nextVenom)
                {
                    nextVenom = Time.time + .016f;
                    var point = bones[15].TransformPoint(Pad(13));
                    Emit(point, Vector3.up * .16f, .115f, .19f, new Color(.42f, 1, .16f, .83f));
                }
                if (swipeContact && venomStart != actionStart)
                {
                    venomStart = actionStart;
                    for (int i = 0; i < 16; i++)
                        Emit(
                            swipePoint,
                            Radial(i) * .45f + Vector3.up * (i % 5 - 2) * .24f,
                            .16f,
                            .39f,
                            new Color(.53f, .95f, .19f, .56f)
                        );
                }
            }
            var tip = bones[9].position;
            var old = previousTip;
            previousTip = tip;
            if (id == ActionId.Snatch && t > .67f && splashed != actionStart)
            {
                leapPending = true;
                splashed = actionStart;
                leapUntil = Time.time + 1.25f;
            }
            if (leapPending && (id != ActionId.Snatch || t >= 1.38f || Time.time > leapUntil))
            {
                leapPending = false;
                if (id != ActionId.Stunned && id != ActionId.Stranded)
                {
                    var landing = captive ? captive.transform.position : transform.position;
                    landing.y = water;
                    Splash(landing, 76);
                }
            }
            if (id == ActionId.Stranded && Time.time >= nextDrip)
            {
                float phase = Rules.BeachClock((long)(t * 1000), actionStart) * .001f;
                bool flick = Rules.Kick((long)(phase * 1000)) != 0;
                nextDrip = Time.time + (flick ? .11f : .43f);
                for (int i = 0; i < (flick ? 5 : 1); i++)
                {
                    var joint = flick ? bones[5 + i] : bones[2];
                    var drift = transform.right * (flick ? (i - 2) * .31f : 0);
                    Emit(
                        joint.position + Vector3.up * .08f,
                        drift + Vector3.down * .78f,
                        .041f,
                        .29f,
                        new Color(.72f, .89f, .94f, .66f)
                    );
                }
            }
            if (id == ActionId.Wail && t >= .22f && t < 1.6f && wakeStart != actionStart)
            {
                wakeStart = actionStart;
                Pulse(bones[2].position, water);
            }
            if (Time.time < nextSpray)
                return;
            nextSpray = Time.time + .024f;
            if (id == ActionId.Wail && t > .16f && t < 1.45f && bones[3].position.y < water)
                Emit(
                    bones[3].TransformPoint(0, .072f, .123f),
                    Vector3.up * .83f + transform.forward * .3f,
                    .074f,
                    .65f,
                    Color.white
                );
            if (id != ActionId.Tail || t < .44f || t > 1.08f)
                return;
            if ((tip - old).sqrMagnitude > 4)
                old = tip;
            for (int i = 0; i < 10; i++)
            {
                var pos = Vector3.Lerp(old, tip, i * .1f);
                Emit(
                    pos,
                    Radial(i) * .27f + Vector3.up * (.28f + i * .055f),
                    .05f + .015f * (i % 4),
                    .46f,
                    Color.white
                );
            }
            Emit(tip, transform.forward * .8f, .59f, .54f, new Color(.55f, .81f, .82f, .25f));
            if (t >= Rules.TailImpact * .001f && wakeStart != actionStart && tip.y > water - .82f)
            {
                wakeStart = actionStart;
                tip.y = water;
                Splash(tip, 32);
            }
        }
    }
}
