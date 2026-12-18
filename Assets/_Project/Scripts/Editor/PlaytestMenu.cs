using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LastVisitor.EditorTools
{
    /// <summary>자동 플레이테스트 메뉴(9, 9c, 9d). 대상 씬을 열고 PlayerPrefs 키로 AutoPlaytest를 켠 뒤 Play 모드로 진입한다.</summary>
    public static class PlaytestMenu
    {
        const string Hotel = "Assets/_Project/Scenes/Hotel.unity";
        const string Diner = "Assets/_Project/Scenes/Diner.unity";
        const string Cinema = "Assets/_Project/Scenes/Cinema.unity";

        [MenuItem("마지막 방문자/9. 자동 플레이테스트", priority = 20)]
        public static void Run() => Start(Hotel, LastVisitor.AutoPlaytest.PrefKey);

        [MenuItem("마지막 방문자/9c. 자동 플레이테스트 — EP.02 식당", priority = 22)]
        public static void RunEp02() => Start(Diner, LastVisitor.AutoPlaytest.PrefKey);

        [MenuItem("마지막 방문자/9d. 워크스루 녹화 — EP.02 식당 (실시간)", priority = 23)]
        public static void WalkEp02() => Start(Diner, LastVisitor.AutoPlaytest.WalkKey);

        [MenuItem("마지막 방문자/9e. 자동 플레이테스트 — EP.03 극장", priority = 24)]
        public static void RunEp03() => Start(Cinema, LastVisitor.AutoPlaytest.PrefKey);

        [MenuItem("마지막 방문자/9f. 워크스루 녹화 — EP.03 극장 (실시간)", priority = 25)]
        public static void WalkEp03() => Start(Cinema, LastVisitor.AutoPlaytest.WalkKey);

        internal static void Start(string scene, string key)
        {
            if (EditorSceneManager.GetActiveScene().path != scene)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(scene);
            }
            PlayerSettings.runInBackground = true;   // keep simulating while the editor is unfocused
            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.Save();
            EditorApplication.isPlaying = true;
        }
    }
}
