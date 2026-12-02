using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

// Bootstrap through Unity's Package Manager API when a registry cannot supply Pipeline.
// Runs only with an explicit local request file; never installs on ordinary project open.
[InitializeOnLoad]
public static class CatnightPackageSetup
{
    private static AddAndRemoveRequest request;
    private static double deadline;
    private static string Flag => Path.GetFullPath(Path.Combine(Application.dataPath, "../.catnight-bootstrap"));
    static CatnightPackageSetup() { EditorApplication.update += Tick; }

    [MenuItem("Catnight/Install requested integrations")]
    public static void Begin() { File.WriteAllText(Flag, "requested"); SessionState.SetBool("Catnight.BootstrapStarted", false); }

    [MenuItem("Catnight/Import Mirror middleware")]
    public static void ImportMirror()
    {
        string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Saved/Mirror-96.11.6-core.unitypackage"));
        if (!File.Exists(path)) throw new FileNotFoundException("Prepare the verified Mirror middleware package first.", path);
        AssetDatabase.ImportPackage(path, false);
    }

    private static void Tick()
    {
        if (request != null)
        {
            if (!request.IsCompleted)
            {
                if (EditorApplication.timeSinceStartup > deadline)
                {
                    request = null;
                    Debug.LogError("Catnight package setup timed out. Check the package connection before retrying.");
                }
                return;
            }
            if (request.Status == StatusCode.Success)
            {
                File.Delete(Flag);
                Debug.Log("Catnight integrations resolved: " + string.Join(", ", request.Result.Select(p => p.name + "@" + p.version)));
            }
            else Debug.LogError("Catnight package setup failed: " + request.Error.message);
            request = null;
            return;
        }
        if (!File.Exists(Flag) || SessionState.GetBool("Catnight.BootstrapStarted", false) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        SessionState.SetBool("Catnight.BootstrapStarted", true);
        deadline = EditorApplication.timeSinceStartup + 600;
        request = Client.AddAndRemove(new[]
        {
            "file:../../Game",
            "https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#v10.3.0",
            "https://github.com/YarnSpinnerTool/YarnSpinner-Unity.git#v3.3.2"
        }, Array.Empty<string>());
    }
}
