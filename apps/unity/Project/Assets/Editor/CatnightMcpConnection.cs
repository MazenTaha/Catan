using System;
using MCPForUnity.Editor.Services;
using MCPForUnity.Editor.Services.Transport;
using UnityEditor;
using UnityEngine;

// The local server is started separately. Never start or reconfigure another project's bridge.
[InitializeOnLoad]
public static class CatnightMcpConnection
{
    private static bool scheduled;
    static CatnightMcpConnection()
    {
        bool allowBatch = Environment.GetEnvironmentVariable("CATNIGHT_MCP_BATCH") == "1";
        if ((!Application.isBatchMode || allowBatch) && !AssetDatabase.IsAssetImportWorkerProcess())
            EditorApplication.update += WaitForImport;
    }

    private static void WaitForImport()
    {
        if (scheduled || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        scheduled = true;
        EditorApplication.update -= WaitForImport;
        Connect();
    }

    [MenuItem("Catnight/Connect local Unity MCP")]
    public static async void Connect()
    {
        try
        {
            EditorPrefs.SetBool("MCPForUnity.UseHttpTransport", true);
            EditorPrefs.SetString("MCPForUnity.HttpTransportScope", "local");
            EditorPrefs.SetString("MCPForUnity.HttpUrl", "http://127.0.0.1:8081");
            bool connected = await MCPServiceLocator.TransportManager.StartAsync(TransportMode.Http);
            if (connected) Debug.Log("Catnight connected to the local Unity MCP server on port 8081.");
            else Debug.LogWarning("Catnight Unity MCP is offline. Start the local server, then use Catnight > Connect local Unity MCP.");
        }
        catch (Exception error) { Debug.LogWarning("Catnight Unity MCP connection failed: " + error.Message); }
    }
}
