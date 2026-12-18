using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LastVisitor.EditorTools
{
    /// <summary>Standalone builds of EP.01 (menu). Output: &lt;project&gt;/Build/&lt;platform&gt;/.</summary>
    public static class BuildMenu
    {
        const string Scene = "Assets/_Project/Scenes/Hotel.unity";
        const string Scene2 = "Assets/_Project/Scenes/Diner.unity";
        const string Scene3 = "Assets/_Project/Scenes/Cinema.unity";

        [MenuItem("마지막 방문자/B1. 빌드 — macOS (.app)", priority = 40)]
        public static void BuildMac() => Build(BuildTarget.StandaloneOSX, "Build/macOS/LastVisitor.app");

        [MenuItem("마지막 방문자/B2. 빌드 — Windows (.exe)", priority = 41)]
        public static void BuildWin() => Build(BuildTarget.StandaloneWindows64, "Build/Windows/LastVisitor.exe");

        static void Build(BuildTarget target, string path)
        {
            PlayerSettings.productName = "마지막 방문자";
            PlayerSettings.companyName = "LastVisitor";
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.runInBackground = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.lastvisitor.hotellumen");
            EnsureAlwaysIncludedShaders();

            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
            {
                string miss = $"[Build] {target}: 이 에디터에 해당 플랫폼 빌드 모듈이 설치돼 있지 않음 (Unity Hub > Installs > 6000.3.27f1 > Add modules)";
                Debug.LogError(miss);
                File.WriteAllText("Build/last_build.txt", miss + "\n");
                return;
            }
            var list = new System.Collections.Generic.List<string> { Scene };
            if (System.IO.File.Exists(Scene2)) list.Add(Scene2);
            if (System.IO.File.Exists(Scene3)) list.Add(Scene3);
            var scenes = list.ToArray();
            EditorBuildSettings.scenes = System.Array.ConvertAll(scenes, s => new EditorBuildSettingsScene(s, true));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var opts = new BuildPlayerOptions { scenes = scenes, locationPathName = path, target = target, options = BuildOptions.None };
            var report = BuildPipeline.BuildPlayer(opts);
            var sum = report.summary;
            string msg = $"[Build] {target} → {path}: {sum.result}, {sum.totalSize / (1024 * 1024)} MB, errors {sum.totalErrors}, warnings {sum.totalWarnings}, {sum.totalTime.TotalSeconds:0}s";
            if (sum.result == BuildResult.Succeeded) Debug.Log(msg); else Debug.LogError(msg);
            var errs = new System.Collections.Generic.List<string>();
            foreach (var st in report.steps) foreach (var m in st.messages)
                if (m.type == LogType.Error || m.type == LogType.Exception) errs.Add("  ! " + m.content.Split('\n')[0]);
            File.WriteAllText("Build/last_build.txt", msg + "\n" + string.Join("\n", errs) + "\n" + string.Join("\n", System.Array.ConvertAll(report.steps, s => s.name)));
        }

        /// <summary>Shaders found by name at runtime (sparkle, fallbacks) must ship with the player.</summary>
        static void EnsureAlwaysIncludedShaders()
        {
            var gs = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
            if (gs == null) return;
            var so = new SerializedObject(gs);
            var arr = so.FindProperty("m_AlwaysIncludedShaders");
            foreach (var name in new[] { "Universal Render Pipeline/Unlit", "Universal Render Pipeline/Lit", "TextMeshPro/Distance Field", "TextMeshPro/Mobile/Distance Field", "UI/Default" })
            {
                var sh = Shader.Find(name);
                if (sh == null) continue;
                bool has = false;
                for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) { has = true; break; }
                if (has) continue;
                arr.InsertArrayElementAtIndex(arr.arraySize);
                arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
