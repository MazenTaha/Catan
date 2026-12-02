using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Catnight.Editor
{
    public static class Bootstrap
    {
        [MenuItem("Catnight/Create playable table")]
        public static void CreateTable()
        {
            const string path = "Assets/Catnight/Table.unity";
            if (!AssetDatabase.IsValidFolder("Assets/Catnight")) AssetDatabase.CreateFolder("Assets", "Catnight");
            if (File.Exists(path))
            {
                // Regeneration is deliberately explicit; don't overwrite an artist's scene.
                EditorSceneManager.OpenScene(path);
            }
            else
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("Catnight", typeof(CatnightApp));
                EditorSceneManager.SaveScene(scene, path);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
            PlayerSettings.companyName = "Catnight";
            PlayerSettings.productName = "Catnight";
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard);
            ConfigureTableRenderer();
            EnsureTableSurface();
            AssetDatabase.SaveAssets();
        }

        private static void EnsureTableSurface()
        {
            // A serialized material keeps the shader in player builds after model migration.
            const string folder = "Assets/Catnight/Resources";
            const string path = folder + "/TableSurface.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Catnight", "Resources");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("The project must have URP to create the table surface.");
            AssetDatabase.CreateAsset(new Material(shader) { name = "Table surface" }, path);
        }

        private static void ConfigureTableRenderer()
        {
            var asset = AssetDatabase.LoadMainAssetAtPath("Assets/Settings/PC_Renderer.asset");
            if (asset == null) return;
            foreach (var subAsset in AssetDatabase.LoadAllAssetsAtPath("Assets/Settings/PC_Renderer.asset"))
            {
                if (subAsset.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                var feature = new SerializedObject(subAsset);
                feature.FindProperty("m_Active").boolValue = false;
                feature.ApplyModifiedPropertiesWithoutUndo();
            }
            var renderer = new SerializedObject(asset);
            renderer.FindProperty("postProcessData").objectReferenceValue = null;
            renderer.FindProperty("m_RenderingMode").intValue = 0; // Forward. The table uses one light.
            renderer.ApplyModifiedPropertiesWithoutUndo();
        }

        [MenuItem("Catnight/Build Windows player")]
        public static void BuildWindows()
        {
            CreateTable();
            StageYarnPlayerDependency();
            // This workstation's DX11 shader compiler failed on the stock URP shaders.
            var windows = BuildTarget.StandaloneWindows64;
            PlayerSettings.SetUseDefaultGraphicsAPIs(windows, false);
            PlayerSettings.SetGraphicsAPIs(windows, new[] { UnityEngine.Rendering.GraphicsDeviceType.Vulkan });
            string variant = Environment.GetEnvironmentVariable("CATNIGHT_BUILD_NAME") ?? "Windows";
            if (!System.Text.RegularExpressions.Regex.IsMatch(variant, "^[A-Za-z0-9_-]{1,32}$")) throw new InvalidOperationException("Invalid Catnight build name.");
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds", variant));
            Directory.CreateDirectory(root);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Catnight/Table.unity" },
                locationPathName = Path.Combine(root, "Catnight.exe"),
                target = windows,
                options = BuildOptions.Development
            });
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new InvalidOperationException("Windows player build failed: " + report.summary.result);
        }

        private static void StageYarnPlayerDependency()
        {
            // Yarn's importer excludes this dependency on Unity 6, but the Windows Mono linker still needs it.
            var yarn = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/dev.yarnspinner.unity/package.json");
            if (yarn == null || yarn.version != "3.3.2") return;
            const string library = "System.Runtime.CompilerServices.Unsafe.dll";
            const string directory = "Assets/GeneratedDependencies/Yarn";
            string destination = directory + "/" + library;
            Directory.CreateDirectory(directory);
            if (!File.Exists(destination))
            {
                File.Copy(Path.Combine(yarn.resolvedPath, "Runtime", "DLLs", library), destination);
                File.Copy(Path.Combine(yarn.resolvedPath, "Third-Party Notices.txt"), directory + "/Third-Party Notices.txt", true);
                AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceSynchronousImport);
            }
            var importer = (PluginImporter)AssetImporter.GetAtPath(destination);
            if (!importer.GetCompatibleWithAnyPlatform() && !importer.GetCompatibleWithEditor() && importer.GetCompatibleWithPlatform(BuildTarget.StandaloneWindows64)) return;
            importer.SetCompatibleWithAnyPlatform(false);
            importer.SetCompatibleWithEditor(false);
            importer.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows, false);
            importer.SetCompatibleWithPlatform(BuildTarget.StandaloneLinux64, false);
            importer.SetCompatibleWithPlatform(BuildTarget.StandaloneOSX, false);
            importer.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows64, true);
            importer.SaveAndReimport();
        }
    }
}
