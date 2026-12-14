using UnityEditor;
using UnityEditor.SceneManagement;
namespace Gatekeeper.Editor
{
    public static class PlayChecks
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene(ProjectBuild.Scene);
            var args=System.Environment.GetCommandLineArgs();
            int act=System.Array.IndexOf(args,"-test-act");
            if(act>=0 || System.Array.IndexOf(args,"-test-preview")>=0)
            {
                SessionState.SetString(GatekeeperGame.PreviewNodeKey,act>=0?args[act+1]:"TEST_SAVE_B");
                SessionState.SetBool(GatekeeperGame.PreviewSampleKey,act<0);
            }
            EditorApplication.EnterPlaymode();
        }
    }
}
