using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastVisitor
{
    /// <summary>
    /// 기록 붕괴 (failure): the third wrong verdict ends the night. Wrong verdicts (wrong culprit, or naming the stranger)
    /// are counted in flags wrong_1..wrong_3; a partial verdict (right culprit) does not count.
    /// After the collapse the player can resume from the last save (with the three chances restored) or go to the title.
    /// </summary>
    public static class RecordCollapse
    {
        public const int Max = 3;

        public static bool Counts(CaseManager.Verdict v) => v.endingId == "wrong" || v.endingId == "stranger";

        public static int Wrong(CaseManager cm)
        {
            int n = 0;
            for (int i = 1; i <= Max; i++) if (cm.HasFlag("wrong_" + i)) n = i;
            return n;
        }

        public static int Left(CaseManager cm) => Mathf.Max(0, Max - Wrong(cm));

        /// <summary>Records one more wrong verdict and returns the new count.</summary>
        public static int Register(CaseManager cm)
        {
            int n = Mathf.Min(Max, Wrong(cm) + 1);
            cm.SetFlag("wrong_" + n);
            return n;
        }

        public static void Reset(CaseManager cm) { for (int i = 1; i <= Max; i++) cm.ClearFlag("wrong_" + i); }

        /// <summary>Plays the collapse and shows the game-over record. The host is the episode director.</summary>
        public static void Begin(MonoBehaviour host) { host.StartCoroutine(Run()); }

        static IEnumerator Run()
        {
            var ui = GameUI.I; var cm = CaseManager.I; var P = FirstPersonController.I;
            GameInput.PushLock();
            AudioManager.SetFear(3);
            AudioManager.Play2D("sfx_heartbeat", 0.8f);
            ui.Glitch(0.6f);
            P.Shake(0.6f);
            yield return new WaitForSecondsRealtime(0.5f / GameUI.Speed);
            AudioManager.Play2D("sfx_lights_off", 0.8f);
            foreach (var l in Object.FindObjectsByType<FlickerLight>(FindObjectsSortMode.None)) if (l != null) l.Burst(0.6f);
            ui.Glitch(0.5f);
            yield return new WaitForSecondsRealtime(0.7f / GameUI.Speed);
            AudioManager.Play2D("sfx_stinger", 0.7f);
            var ending = cm.Ending("collapse");
            string body = string.IsNullOrEmpty(ending.text)
                ? "세 번의 추리가 모두 기록과 어긋났다.\n진실을 복원하지 못한 채 밤이 끝났다.\n이 밤의 기록은 '그들'의 방식으로 확정되었다."
                : ending.text;
            GameInput.PopLock();
            ui.Deduction.ShowCollapse(body,
                () =>
                {
                    // 마지막 저장에서 다시: the chances come back, the night resumes from the last record
                    Reset(cm);
                    AudioManager.SetFear(0);
                    if (P != null) SaveSystem.Save(cm, P.transform);
                    ui.Menu.TestContinue();
                    ui.ShowHint(cm.CurrentHint());
                },
                () =>
                {
                    Reset(cm);
                    if (P != null) SaveSystem.Save(cm, P.transform);
                    GameInput.ResetAll();
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                });
        }
    }
}
