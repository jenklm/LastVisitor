#if LV_RECORDER
using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;

namespace LastVisitor.EditorTools
{
    /// <summary>
    /// 시연 영상 녹화. Playtest/record.flag 가 있으면 플레이 모드에 들어갈 때 Game 뷰를 소리 포함 MP4(1920×1080, 30fps)로 녹화하고,
    /// 플레이 모드가 끝나면 저장한다. 결과: Playtest/video/&lt;씬 이름&gt;.mp4
    /// </summary>
    [InitializeOnLoad]
    public static class DemoRecorder
    {
        const string Flag = "Playtest/record.flag";
        static RecorderController ctrl;

        static DemoRecorder() { EditorApplication.playModeStateChanged += OnPlayMode; }

        static void OnPlayMode(PlayModeStateChange s)
        {
            if (s == PlayModeStateChange.EnteredPlayMode && File.Exists(Flag)) Start();
            else if (s == PlayModeStateChange.ExitingPlayMode) Stop();
        }

        static void Start()
        {
            Directory.CreateDirectory("Playtest/video");
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            var mov = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            mov.name = "demo";
            mov.Enabled = true;
            mov.EncoderSettings = new CoreEncoderSettings
            {
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High,
                Codec = CoreEncoderSettings.OutputCodec.MP4
            };
            mov.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
            mov.CaptureAudio = true;
            mov.OutputFile = Path.GetFullPath($"Playtest/video/{scene}");
            settings.AddRecorderSettings(mov);
            settings.SetRecordModeToManual();
            settings.FrameRate = 30f;
            settings.CapFrameRate = true;
            ctrl = new RecorderController(settings);
            ctrl.PrepareRecording();
            bool ok = ctrl.StartRecording();
            Debug.Log($"[DemoRecorder] {(ok ? "recording" : "FAILED to start")} → {mov.OutputFile}.mp4");
        }

        static void Stop()
        {
            if (ctrl == null) return;
            if (ctrl.IsRecording()) ctrl.StopRecording();
            Debug.Log("[DemoRecorder] saved");
            ctrl = null;
        }
    }
}
#endif
