using UnityEditor;
using UnityEditor.SceneManagement;
namespace Gatekeeper.Editor
{
    public static class PlayChecks
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene(ProjectBuild.Scene);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-test-preview")>=0)
                SessionState.SetString("Gatekeeper.PreviewNode","TEST_SAVE_B");
            EditorApplication.EnterPlaymode();
        }
    }
}
