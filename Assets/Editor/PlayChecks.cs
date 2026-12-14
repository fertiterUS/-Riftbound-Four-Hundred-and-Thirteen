using UnityEditor;
using UnityEditor.SceneManagement;
namespace Gatekeeper.Editor
{
    public static class PlayChecks
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene(ProjectBuild.Scene);
            EditorApplication.EnterPlaymode();
        }
    }
}
