using System.IO;
using UnityEditor;
using UnityEngine;

namespace LastVisitor.EditorTools
{
    /// <summary>
    /// The UI is TextMeshPro (SDF text). Its shaders and settings ship as a .unitypackage inside com.unity.ugui;
    /// this imports them once (Assets/TextMesh Pro) so runtime-created font assets have a shader.
    /// </summary>
    [InitializeOnLoad]
    public static class TmpSetup
    {
        const string Marker = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        const string Pkg = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";

        static TmpSetup()
        {
            EditorApplication.delayCall += () => Ensure(false);
        }

        [MenuItem("마지막 방문자/8. TextMeshPro 리소스 설치", priority = 15)]
        public static void EnsureMenu() => Ensure(true);

        public static bool Ensure(bool verbose)
        {
            if (File.Exists(Marker)) { if (verbose) Debug.Log("[TMP] essentials already present"); return true; }
            var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui/package.json");
            string root = info != null ? info.resolvedPath : null;
            string full = root != null ? Path.Combine(root, "Package Resources", "TMP Essential Resources.unitypackage") : Pkg;
            if (!File.Exists(full) && root != null && Directory.Exists(root))
            {
                foreach (var f in Directory.GetFiles(root, "*Essential*.unitypackage", SearchOption.AllDirectories)) { full = f; break; }
            }
            if (!File.Exists(full)) { Debug.LogWarning("[TMP] essential resources package not found — text will use the fallback material"); return false; }
            Debug.Log("[TMP] importing essential resources: " + full);
            AssetDatabase.ImportPackage(full, false);
            AssetDatabase.Refresh();
            return File.Exists(Marker);
        }
    }
}
