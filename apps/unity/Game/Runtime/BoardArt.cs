using System.Collections.Generic;
using UnityEngine;

namespace Catnight
{
    // The original Blender board models (the web game's GLB families, imported by glTFast) placed the
    // way the Unreal table places them: scaled to a height or footprint, standing on their lowest point.
    public sealed class BoardArt
    {
        private readonly Dictionary<string, GameObject> families = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, Transform> models = new Dictionary<string, Transform>();
        private static readonly int BaseColorFactor = Shader.PropertyToID("baseColorFactor");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public bool Has(string family, string name) => Model(family, name) != null;

        private Transform Model(string family, string name)
        {
            string key = family + "/" + name;
            if (models.TryGetValue(key, out var cached)) return cached;
            if (!families.TryGetValue(family, out var root))
            {
                root = Resources.Load<GameObject>("Generated/Board/" + family);
                families[family] = root;
                if (root != null) FilterMiniatureTextures(root);
            }
            Transform found = null;
            if (root != null)
                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                    if (child.name == name && child.GetComponent<MeshFilter>() != null) { found = child; break; }
            models[key] = found;
            return found;
        }

        private static void FilterMiniatureTextures(GameObject root)
        {
            var materials = new HashSet<Material>();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                foreach (var material in renderer.sharedMaterials)
                {
                    if (material == null || !materials.Add(material)) continue;
                    foreach (string property in material.GetTexturePropertyNames())
                    {
                        if (!(material.GetTexture(property) is Texture2D texture) || texture.mipmapCount <= 1) continue;
                        texture.filterMode = FilterMode.Trilinear;
                        texture.anisoLevel = Mathf.Max(texture.anisoLevel, 8);
                    }
                }
        }

        /// <summary>Places a model with its height (or, for a footprint, its widest side) equal to size.</summary>
        public GameObject Place(string family, string name, Transform parent, Vector3 basePosition, float yaw, float size, bool footprint)
        {
            var source = Model(family, name);
            if (source == null) return null;
            Bounds bounds = source.GetComponent<MeshFilter>().sharedMesh.bounds;
            float measure = footprint ? Mathf.Max(bounds.size.x, bounds.size.z) : bounds.size.y;
            float scale = measure > 1e-4f ? size / measure : 1f;
            var rotation = Quaternion.Euler(0, yaw, 0);
            var pivot = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            var item = Object.Instantiate(source.gameObject, parent, false);
            item.name = name;
            foreach (Transform child in item.transform) Object.Destroy(child.gameObject);
            item.transform.localRotation = rotation;
            item.transform.localScale = Vector3.one * scale;
            item.transform.localPosition = basePosition - rotation * (pivot * scale);
            return item;
        }

        /// <summary>Paints the model's Owner_ material slots (ridge caps, sails, banners) in a player colour.</summary>
        public static void PaintOwner(GameObject item, Color color)
        {
            if (item == null) return;
            var renderer = item.GetComponent<Renderer>();
            if (renderer == null) return;
            var shared = renderer.sharedMaterials;
            for (int i = 0; i < shared.Length; i++)
            {
                if (shared[i] == null || !shared[i].name.StartsWith("Owner")) continue;
                var block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block, i);
                block.SetColor(BaseColorFactor, color);
                block.SetColor(BaseColor, color);
                renderer.SetPropertyBlock(block, i);
            }
        }
    }
}
