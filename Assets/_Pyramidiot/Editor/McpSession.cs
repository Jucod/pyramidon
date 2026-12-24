using MCPForUnity.Editor.Services.Transport.Transports;
using UnityEditor;

namespace Pyramidiot.EditorTools
{
    /// <summary>
    /// Relie Unity à Claude Code en mode stdio, pour cette session seulement :
    /// le réglage général de MCP for Unity (HTTP) n'est pas modifié.
    /// On peut supprimer ce fichier sans rien casser dans le jeu.
    /// </summary>
    [InitializeOnLoad]
    static class McpSession
    {
        const string Key = "MCPForUnity.ForceStdioForSession";

        static McpSession()
        {
            SessionState.SetBool(Key, true);
            EditorApplication.delayCall += () =>
            {
                if (!StdioBridgeHost.IsRunning) StdioBridgeHost.StartAutoConnect();
            };
        }
    }
}
