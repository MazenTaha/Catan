using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace ProjectBootstrap
{
    // Installs Catnight's package set through the Package Manager in batch mode (no -quit: UPM is async).
    // glTFast imports the original Blender board models (GLB) with vertex colours and leaf cut-outs.
    public static class PackageInstaller
    {
        static readonly string[] PackagesToAdd = { "com.unity.cloud.gltfast" };
        const double TimeoutSeconds = 600;
        static AddAndRemoveRequest request;
        static double deadline;

        public static void Install()
        {
            Debug.Log("[PackageInstaller] Adding: " + string.Join(", ", PackagesToAdd));
            request = Client.AddAndRemove(packagesToAdd: PackagesToAdd);
            deadline = EditorApplication.timeSinceStartup + TimeoutSeconds;
            EditorApplication.update += Poll;
        }

        static void Poll()
        {
            if (request == null) return;
            if (!request.IsCompleted)
            {
                if (EditorApplication.timeSinceStartup > deadline)
                {
                    EditorApplication.update -= Poll;
                    Debug.LogError("[PackageInstaller] Timed out waiting for UPM.");
                    EditorApplication.Exit(2);
                }
                return;
            }
            EditorApplication.update -= Poll;
            if (request.Status == StatusCode.Success)
            {
                Debug.Log("[PackageInstaller] Resolved: " + string.Join(", ", request.Result.Where(p => p.name.Contains("gltf") || p.name.Contains("pipeline")).Select(p => p.name + "@" + p.version)));
                EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError("[PackageInstaller] Failed: " + request.Error?.message);
                EditorApplication.Exit(1);
            }
        }
    }
}
