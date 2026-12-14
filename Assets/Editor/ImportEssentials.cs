using UnityEditor;
using TMPro;

namespace Gatekeeper.Editor
{
    public static class ImportEssentials
    {
        public static void Prepare()
        {
            if (AssetDatabase.IsValidFolder("Assets/TextMesh Pro")) { EditorApplication.Exit(0);return; }
            AssetDatabase.importPackageCompleted += _ => EditorApplication.delayCall += () => EditorApplication.Exit(0);
            AssetDatabase.importPackageFailed += (_,msg) => {UnityEngine.Debug.LogError(msg); EditorApplication.Exit(1);};
            double deadline = EditorApplication.timeSinceStartup + 100;
            EditorApplication.update += () => {
                if(EditorApplication.timeSinceStartup>deadline)
                    EditorApplication.Exit(AssetDatabase.IsValidFolder("Assets/TextMesh Pro")?0:1);
            };
            TMP_PackageResourceImporter.ImportResources(true, false, false);
        }
    }
}
