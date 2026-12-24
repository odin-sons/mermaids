using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;

namespace Siren
{
    internal static class RewardModels
    {
        static readonly List<Object> Assets = new List<Object>();
        const int WornNecklace = 2;
        static readonly Mesh[] Models = new Mesh[WornNecklace + 1];
        static readonly Texture2D[] Palettes = new Texture2D[2];
        static readonly Material[] Materials = new Material[2];
        static readonly Sprite[] Icons = new Sprite[2];

        static T Keep<T>(T asset)
            where T : Object
        {
            Assets.Add(asset);
            return asset;
        }

        // Each triangle has one sampled atlas colour. Point filtering keeps the low-poly facets sharp.
        internal static void Load()
        {
            bool headless = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null;
            using var stream = typeof(RewardModels).Assembly.GetManifestResourceStream(
                "Siren.Rewards"
            );
            using var gzip = new GZipStream(stream, CompressionMode.Decompress);
            using var reader = new BinaryReader(gzip);
            for (int i = 0; i < Models.Length; i++)
            {
                int count = reader.ReadInt32();
                if (count < 1 || count > 21845)
                    throw new InvalidDataException("Invalid reward mesh");
                var vertices = new Vector3[count * 3];
                var indices = new int[vertices.Length];
                var uv = new Vector2[vertices.Length];
                // The fitted mesh reuses the dropped necklace's face palette, plus a gold cord.
                bool fitted = i == WornNecklace;
                int paletteFaces = fitted ? Models[i - 1].vertexCount / 3 : count;
                int rows = (paletteFaces + 255) / 256;
                for (int j = 0; j < vertices.Length; j++)
                {
                    vertices[j] = new Vector3(
                        reader.ReadSingle(),
                        reader.ReadSingle(),
                        reader.ReadSingle()
                    );
                    indices[j] = j;
                    int face = j / 3;
                    if (face >= paletteFaces)
                        face = 48; // First gold bead.
                    uv[j] = new Vector2((face % 256 + .5f) / 256, (face / 256 + .5f) / rows);
                }
                var mesh = Models[i] = Keep(
                    new Mesh
                    {
                        vertices = vertices,
                        triangles = indices,
                        uv = uv,
                    }
                );
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                if (fitted)
                    continue;
                if (headless)
                {
                    // Headless peers need identical collision bounds but no palette or icon.
                    reader.ReadBytes(count * 3 + 128 * 128 * 4);
                    continue;
                }
                var palette = Palettes[i] = Keep(
                    new Texture2D(256, rows, TextureFormat.RGB24, false)
                    {
                        filterMode = FilterMode.Point,
                    }
                );
                byte[] colors = reader.ReadBytes(count * 3);
                System.Array.Resize(ref colors, 256 * rows * 3);
                palette.LoadRawTextureData(colors);
                palette.Apply(false, true);
                var shader = Shader.Find("Standard");
                if (!shader || !shader.isSupported)
                    shader = Shader.Find("Unlit/Texture");
                if (shader && shader.isSupported)
                    Materials[i] = Keep(new Material(shader) { mainTexture = palette });
                var icon = Keep(
                    new Texture2D(128, 128, TextureFormat.RGBA32, false)
                    {
                        wrapMode = TextureWrapMode.Clamp,
                    }
                );
                icon.LoadRawTextureData(reader.ReadBytes(128 * 128 * 4));
                icon.Apply(false, true);
                Icons[i] = Keep(
                    Sprite.Create(
                        icon,
                        new Rect(0, 0, 128, 128),
                        new Vector2(.5f, .5f),
                        100,
                        0,
                        SpriteMeshType.FullRect
                    )
                );
            }
        }

        internal static void Apply(GameObject item, int index, ItemDrop.ItemData.SharedData data)
        {
            var mesh = Models[index];
            if (!mesh)
                return;
            if (Icons[index])
                data.m_icons = new[] { Icons[index] };
            var attach = item.transform.Find("attach");
            if (!attach)
                return;
            var original = attach.GetComponentInChildren<MeshRenderer>(true);
            if (
                !original
                || !original.TryGetComponent<MeshFilter>(out var filter)
                || !original.TryGetComponent<BoxCollider>(out var box)
            )
                return;
            var material = Materials[index];
            if (
                !material
                && Palettes[index]
                && original.sharedMaterial
                && original.sharedMaterial.shader
                && original.sharedMaterial.shader.isSupported
            )
            {
                material = Materials[index] = Keep(
                    new Material(original.sharedMaterial) { mainTexture = Palettes[index] }
                );
            }
            // The vanilla mesh node also carries the only collider used by terrain and pickup.
            original.transform.localScale = Vector3.one;
            original.transform.localPosition = Vector3.zero;
            original.transform.localRotation = Quaternion.identity;
            filter.sharedMesh = mesh;
            if (material)
                original.sharedMaterial = material;
            box.center = mesh.bounds.center;
            box.size = Vector3.Max(mesh.bounds.size, Vector3.one * .06f);
            attach.GetComponent<LODGroup>()?.RecalculateBounds();
            if (data.m_itemType == ItemDrop.ItemData.ItemType.Trinket && Models[WornNecklace])
            {
                // Valheim activates this branch only on the equipped player's upper spine.
                var worn = new GameObject("attach_Spine2");
                worn.SetActive(false);
                worn.transform.SetParent(item.transform, false);
                worn.AddComponent<MeshFilter>().sharedMesh = Models[WornNecklace];
                worn.AddComponent<MeshRenderer>().sharedMaterial = original.sharedMaterial;
            }
        }

        internal static void Cleanup()
        {
            foreach (var asset in Assets)
                if (asset)
                    Object.Destroy(asset);
            Assets.Clear();
        }
    }
}
