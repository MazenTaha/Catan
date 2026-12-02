using UnityEditor;
using UnityEngine;
using System.IO;

namespace Catnight.Editor
{
    public sealed class OriginalArtImporter : AssetPostprocessor
    {
        private const string Generated = "com.catnight.game/Runtime/Resources/Generated/";
        private bool IsHero => assetPath.Contains(Generated + "Heroes/");
        private bool IsOriginalArt => IsHero || assetPath.Contains(Generated + "Art/");
        private const string CoastShader = "Packages/com.catnight.game/Runtime/Shaders/CoastVertex.shader";

        public override uint GetVersion() => 6;

        private void OnPreprocessModel()
        {
            if (!IsOriginalArt) return;
            var model = (ModelImporter)assetImporter;
            model.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            model.materialLocation = ModelImporterMaterialLocation.InPrefab;
            model.importCameras = false;
            model.importLights = false;
            bool animatedClip = IsHero && Path.GetFileNameWithoutExtension(assetPath).Contains("_");
            if (!animatedClip) context.DependsOnArtifact(CoastShader);
            model.importAnimation = animatedClip;
            model.importNormals = ModelImporterNormals.Import;
            // The coast cottages get a runtime MeshCollider, which needs the mesh data in the player.
            model.isReadable = Path.GetFileNameWithoutExtension(assetPath) == "CoastalCottage";
            if (!IsHero) return;
            model.animationType = ModelImporterAnimationType.Generic;
            model.preserveHierarchy = true; // Keep the same armature root in mesh and animation-only FBXs.
            model.optimizeGameObjects = false; // Mount/hoof and hand anchors remain addressable.
            if (animatedClip)
            {
                var clips = model.defaultClipAnimations;
                if (clips.Length == 1)
                {
                    clips[0].name = Path.GetFileNameWithoutExtension(assetPath);
                    clips[0].loopTime = true;
                    model.clipAnimations = clips;
                }
            }
        }

        private void OnPostprocessMaterial(Material material)
        {
            if (!IsOriginalArt) return;
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(CoastShader);
            if (shader == null) return;
            // Original Blender meshes carry painted vertex colors; stock Lit ignores them.
            material.shader = shader;
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Cull", material.name.Contains("Leaf") || material.name.StartsWith("Hair") ? 0 : 2);
            if (IsHero)
            {
                bool metal = material.name.StartsWith("Steel") || material.name.StartsWith("Metal");
                bool coat = material.name.StartsWith("Coat");
                material.SetFloat("_Specular", metal ? .48f : coat ? .24f : .08f);
                material.SetFloat("_Gloss", metal ? .62f : coat ? .34f : .24f);
            }
        }

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (string path in imported)
            {
                if (!path.EndsWith("CatnightRulesUnity.dll")) continue;
                if (!(AssetImporter.GetAtPath(path) is PluginImporter plugin)) continue;
                if (!plugin.GetCompatibleWithAnyPlatform() && plugin.GetCompatibleWithPlatform(BuildTarget.StandaloneWindows64)) continue;
                plugin.SetCompatibleWithAnyPlatform(false);
                plugin.SetCompatibleWithEditor(true);
                plugin.SetEditorData("CPU", "x86_64");
                plugin.SetEditorData("OS", "Windows");
                plugin.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows64, true);
                plugin.SetPlatformData(BuildTarget.StandaloneWindows64, "CPU", "x86_64");
                plugin.SaveAndReimport();
            }
        }
    }
}
