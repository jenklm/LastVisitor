using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LastVisitor.EditorTools
{
    /// <summary>
    /// Unattended build/test chain. While &lt;project&gt;/Playtest/pipeline.flag exists, its lines are steps run in order
    /// (one per editor tick / play session): models, hotel, diner, cinema, test1, test2, test3, build.
    /// Progress and every error/warning go to Playtest/pipeline.log; each test's report is copied to Playtest/report_&lt;step&gt;.txt.
    /// Menu: 마지막 방문자/P. 전체 파이프라인 (모델 → 극장 → 테스트 3종 → 빌드).
    /// </summary>
    [InitializeOnLoad]
    public static class AutoPipeline
    {
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Playtest"));
        static string Flag => Path.Combine(Dir, "pipeline.flag");
        static string LogPath => Path.Combine(Dir, "pipeline.log");
        const string RunningKey = "lv_pipeline_running";

        static AutoPipeline()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
            if (File.Exists(Flag) && !EditorApplication.isPlayingOrWillChangePlaymode)
                EditorApplication.delayCall += () => { if (!EditorApplication.isPlayingOrWillChangePlaymode) Next(); };
        }

        [MenuItem("마지막 방문자/P. 전체 파이프라인 (모델 → 극장 → 테스트 3종 → 빌드)", priority = 30)]
        public static void RunAll()
        {
            Directory.CreateDirectory(Dir);
            // a pending step list (written by hand or by Claude) is resumed; otherwise the full chain runs
            if (!File.Exists(Flag) || File.ReadAllText(Flag).Trim().Length == 0)
                File.WriteAllText(Flag, "models\ncinema\ntest3\ntest2\ntest1\nbuild\n");
            Log("pipeline run: " + File.ReadAllText(Flag).Replace("\n", " "));
            Next();
        }

        static void Log(string s)
        {
            try { File.AppendAllText(LogPath, $"[{DateTime.Now:HH:mm:ss}] {s}\n"); } catch { }
        }

        static void OnLog(string msg, string stack, LogType t)
        {
            if (!File.Exists(Flag) && !EditorApplication.isPlaying) return;
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert)
            {
                if (msg.Contains("shadow")) return;
                Log($"!! {t}: {msg}\n   {(stack ?? "").Split('\n').FirstOrDefault()}");
            }
            else if (t == LogType.Warning && (msg.StartsWith("[Cinema]") || msg.StartsWith("[EP03]") || msg.StartsWith("[ScreenPlayer]") || msg.StartsWith("[Audio]")))
                Log("(warn) " + msg);
        }

        static void OnPlayMode(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredEditMode || !File.Exists(Flag)) return;
            string step = SessionState.GetString(RunningKey, "");
            if (!string.IsNullOrEmpty(step))
            {
                var rep = Path.Combine(Dir, "report.txt");
                if (File.Exists(rep))
                {
                    File.Copy(rep, Path.Combine(Dir, $"report_{step}.txt"), true);
                    var head = File.ReadLines(rep).Skip(1).FirstOrDefault() ?? "";
                    Log($"done {step}: {head}");
                }
                else Log($"done {step}: (no report)");
                SessionState.SetString(RunningKey, "");
            }
            Next();      // directly: a background editor may not tick again for delayCall
        }

        static string Pop()
        {
            var lines = File.ReadAllLines(Flag).Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
            if (lines.Count == 0) { File.Delete(Flag); return null; }
            var first = lines[0]; lines.RemoveAt(0);
            File.WriteAllLines(Flag, lines);
            return first;
        }

        static void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static void Next()
        {
            if (!File.Exists(Flag) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            var step = Pop();
            if (step == null) { Log("pipeline finished"); return; }
            Log("step " + step);
            try
            {
                switch (step)
                {
                    case "models": ModelLibrary.BuildAll(); break;
                    case "hotel": Clean(); HotelSceneBuilder.Build(); break;
                    case "diner": Clean(); DinerSceneBuilder.Build(); break;
                    case "cinema": Clean(); CinemaSceneBuilder.Build(); break;
                    case "renders": Clean(); LastVisitor.EditorTools.CharacterPortraits.RenderAllRaw(); break;
                    case "test1": Play("Assets/_Project/Scenes/Hotel.unity", step); return;
                    case "test2": Play("Assets/_Project/Scenes/Diner.unity", step); return;
                    case "test3": Play("Assets/_Project/Scenes/Cinema.unity", step); return;
                    case "walk1": Play("Assets/_Project/Scenes/Hotel.unity", step, LastVisitor.AutoPlaytest.WalkKey); return;
                    case "walk2": Play("Assets/_Project/Scenes/Diner.unity", step, LastVisitor.AutoPlaytest.WalkKey); return;
                    case "walk3": Play("Assets/_Project/Scenes/Cinema.unity", step, LastVisitor.AutoPlaytest.WalkKey); return;
                    case "buildwin": BuildMenu.BuildWin(); Log(File.Exists("Build/last_build.txt") ? File.ReadLines("Build/last_build.txt").First() : "build: no summary"); break;
                    case "build": BuildMenu.BuildMac(); Log(File.Exists("Build/last_build.txt") ? File.ReadLines("Build/last_build.txt").First() : "build: no summary"); break;
                    default: Log("unknown step " + step); break;
                }
                Log("ok " + step);
            }
            catch (Exception e) { Log($"!! step {step} failed: {e}"); }
            Next();
        }

        static void Play(string scene, string step, string key = null)
        {
            Clean();
            EditorSceneManager.OpenScene(scene);
            PlayerSettings.runInBackground = true;
            PlayerPrefs.SetInt(key ?? LastVisitor.AutoPlaytest.PrefKey, 1);
            PlayerPrefs.Save();
            SessionState.SetString(RunningKey, step);
            EditorApplication.isPlaying = true;
        }
    }
}
