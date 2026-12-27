using System.IO;
using UnityEngine;

namespace Siren
{
    internal sealed partial class Rig : MonoBehaviour
    {
        Transform[] bones;
        Mesh mesh;
        readonly Mesh[] shells = new Mesh[2];
        Texture2D texture;
        Material material;
        private readonly SirenAudio audio = new SirenAudio();
        internal long actionStart;
        Vector3[][] positions = new Vector3[4][];
        Quaternion[][,] poses = new Quaternion[4][,];
        ActionId previousPose;
        Quaternion[] songExit;
        Vector3 songRoot;
        float exitElapsed = 1;

        void BeginSongExit(ActionId id)
        {
            if (previousPose == ActionId.Song && id != ActionId.Song)
            {
                songExit ??= new Quaternion[bones.Length];
                for (int i = 0; i < bones.Length; i++)
                    songExit[i] = bones[i].localRotation;
                songRoot = bones[0].localPosition;
                exitElapsed = 0;
            }
            previousPose = id;
        }

        void BlendSongExit(ActionId id)
        {
            if (exitElapsed >= 1)
                return;
            if (id == ActionId.Death || id == ActionId.Stranded || id == ActionId.Song)
            {
                exitElapsed = 1;
                return;
            }
            // Fold into the swim stroke. Keep the start of a follow-up attack readable.
            float duration = id == ActionId.Swim || id == ActionId.Wait ? .42f : .14f;
            float weight = Rules.Smooth(exitElapsed);
            bones[0].localPosition = Vector3.Lerp(songRoot, bones[0].localPosition, weight);
            for (int i = 0; i < bones.Length; i++)
                bones[i].localRotation = Quaternion.Slerp(
                    songExit[i],
                    bones[i].localRotation,
                    weight
                );
            exitElapsed += Time.deltaTime / duration;
        }

        internal Vector3 HeadOffset() => bones[3].TransformPoint(0, .15f, 0) - transform.position;

        internal void Sample(ActionId id, float time, long kissTime, long cryTime)
        {
            if (!enabled)
                return;
            bool reaching = id == ActionId.RailSong;
            if (reaching)
                id = ActionId.Song;
            float elapsed = time;
            int index =
                id == ActionId.Wail ? (int)ActionId.Song
                : id >= ActionId.Rock ? (int)ActionId.Dive
                : (int)id;
            if (
                id == ActionId.Snatch
                || id == ActionId.Net
                || id == ActionId.Swipe
                || id == ActionId.Evade
            )
                index = (int)ActionId.Swim;
            if (id == ActionId.Wait || id == ActionId.Rock || id == ActionId.Tail)
                time = 0;
            if (index < 0 || index >= 4)
                return;
            var voice = audio.Voice;
            if (id == ActionId.Haul && bankHaul && previousPose == ActionId.Stranded)
                RememberBankPose();
            BeginSongExit(id);
            audio.UpdateSound(id, elapsed, kissTime, cryTime, actionStart, caught && netTarget);
            hauling = id == ActionId.Haul;
            holding = (id == ActionId.Dive || hauling) && captive;
            holdTime = elapsed;
            if (id == ActionId.Dive)
                time = Mathf.Max(0, (time - 2.04f) / .6f);
            // Use the local playback clock for the sung vowels.
            if (id == ActionId.Song && voice && voice.isPlaying && voice.clip)
                time = voice.timeSamples / (float)voice.clip.frequency;
            var offsets = positions[index];
            var rotations = poses[index];
            float frame = 30 * (id == ActionId.Swim ? time % 1.6f : time);
            frame = Mathf.Clamp(frame, 0, offsets.Length - 1);
            int k = Mathf.Min(offsets.Length - 2, (int)frame);
            bones[0].localPosition = Vector3.Lerp(offsets[k], offsets[k + 1], frame - k);
            for (int j = 0; j < bones.Length; j++)
                bones[j].localRotation = Quaternion.Slerp(
                    rotations[k, j],
                    rotations[k + 1, j],
                    frame - k
                );
            if (id == ActionId.Rock && rail)
                Hold(elapsed);
            if (reaching && rail)
                Reach(elapsed);
            if (id == ActionId.Tail)
                Lash(elapsed <= .74f ? elapsed * .54f / .74f : elapsed - .2f);
            if (id == ActionId.Stranded)
                Beached(elapsed);
            if (id == ActionId.Stunned)
            {
                float recoil = Rules.Smooth(elapsed / .13f) * Rules.Smooth((1.6f - elapsed) / .6f);
                bones[0].localRotation = Quaternion.Euler(-33 * recoil, 0, 18 * recoil);
                bones[3].localRotation = Quaternion.Euler(
                    (elapsed < .25f ? -22 : 24) * recoil,
                    0,
                    0
                );
                for (int i = 10; i <= 13; i += 3)
                    bones[i].localRotation = Quaternion.Euler(
                        -22,
                        0,
                        (i == 10 ? -1 : 1) * 56 * recoil
                    );
            }
            if (id == ActionId.Snatch || snatchWeight > 0)
                BlendSnatch(id, elapsed);
            if (id == ActionId.Wait)
                bones[0].localPosition += Vector3.up * (.025f * Mathf.Sin(2 * elapsed));
            if (eyesLit || id == ActionId.Wail)
            {
                eyesLit = id == ActionId.Wail;
                if (material && material.HasProperty("_EmissionColor"))
                    material.SetColor(
                        "_EmissionColor",
                        Color.white
                            * (
                                .32f
                                + (
                                    eyesLit
                                        ? 3
                                            * Rules.Smooth(elapsed / .24f)
                                            * Rules.Smooth((2.1f - elapsed) / .65f)
                                        : 0
                                )
                            )
                    );
            }
            if (id == ActionId.Wail)
            {
                bones[3].localRotation *= Quaternion.Euler(
                    -38 * Rules.Smooth(elapsed / .22f) * Rules.Smooth((2 - elapsed) / .8f),
                    0,
                    0
                );
                float spread = Rules.Smooth(elapsed / .34f) * Rules.Smooth((2.1f - elapsed) / .55f);
                for (int i = 10; i <= 13; i += 3)
                    bones[i].localRotation = Quaternion.Slerp(
                        bones[i].localRotation,
                        Quaternion.Euler(-14, 0, (i == 10 ? -1 : 1) * 72),
                        spread
                    );
                bones[16].localRotation = Quaternion.Euler(
                    18 * Mathf.Clamp01((2 - elapsed) * 2),
                    0,
                    0
                );
            }
            if (
                id == ActionId.Swim
                || id == ActionId.Wait
                || id == ActionId.Song && !reaching
                || id == ActionId.Net
            )
            {
                float lift =
                    id == ActionId.Song ? Rules.Smooth(elapsed / .55f)
                    : id == ActionId.Net
                        ? Rules.Smooth(elapsed / .43f) * Rules.Smooth((1.85f - elapsed) / .65f)
                    : 0;
                float water = Siren.Water(GetComponent<Character>());
                float drop = Mathf.Clamp(bones[2].position.y - water + .14f, 0, .62f) * (1 - lift);
                bones[0].position -= Vector3.up * drop;
            }
            if (id == ActionId.Swim)
                WatchPrey();
            else
                lureBlend = 0;
            if (id == ActionId.Swipe)
                Claw(elapsed);
            BlendSongExit(id);
            WaterEffects(id, elapsed);
            CastNet(id, elapsed);
        }

        void Beached(float t)
        {
            float clock = Rules.BeachClock((long)(t * 1000), actionStart) * .001f;
            float phase = clock % 3.8f;
            if (phase >= 1.6f)
                phase -= 1.6f;
            float coil = Rules.Smooth(phase / .15f) * Rules.Smooth((.32f - phase) / .17f);
            float lift = Rules.Smooth((phase - .16f) / .19f) * Rules.Smooth((.62f - phase) / .27f);
            float land = Rules.Smooth((phase - .47f) / .14f) * Rules.Smooth((.92f - phase) / .31f);
            float burst = Rules.Flop(clock);
            float beat = burst * Mathf.Sin(14 * phase);
            float sigh = Mathf.Sin(3.8f * t);
            var root = bones[0];
            root.localPosition = new Vector3(
                0,
                .29f + .12f * lift - .055f * land + .016f * sigh,
                0
            );
            root.localRotation = Quaternion.Euler(0, 13 * beat, -78 + 19 * lift - 8 * land);
            bones[1].localRotation = Quaternion.Euler(9 + 20 * coil - 16 * lift, 0, 6 + 8 * beat);
            bones[2].localRotation = Quaternion.Euler(12 + 4 * sigh - 14 * lift + 12 * land, 0, 8);
            bones[3].localRotation = Quaternion.Euler(
                24 + 5 * sigh - 32 * lift + 13 * land,
                -14 + 14 * beat,
                -12
            );
            for (int i = 4; i <= 9; i++)
            {
                float wave = burst * Mathf.Sin(14 * phase - .68f * (i - 4)) + coil - .65f * lift;
                bones[i].localRotation = Quaternion.Euler(-6 + wave * 24, 0, -7 - 15 * wave);
            }
            // The lower arm rests alongside the cheek. The upper palm braces against the ground.
            var face = transform.rotation;
            var palm = face * Quaternion.Euler(-90, 0, 0);
            for (int i = 10; i <= 13; i += 3)
            {
                var shoulder = transform.InverseTransformPoint(bones[i].position);
                bool lower = i == 13;
                var support = new Vector3(
                    shoulder.x + (lower ? .16f : -.17f),
                    (lower ? .075f : .10f) + .12f * lift - .055f * land,
                    shoulder.z + (lower ? .39f : .23f) + .1f * beat + .08f * land
                );
                Arm(
                    i,
                    transform.TransformPoint(support),
                    face,
                    palm,
                    face * (lower ? new Vector3(-1, .16f, 0) : new Vector3(-1, .4f, -.2f))
                );
            }
        }

        static Vector3 Vec(BinaryReader r) =>
            new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

        void Set(string key, float value)
        {
            if (material.HasProperty(key))
                material.SetFloat(key, value);
        }

        static bool missingSprite;

        static Shader creatureShader;

        // Valheim loads creature shaders from bundles. Shader.Find can miss those assets.
        static Shader CreatureShader()
        {
            if (creatureShader)
                return creatureShader;
            if (!ZNetScene.instance)
                return null;
            foreach (var name in new[] { "Boar", "Deer", "Troll" })
            {
                var prefab = ZNetScene.instance.GetPrefab(name);
                if (!prefab)
                    continue;
                foreach (var skin in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var source = skin.sharedMaterial;
                    if (source && source.shader && source.shader.isSupported && source.HasProperty("_MainTex"))
                        return creatureShader = source.shader;
                }
            }
            return null;
        }

        static Shader SupportedShader(string name)
        {
            var shader = Shader.Find(name);
            return shader && shader.isSupported ? shader : null;
        }

        static Shader EffectShader()
        {
            if (missingSprite)
                return null;
            var shader = SupportedShader("Sprites/Default");
            if (!shader)
            {
                missingSprite = true;
                Plugin.Log.LogWarning(
                    "Sprites/Default unavailable. Net strands and water particles disabled."
                );
            }
            return shader;
        }

        void Awake()
        {
            using var packed = typeof(Siren).Assembly.GetManifestResourceStream("Siren");
            using var unpack = new System.IO.Compression.GZipStream(
                packed,
                System.IO.Compression.CompressionMode.Decompress
            );
            using var r = new BinaryReader(new BufferedStream(unpack, 65536));
            int n = r.ReadInt32(),
                count = r.ReadInt32(),
                joints = r.ReadInt32();
            int left = r.ReadInt32(),
                right = r.ReadInt32();
            var actor = new GameObject("SirenRig");
            actor.transform.SetParent(transform, false);
            var renderer = actor.AddComponent<SkinnedMeshRenderer>();
            var v = new Vector3[n];
            var normals = new Vector3[n];
            var uv = new Vector2[n];
            var weights = new BoneWeight[n];
            for (int i = 0; i < n; i++)
                v[i] = Vec(r);
            for (int i = 0; i < n; i++)
                normals[i] = Vec(r);
            for (int i = 0; i < n; i++)
                uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
            texture = new Texture2D(512, 512, TextureFormat.RGB24, false)
            {
                filterMode = FilterMode.Bilinear,
            };
            var atlas = r.ReadBytes(512 * 512 * 3);
            glow = new Texture2D(512, 512, TextureFormat.RGB24, false);
            glow.LoadRawTextureData(Illuminate(atlas));
            glow.Apply(false, true);
            texture.LoadRawTextureData(atlas);
            texture.Apply();
            for (int i = 0; i < n; i++)
            {
                weights[i].boneIndex0 = r.ReadInt32();
                weights[i].boneIndex1 = r.ReadInt32();
            }
            for (int i = 0; i < n; i++)
            {
                weights[i].weight0 = r.ReadSingle();
                weights[i].weight1 = r.ReadSingle();
            }
            var indices = new int[count - left - right];
            for (int i = 0; i < indices.Length; i++)
                indices[i] = r.ReadInt32();
            var faces = new[] { new int[left], new int[right] };
            foreach (var face in faces)
                for (int i = 0; i < face.Length; i++)
                    face[i] = r.ReadInt32();
            bones = new Transform[joints];
            var bind = new Matrix4x4[joints];
            for (int i = 0; i < joints; i++)
            {
                int parent = r.ReadInt32();
                bones[i] = new GameObject("Joint" + i).transform;
                bones[i].SetParent(parent < 0 ? actor.transform : bones[parent], false);
                bones[i].localPosition = Vec(r);
                bind[i] = bones[i].worldToLocalMatrix * actor.transform.localToWorldMatrix;
            }
            mesh = new Mesh
            {
                vertices = v,
                normals = normals,
                uv = uv,
                triangles = indices,
                boneWeights = weights,
                bindposes = bind,
            };
            var colors = new Color32[n];
            for (int i = 0; i < n; i++)
                colors[i] = new Color32(255, 255, 255, 255);
            mesh.colors32 = colors;
            mesh.RecalculateBounds();
            renderer.bones = bones;
            renderer.rootBone = bones[0];
            renderer.sharedMesh = mesh;
            renderer.updateWhenOffscreen = true;
            renderer.localBounds = new Bounds(Vector3.zero, new Vector3(4, 5, 5));
            renderer.quality = SkinQuality.Bone2;
            renderer.allowOcclusionWhenDynamic = false;
            var native = CreatureShader();
            var shader =
                native
                ?? SupportedShader("Standard")
                ?? SupportedShader("Custom/Creature")
                ?? SupportedShader("Unlit/Texture");
            if (!shader)
            {
                Plugin.Log.LogError(
                    $"No compatible Siren mesh shader on {SystemInfo.graphicsDeviceType}."
                );
                // Keep sampling poses and audio even when no mesh material can be rendered.
                renderer.enabled = false;
            }
            else
            {
                if (!native)
                    Plugin.Log.LogWarning("Creature shader unavailable, using " + shader.name);
                material = new Material(shader) { mainTexture = texture, renderQueue = 2000 };
                material.SetOverrideTag("RenderType", "Opaque");
                foreach (
                    string k in new[]
                    {
                        "_ALPHATEST_ON",
                        "_ALPHABLEND_ON",
                        "_ALPHAPREMULTIPLY_ON",
                        "_NORMALMAP",
                    }
                )
                    material.DisableKeyword(k);
                foreach (string k in new[] { "_Color", "_SkinColor", "_TintColor" })
                    if (material.HasProperty(k))
                        material.SetColor(k, Color.white);
                Set("_Mode", 0);
                Set("_ZWrite", 1);
                Set("_SrcBlend", 1);
                Set("_DstBlend", 0);
                Set("_Cull", 0);
                Set("_Cutoff", 0);
                Set("_Glossiness", .56f);
                Set("_Smoothness", .56f);
                Set("_Metallic", 0);
                Set("_Emission", 0);
                Set("_Fade", 1);
                Plugin.Log.LogDebug(
                    $"Siren material {shader.name} API {SystemInfo.graphicsDeviceType} vertices {n} triangles {count / 3}"
                );
                renderer.sharedMaterial = material;
                LightEyes();
            }
            // Each valve is a solid accessory, locked to the chest in bind space.
            const int chest = 2;
            for (int side = 0; side < 2; side++)
            {
                var shell = new GameObject(side == 0 ? "Left scallop" : "Right scallop");
                shell.transform.SetParent(bones[chest], false);
                int[] face = faces[side];
                var vertices = new Vector3[face.Length];
                var directions = new Vector3[face.Length];
                var coords = new Vector2[face.Length];
                var tint = new Color32[face.Length];
                for (int i = 0; i < face.Length; i++)
                {
                    int k = face[i];
                    vertices[i] = bind[chest].MultiplyPoint3x4(v[k]);
                    directions[i] = bind[chest].MultiplyVector(normals[k]).normalized;
                    coords[i] = uv[k];
                    tint[i] = colors[k];
                    face[i] = i;
                }
                shells[side] = new Mesh
                {
                    vertices = vertices,
                    normals = directions,
                    uv = coords,
                    colors32 = tint,
                    triangles = face,
                };
                shell.AddComponent<MeshFilter>().sharedMesh = shells[side];
                if (material)
                    shell.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
            for (int clip = 0; clip < 4; clip++)
            {
                int frames = r.ReadInt32();
                var offsets = positions[clip] = new Vector3[frames];
                var rotations = poses[clip] = new Quaternion[frames, joints];
                for (int i = 0; i < frames; i++)
                    offsets[i] = Vec(r);
                for (int i = 0; i < frames; i++)
                for (int j = 0; j < joints; j++)
                    rotations[i, j] = new Quaternion(
                        r.ReadSingle(),
                        r.ReadSingle(),
                        r.ReadSingle(),
                        r.ReadSingle()
                    );
            }
            audio.CreateSources(actor);
        }

        void OnDestroy()
        {
            foreach (var shell in shells)
                if (shell)
                    Destroy(shell);
            Destroy(mesh);
            Destroy(texture);
            Destroy(glow);
            Destroy(material);
            if (twine)
                Destroy(twine);
            if (foam)
                Destroy(foam);
            if (dot)
                Destroy(dot);
            audio.ReleaseSources();
        }
    }
}
