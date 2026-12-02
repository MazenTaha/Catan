using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Catnight.Editor
{
    public static class HeroArtAudit
    {
        private const string Root = "Packages/com.catnight.game/Runtime/Resources/Generated/Heroes/";

        [MenuItem("Catnight/Check imported character rigs")]
        public static void Run()
        {
            var output = new List<string>();
            Check("Knight", new[] { "Idle", "Walk", "Run", "CrouchIdle", "CrouchWalk", "RideIdle", "RideWalk", "RideGallop" }, output);
            Check("Horse", new[] { "Idle", "Walk", "Gallop" }, output);
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Saved/hero-art-audit.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllLines(path, output);
            Debug.Log(string.Join("\n", output));
        }

        private static void Check(string name, string[] clipNames, List<string> output)
        {
            string folder = Root + name + "/";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(folder + name + ".fbx");
            if (model == null) throw new InvalidOperationException("Stage the original " + name + " FBX first.");
            var skins = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (skins.Length == 0 || skins.Any(x => x.bones.Length == 0)) throw new InvalidOperationException(name + " lost its skin or bones.");
            var parts = model.GetComponentsInChildren<Transform>(true);
            if (name == "Knight" && parts.Any(x => x.name.IndexOf("cape", StringComparison.OrdinalIgnoreCase) >= 0))
                throw new InvalidOperationException("The knight import reintroduced a cape.");
            var paths = new HashSet<string>(parts.Select(x => AnimationUtility.CalculateTransformPath(x, model.transform)));
            output.Add($"{name}: {skins.Sum(x => x.bones.Length)} skin bindings, {skins.Length} skinned mesh(es)");

            foreach (var clipName in clipNames)
            {
                string path = folder + name + "_" + clipName + ".fbx";
                var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__preview__", StringComparison.Ordinal));
                if (clip == null || clip.length <= 0) throw new InvalidOperationException("Missing animation: " + path);
                var bindings = AnimationUtility.GetCurveBindings(clip).Select(x => x.path).Distinct().ToArray();
                var unresolved = bindings.Where(x => !paths.Contains(x)).ToArray();
                if (bindings.Length < 3 || unresolved.Length > 0)
                    throw new InvalidOperationException($"{name} {clipName} cannot bind to the imported skeleton: {string.Join(", ", unresolved)}");
                output.Add($"  {clipName}: {clip.length:F3}s, {bindings.Length} animated paths");
            }
        }
    }
}
