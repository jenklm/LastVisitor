using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LastVisitor.EditorTools
{
    /// <summary>워크스루 녹화 메뉴(9b). 호텔 씬을 열고 실시간 속도로 AutoPlaytest를 돌려 장면을 녹화한다.</summary>
    public static class WalkthroughMenu
    {
        [MenuItem("마지막 방문자/9b. 워크스루 녹화 (실시간)", priority = 21)]
        public static void Run()
        {
            const string scene = "Assets/_Project/Scenes/Hotel.unity";
            if (EditorSceneManager.GetActiveScene().path != scene)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(scene);
            }
            PlayerSettings.runInBackground = true;
            PlayerPrefs.SetInt(LastVisitor.AutoPlaytest.WalkKey, 1);
            PlayerPrefs.Save();
            EditorApplication.isPlaying = true;
        }
    }
}
