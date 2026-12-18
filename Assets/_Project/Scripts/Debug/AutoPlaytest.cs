using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace LastVisitor
{
    /// <summary>
    /// Automated end-to-end playtest of EP.01 (menu: 마지막 방문자/9. 자동 플레이테스트).
    /// Drives the real systems (menu → dialogue → interactions → beats → horror → verdict → ending),
    /// checks every interactable is reachable by the player's raycast, captures screenshots and
    /// writes a report to &lt;project&gt;/Playtest/report.txt.
    /// </summary>
    public class AutoPlaytest : MonoBehaviour
    {
        public const string PrefKey = "lv_autotest";
        public const string WalkKey = "lv_walkthrough";
        static string OutDir => Path.Combine(Application.dataPath, "..", "Playtest");
        static string FrameDir => Path.Combine(OutDir, "frames");
        /// <summary>Walkthrough mode: real-time pacing, the player walks instead of teleporting, frames are recorded.</summary>
        public static bool Walk;
        bool recording; int frameNo; float frameClock;
        const float FrameInterval = 1f / 6f;

        readonly StringBuilder log = new StringBuilder();
        readonly List<string> errors = new List<string>();
        int pass, fail;
        CaseManager cm => CaseManager.I;
        FirstPersonController P => FirstPersonController.I;
        static bool DirBusy => EP01Director.I != null ? EP01Director.I.Busy : EP02Director.I != null ? EP02Director.I.Busy : (EP03Director.I != null && EP03Director.I.Busy);
        static bool Cinema => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Cinema";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            bool test = PlayerPrefs.GetInt(PrefKey, 0) == 1, walk = PlayerPrefs.GetInt(WalkKey, 0) == 1;
            if (!test && !walk) return;
            PlayerPrefs.SetInt(PrefKey, 0); PlayerPrefs.SetInt(WalkKey, 0); PlayerPrefs.Save();
            Walk = walk;
            var go = new GameObject("AutoPlaytest");
            DontDestroyOnLoad(go);
            go.AddComponent<AutoPlaytest>();
        }

        void Awake()
        {
            Application.logMessageReceived += OnLog;
            Directory.CreateDirectory(OutDir);
            foreach (var f in Directory.GetFiles(OutDir, "*.png")) File.Delete(f);
            if (Walk)
            {
                Directory.CreateDirectory(FrameDir);
                foreach (var f in Directory.GetFiles(FrameDir, "*.jpg")) File.Delete(f);
            }
        }

        IEnumerator RecordLoop()
        {
            while (recording)
            {
                yield return new WaitForEndOfFrame();
                frameClock += Time.unscaledDeltaTime;
                if (frameClock < FrameInterval) continue;
                frameClock -= FrameInterval;
                var tex = GameView(960, 540);
                if (tex == null) tex = Capture(960, 540, false);
                if (tex == null) continue;
                File.WriteAllBytes(Path.Combine(FrameDir, $"f_{frameNo++:D5}.jpg"), tex.EncodeToJPG(86));
                Destroy(tex);
            }
        }


        // ---- A/V capture for the demo video (Playtest/record.flag): 30 fps JPG frames + AudioRenderer WAV, in lockstep.
        FileStream wav; long wavSamples; int wavCh = 2, wavRate = 48000;
        IEnumerator AvLoop()
        {
            var dir = Path.Combine(OutDir, "av_" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            Directory.CreateDirectory(dir);
            foreach (var f in Directory.GetFiles(dir)) File.Delete(f);
            Time.captureFramerate = 30;
            wavRate = AudioSettings.outputSampleRate;
            var mode = AudioSettings.GetConfiguration().speakerMode;
            wavCh = mode == AudioSpeakerMode.Mono ? 1 : 2;
            wav = new FileStream(Path.Combine(dir, "audio.wav"), FileMode.Create);
            wav.Write(new byte[44], 0, 44); wavSamples = 0;
            AudioRenderer.Start();
            while (recording)
            {
                yield return new WaitForEndOfFrame();
                var tex = GameView(1280, 720);
                if (tex == null) tex = Capture(1280, 720, false);
                if (tex != null) { File.WriteAllBytes(Path.Combine(dir, $"f_{frameNo++:D5}.jpg"), tex.EncodeToJPG(88)); Destroy(tex); }
                int n = AudioRenderer.GetSampleCountForCaptureFrame();
                if (n > 0)
                {
                    var buf = new Unity.Collections.NativeArray<float>(n * wavCh, Unity.Collections.Allocator.Temp);
                    if (AudioRenderer.Render(buf))
                    {
                        var bytes = new byte[buf.Length * 2];
                        for (int i = 0; i < buf.Length; i++) { short v = (short)(Mathf.Clamp(buf[i], -1f, 1f) * 32767f); bytes[i * 2] = (byte)(v & 0xff); bytes[i * 2 + 1] = (byte)((v >> 8) & 0xff); }
                        wav.Write(bytes, 0, bytes.Length); wavSamples += buf.Length;
                    }
                    buf.Dispose();
                }
            }
            CloseWav();
        }

        void CloseWav()
        {
            if (wav == null) return;
            try { AudioRenderer.Stop(); } catch { }
            Time.captureFramerate = 0;
            long data = wavSamples * 2;
            wav.Seek(0, SeekOrigin.Begin);
            var w = new BinaryWriter(wav);
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write((int)(36 + data)); w.Write(Encoding.ASCII.GetBytes("WAVE"));
            w.Write(Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)1); w.Write((short)wavCh); w.Write(wavRate);
            w.Write(wavRate * wavCh * 2); w.Write((short)(wavCh * 2)); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write((int)data);
            w.Flush(); wav.Close(); wav = null;
            Debug.Log($"[AV] frames {frameNo}, audio {wavSamples / Mathf.Max(1, wavCh) / (float)wavRate:0.0}s");
        }

        void OnDestroy() { Application.logMessageReceived -= OnLog; CloseWav(); Flush(); }

        void OnLog(string msg, string stack, LogType t)
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert)
            {
                if (msg.Contains("shadow")) return;
                errors.Add($"[{t}] {msg}\n{stack}");
                Line($"   !! {t}: {msg}");
            }
            else if (t == LogType.Warning && msg.StartsWith("[")) Line("   (warn) " + msg);
        }

        void Line(string s)
        {
            log.AppendLine($"[{Time.realtimeSinceStartup:0.0}] " + s);
            if (s.StartsWith("==")) Flush();
        }

        void Check(bool ok, string what)
        {
            if (ok) pass++; else fail++;
            Line((ok ? "  PASS  " : "  FAIL  ") + what);
        }

        void Flush()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"마지막 방문자 자동 플레이테스트  {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"PASS {pass}  FAIL {fail}  ERRORS {errors.Count}");
            sb.AppendLine(new string('-', 60));
            sb.Append(log);
            sb.AppendLine(new string('-', 60));
            sb.AppendLine("ERROR DETAILS");
            foreach (var e in errors) sb.AppendLine(e);
            sb.AppendLine(new string('-', 60));
            sb.AppendLine("DIALOGUE TRANSCRIPT");
            foreach (var t in DialogueUI.Transcript) sb.AppendLine(t);
            File.WriteAllText(Path.Combine(OutDir, "report.txt"), sb.ToString());
        }

        /// <summary>Renders the player camera into a texture (works even when the Game view is not repainting).</summary>
        static bool UiShot;
        IEnumerator UIShot(string name) { UiShot = true; yield return Shot(name); UiShot = false; }

        IEnumerator Shot(string name)
        {
            yield return null;
            Texture2D tex = null;
            if (!UiShot) { yield return new WaitForEndOfFrame(); tex = GameView(1280, 720); if (tex == null) Line("   (game view capture unavailable → render fallback) " + name); }
            if (tex == null) tex = Capture(1280, 720, UiShot);
            if (tex == null) yield break;
            File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
            Line("   [screenshot] " + name);
        }

        /// <summary>What the Game view shows (post-processed scene + overlay UI), resized. Call after WaitForEndOfFrame.</summary>
        static Texture2D GameView(int w, int h)
        {
            Texture2D raw = null;
            try { raw = ScreenCapture.CaptureScreenshotAsTexture(); } catch { return null; }
            if (raw == null || raw.width < 64) { if (raw != null) Destroy(raw); return null; }
            // linear project: the screenshot bytes are already sRGB — a Linear RT copies them as-is (an sRGB RT would encode them twice → washed out)
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, QualitySettings.activeColorSpace == ColorSpace.Linear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.Default);
            Graphics.Blit(raw, rt);
            var old = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt);
            Destroy(raw);
            // a black frame means the view did not repaint — let the caller fall back
            var px = tex.GetPixels32(); long sum = 0; for (int i = 0; i < px.Length; i += 97) sum += px[i].r + px[i].g + px[i].b;
            if (sum < 3) { Destroy(tex); return null; }
            return tex;
        }

        /// <summary>Renders the player camera + overlay UI into a texture (works even when the Game view is not repainting).</summary>
        Texture2D Capture(int w, int h, bool uiOnly)
        {
            var cam = P != null ? P.Cam : Camera.main;
            if (cam == null) return null;
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            var prev = cam.targetTexture;
            // render the overlay UI too: temporarily put root canvases in front of the camera
            var canvases = new List<Canvas>();
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { canvases.Add(c); c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = cam.nearClipPlane + 0.02f; }
            var acd = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            bool post = acd != null && acd.renderPostProcessing;
            Texture2D tex;
            if (uiOnly || acd == null || !post)
            {
                // single pass (no post-processing): scene + UI
                if (acd != null) acd.renderPostProcessing = false;
                cam.targetTexture = rt; Canvas.ForceUpdateCanvases(); cam.Render();
                if (acd != null) acd.renderPostProcessing = post;
                tex = Read(rt, w, h);
            }
            else
            {
                // pass 1: the scene with post-processing, UI hidden
                foreach (var c in canvases) c.enabled = false;
                cam.targetTexture = rt; cam.Render();
                var scene = Read(rt, w, h);
                // pass 2: the UI alone on transparent black, no post-processing
                foreach (var c in canvases) c.enabled = true;
                var rt2 = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
                var cf = cam.clearFlags; var bg = cam.backgroundColor; int mask = cam.cullingMask;
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0); cam.cullingMask = 1 << 5;
                acd.renderPostProcessing = false;
                cam.targetTexture = rt2; Canvas.ForceUpdateCanvases(); cam.Render();
                acd.renderPostProcessing = post; cam.clearFlags = cf; cam.backgroundColor = bg; cam.cullingMask = mask;
                var ui = Read(rt2, w, h, true);
                RenderTexture.ReleaseTemporary(rt2);
                // composite (UI is premultiplied over the scene)
                var sp = scene.GetPixels32(); var up = ui.GetPixels32();
                for (int i = 0; i < sp.Length; i++)
                {
                    float a = Mathf.Sqrt(up[i].a / 255f);   // UI/Default writes alpha², colour premultiplied
                    sp[i].r = (byte)Mathf.Min(255, up[i].r + sp[i].r * (1 - a));
                    sp[i].g = (byte)Mathf.Min(255, up[i].g + sp[i].g * (1 - a));
                    sp[i].b = (byte)Mathf.Min(255, up[i].b + sp[i].b * (1 - a));
                }
                scene.SetPixels32(sp); scene.Apply();
                Destroy(ui);
                tex = scene;
            }
            foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceOverlay; c.worldCamera = null; }
            cam.targetTexture = prev;
            RenderTexture.ReleaseTemporary(rt);
            return tex;
        }

        static Texture2D Read(RenderTexture rt, int w, int h, bool alpha = false)
        {
            var old = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, alpha ? TextureFormat.RGBA32 : TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = old;
            return tex;
        }

        // ------------------------------------------------------------ walkthrough movement
        /// <summary>Real-time wait that is skipped in the fast test.</summary>
        IEnumerator Pause(float s) { if (Walk) yield return Wait(s); }

        /// <summary>Walk the player to a floor position; cuts (fade) when the straight path is blocked.</summary>
        IEnumerator MoveTo(Vector3 dest, float yawAfter = float.NaN)
        {
            if (!Walk) { P.Teleport(dest, float.IsNaN(yawAfter) ? P.Yaw : yawAfter); yield return null; yield break; }
            Vector3 from = P.transform.position;
            Vector3 flat = dest - from; flat.y = 0;
            bool sameFloor = Mathf.Abs(dest.y - from.y) < 2f;
            bool clear = sameFloor && flat.magnitude < 16f &&
                         !Physics.CapsuleCast(from + Vector3.up * 0.45f, from + Vector3.up * 1.4f, 0.22f, flat.normalized, flat.magnitude - 0.2f, ~0, QueryTriggerInteraction.Ignore);
            if (clear && flat.magnitude > 0.35f)
            {
                float t = 0, stuck = 0; Vector3 last = P.transform.position;
                while (t < 14f)
                {
                    t += Time.deltaTime;
                    Vector3 d = dest - P.transform.position; d.y = 0;
                    if (d.magnitude < 0.22f) break;
                    float ty = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                    float dy = Mathf.DeltaAngle(P.Yaw, ty);
                    float turn = Mathf.Clamp(dy, -160f * Time.deltaTime, 160f * Time.deltaTime);
                    P.ExtLook = new Vector2(turn, -P.Pitch * Mathf.Min(1f, 3f * Time.deltaTime));
                    P.ExtMove = Mathf.Abs(dy) < 50f ? new Vector2(0, 1f) : Vector2.zero;
                    if ((P.transform.position - last).magnitude < 0.01f) stuck += Time.deltaTime; else stuck = 0;
                    last = P.transform.position;
                    if (stuck > 0.8f) break;
                    yield return null;
                }
                Vector3 rem = dest - P.transform.position; rem.y = 0;
                if (rem.magnitude > 0.5f) yield return Cut(dest);
            }
            else if (flat.magnitude > 0.35f || !sameFloor) yield return Cut(dest);
            if (!float.IsNaN(yawAfter)) { }
        }

        IEnumerator Cut(Vector3 dest)
        {
            yield return GameUI.I.FadeTo(1f, 0.35f);
            P.Teleport(dest, P.Yaw);
            yield return Wait(0.15f);
            yield return GameUI.I.FadeTo(0f, 0.45f);
        }

        IEnumerator SmoothLook(Vector3 at, float speed = 140f)
        {
            if (!Walk) { P.LookAtPoint(at); yield return null; yield break; }
            float t = 0;
            while (t < 3f) { t += Time.deltaTime; if (P.LookTowards(at, speed * Time.deltaTime) < 0.3f) break; yield return null; }
            yield return null;
        }

        IEnumerator Wait(float s) { float t = 0; while (t < s) { t += Time.unscaledDeltaTime; yield return null; } }

        IEnumerator WaitUntilOrTimeout(Func<bool> cond, float timeout, string what)
        {
            float t = 0;
            if (Walk) timeout *= 3f;
            while (!cond() && t < timeout) { t += Time.unscaledDeltaTime; yield return null; }
            Check(cond(), what + (t >= timeout ? $" (timeout {timeout}s)" : $" ({t:0.0}s)"));
        }

        IEnumerator WaitIdle()
        {
            float t = 0;
            float cap = Walk ? 400f : 40f;
            while ((DirBusy || DialogueRunner.I.Active || GameInput.Locked || (PlayerArms.I != null && PlayerArms.I.Busy)) && t < cap) { t += Time.unscaledDeltaTime; yield return null; }
            yield return null;
        }

        // ------------------------------------------------------------ POV reactions (NPCReactions.cs)
        int Log(NPCController n, string k) => n != null && n.ReactionLog.TryGetValue(k, out int c) ? c : 0;

        /// <summary>Stand where the NPC can see us (in front of them), falling back to any reachable spot.</summary>
        IEnumerator Front(NPCController n, float dist, string label)
        {
            foreach (float a in new[] { 0f, 25f, -25f, 45f, -45f })
            {
                Vector3 dir = Quaternion.Euler(0, a, 0) * n.transform.forward;
                Vector3 p = n.transform.position + dir * dist; p.y = n.transform.position.y;
                if (n.pose == NpcPose.Seated) p.y = P.transform.position.y;
                if (Physics.CheckCapsule(p + Vector3.up * 0.35f, p + Vector3.up * 1.5f, 0.25f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (!Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, 1f)) continue;
                P.Teleport(p + Vector3.up * 0.05f, P.Yaw);
                P.LookAtPoint(n.head.position);
                yield return null; yield return null;
                yield break;
            }
            yield return Approach(n, label, 1.6f);
        }

        IEnumerator HoldLook(Func<Vector3> at, float s)
        {
            float t = 0;
            while (t < s) { t += Time.unscaledDeltaTime; P.LookAtPoint(at()); yield return null; }
        }

        /// <summary>Torch in the eyes (twice), on the chest, a long stare, crouching, creeping up from behind,
        /// touching something nearby — and the NPC settling back where it stood.</summary>
        IEnumerator PovProbe(string id, bool full)
        {
            var n = NPCController.Get(id);
            if (n == null || !n.gameObject.activeInHierarchy || n.head == null) { Line($"   (pov {id}: not present — skipped)"); yield break; }
            float ts = Time.timeScale; Time.timeScale = 1f;
            float sp = GameUI.Speed; GameUI.Speed = 1f;
            Vector3 home = n.transform.position;
            yield return Front(n, 1.5f, $"POV {id}");
            var torch = P.flashlight;
            if (torch != null)
            {
                torch.enabled = true;
                yield return HoldLook(() => n.head.position, 1.4f);
                Check(n.Dazzle > 0.5f, $"POV {id}: 손전등 → 눈 가림·찡그림 (dazzle {n.Dazzle:0.00})");
                yield return Shot($"pov_{id}_dazzle");
                torch.enabled = false;
                yield return Wait(0.7f);
                if (full)
                {
                    torch.enabled = true;
                    yield return HoldLook(() => n.head.position, 1.3f);
                    Check(Log(n, "dazzle_again") >= 1, $"POV {id}: 다시 비추면 몸을 돌림 ({Log(n, "dazzle_again")})");
                    yield return Shot($"pov_{id}_dazzle2");
                    torch.enabled = false;
                    yield return Wait(0.6f);
                    torch.enabled = true;
                    // aim at the belt: close up, a beam on the chest still catches the eyes (that's the dazzle, not this)
                    yield return HoldLook(() => n.transform.position + Vector3.up * (n.pose == NpcPose.Seated ? 0.5f : 0.85f), 1.6f);
                    Check(Log(n, "beam") >= 1, $"POV {id}: 몸에 비추면 자기 옷을 내려다봄");
                    torch.enabled = false;
                }
            }
            // a long stare at the face
            yield return Front(n, 1.5f, $"POV {id} (응시)");
            yield return HoldLook(() => n.head.position, 5.2f);
            Check(Log(n, "stare") >= 1, $"POV {id}: 오래 응시 → {(id == "critic" || id == "guest" || id == "trucker" || id == "stranger" ? "노려봄" : "시선 회피")} (stare {n.StareLevel:0.0}s)");
            yield return Shot($"pov_{id}_stare");
            // crouch in front of them (stand where they face now: they may have turned back to their spot)
            yield return Front(n, 1.5f, $"POV {id} (웅크림)");
            P.ForceCrouch = true;
            yield return HoldLook(() => n.head.position, 2.3f);
            bool seen = !Physics.Linecast(n.head.position, P.Cam.transform.position, out var lh, ~0, QueryTriggerInteraction.Ignore)
                        || lh.collider.transform.IsChildOf(n.transform) || lh.collider.GetComponentInParent<FirstPersonController>() != null;
            if (seen) Check(Log(n, "crouch") >= 1 && P.Crouching, $"POV {id}: 웅크리면 내려다봄  [{n.CrouchDiag}]");
            else Check(Log(n, "crouch") == 0 && P.Crouching, $"POV {id}: 카운터 뒤에 웅크리면 눈치채지 못함");
            yield return Shot($"pov_{id}_crouch");
            P.ForceCrouch = false;
            yield return Wait(0.5f);
            // something touched beside them
            Vector3 spot = n.head.position + n.transform.forward * 1.2f + Vector3.down * (n.pose == NpcPose.Seated ? 0f : 0.35f);   // seated: the row in front hides anything lower
            NPCController.NotifyInteraction(spot);
            yield return Wait(0.3f);
            Check(Log(n, "watch") >= 1, $"POV {id}: 근처에서 물건을 만지면 그쪽을 봄");
            // creep up from behind (only if there is room behind them)
            if (full && n.pose != NpcPose.Seated)
            {
                Vector3 back = n.transform.position - n.transform.forward * 0.85f; back.y = n.transform.position.y;
                bool room = !Physics.CheckCapsule(back + Vector3.up * 0.35f, back + Vector3.up * 1.5f, 0.25f, ~0, QueryTriggerInteraction.Ignore);
                if (room)
                {
                    P.Teleport(back + Vector3.up * 0.05f, n.transform.eulerAngles.y);
                    yield return Wait(3.4f);
                    Check(Log(n, "startle") >= 1, $"POV {id}: 등 뒤로 다가가면 움찔하며 돌아봄");
                    P.LookAtPoint(n.head.position);
                    yield return Wait(0.15f);
                    yield return Shot($"pov_{id}_startle");
                }
                else Line($"   (pov {id}: 등 뒤 공간 없음 — 놀람 검사 생략)");
            }
            // walk off: they settle back where they were
            Vector3 away = home + (P.transform.position - home).normalized * 3.2f; away.y = P.transform.position.y;
            if (Physics.CheckCapsule(away + Vector3.up * 0.35f, away + Vector3.up * 1.5f, 0.25f, ~0, QueryTriggerInteraction.Ignore)) away = P.transform.position;
            P.Teleport(away + Vector3.up * 0.05f, P.Yaw);
            yield return WaitUntilOrTimeout(() => !n.Displaced, 9f, $"POV {id}: 진정되면 제자리로 돌아감");
            Line($"   [pov] {id}: " + string.Join(", ", System.Linq.Enumerable.Select(n.ReactionLog, kv => kv.Key + "×" + kv.Value)));
            GameUI.Speed = sp; Time.timeScale = ts;
        }

        /// <summary>이현: turn your back on him and he ends up facing you.</summary>
        IEnumerator StrangerProbe()
        {
            var n = NPCController.Get("stranger");
            if (n == null || !n.gameObject.activeInHierarchy || n.pose == NpcPose.Seated) { Line("   (pov stranger: seated/absent — 회전 검사 생략)"); yield break; }
            float ts = Time.timeScale; Time.timeScale = 1f;
            yield return Approach(n, "POV stranger", 2.2f);
            Vector3 p = P.transform.position; Vector3 side = Vector3.Cross(Vector3.up, (p - n.transform.position).normalized);
            Vector3 spot = p + side * 1.4f; spot.y = p.y;
            if (!Physics.CheckCapsule(spot + Vector3.up * 0.35f, spot + Vector3.up * 1.5f, 0.25f, ~0, QueryTriggerInteraction.Ignore)) P.Teleport(spot + Vector3.up * 0.05f, P.Yaw);
            Vector3 toMe = P.transform.position - n.transform.position; toMe.y = 0;
            float before = Vector3.Angle(n.transform.forward, toMe);
            P.Teleport(P.transform.position, Quaternion.LookRotation(-toMe).eulerAngles.y);   // turn our back on him
            yield return Wait(4.5f);
            toMe = P.transform.position - n.transform.position; toMe.y = 0;
            float after = Vector3.Angle(n.transform.forward, toMe);
            Check(after < before - 10f || after < 15f, $"POV stranger: 등을 돌리면 이쪽을 향해 돌아섬 ({before:0}° → {after:0}°)");
            P.LookAtPoint(n.head.position); yield return Wait(0.2f);
            yield return Shot("pov_stranger_turned");
            Time.timeScale = ts;
        }

        // ------------------------------------------------------------ helpers
        Interactable FindInteraction(string id)
        {
            foreach (var it in FindObjectsByType<Interactable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (it.interactionId == id) return it;
            return null;
        }

        /// <summary>Stand in front of a target and look at it; verify the crosshair raycast finds it.</summary>
        IEnumerator Approach(Component target, string label, float dist = 1.3f)
        {
            if (target == null) { Check(false, $"{label}: object exists"); yield break; }
            var col = target.GetComponentInChildren<Collider>();
            Vector3 c = col != null ? col.bounds.center : target.transform.position;
            var npcT = target as NPCController;
            if (npcT != null && npcT.head != null) c = npcT.head.position;      // aim at the face (seated NPCs sit inside furniture bounds)
            Vector3 playerPos = P.transform.position;
            bool upper = Cinema ? c.y > 4.3f : c.y > 5f;
            float floorY = upper ? (Cinema ? 4.5f : 10f) : 0f;
            Vector3 best = Vector3.zero; float bestScore = float.MaxValue;
            float[] dists = { dist, dist + 0.4f, dist + 0.8f, Mathf.Max(0.8f, dist - 0.4f) };
            int nCap = 0, nFloor = 0, nLos = 0; string losHit = "";
            for (int i = 0; i < 64; i++)
            {
                float a = (i % 16) * Mathf.PI * 2 / 16;
                float dd = dists[i / 16];
                Vector3 p = new Vector3(c.x + Mathf.Cos(a) * dd, floorY, c.z + Mathf.Sin(a) * dd);
                Vector3 eye = p + Vector3.up * 1.62f;
                if (Physics.CheckCapsule(p + Vector3.up * 0.35f, p + Vector3.up * 1.5f, 0.25f, ~0, QueryTriggerInteraction.Ignore)) { nCap++; continue; }
                if ((c - eye).magnitude > 2.3f) { nLos++; continue; }          // beyond the Interactor's reach (2.4)
                // must have a floor and a clear line of sight
                if (!Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, 1f)) { nFloor++; continue; }
                if (Physics.Raycast(eye, (c - eye).normalized, out var h, (c - eye).magnitude + 0.05f, ~0, QueryTriggerInteraction.Collide))   // Interactor's centre-ray fallback
                {
                    if (h.collider.GetComponentInParent<IInteractable>() != (target as IInteractable) &&
                        h.collider.transform != target.transform && !h.collider.transform.IsChildOf(target.transform)) { nLos++; losHit = h.collider.name; continue; }
                }
                float score = (i / 16) * 1f + Vector3.Distance(p, playerPos) * 0.01f + i * 0.0001f;
                if (score < bestScore) { bestScore = score; best = p; }
            }
            if (bestScore == float.MaxValue) { Check(false, $"{label}: reachable standing spot (blocked {nCap}, no floor {nFloor}, LOS {nLos} last hit '{losHit}', center {c})"); yield break; }
            yield return MoveTo(best + Vector3.up * 0.05f);
            yield return SmoothLook(c);
            yield return null; yield return null;
            // moving targets (NPCs on their rounds): re-aim at where they are now
            if (npcT != null && npcT.head != null) { c = npcT.head.position; P.LookAtPoint(c); yield return null; }
            else if (col != null) { c = col.bounds.center; P.LookAtPoint(c); yield return null; }
            var inter = P.Cam.GetComponent<Interactor>();
            var it = target as IInteractable;
            bool hit = inter.Current != null && (inter.Current == it || (inter.Current as Component) == target);
            if (!hit)
            {
                var cam = P.Cam.transform; string what = "nothing";
                if (Physics.Raycast(cam.position, cam.forward, out var dh, 6f, ~0, QueryTriggerInteraction.Collide)) what = $"{dh.collider.name} @{dh.distance:0.00}";
                Line($"   [diag] {label}: cam {cam.position} → target {c} ({Vector3.Distance(cam.position, c):0.00} m), ray hits {what}, armsBusy={(PlayerArms.I != null && PlayerArms.I.Busy)}, current={(inter.Current as Component)?.name}");
            }
            Check(hit, $"{label}: 크로스헤어로 조준 가능 (Interactor)");
        }

        IEnumerator Use(string interactionId, string label = null)
        {
            var it = FindInteraction(interactionId);
            yield return Approach(it, label ?? interactionId);
            if (it == null) yield break;
            Check(it.CanInteract, $"{label ?? interactionId}: 상호작용 가능");
            yield return Pause(0.5f);
            it.Interact();
            yield return Wait(0.2f);
            yield return WaitIdle();
            yield return Pause(0.6f);
        }

        IEnumerator Talk(string npc, Func<List<string>, List<bool>, int> picker = null, string present = null)
        {
            var n = NPCController.Get(npc);
            if (n == null || !n.gameObject.activeInHierarchy) { Check(false, $"talk {npc}: NPC visible"); yield break; }
            yield return Approach(n, "NPC " + npc, 1.5f);
            int presented = 0;
            NotebookUI.AutoPick = present;
            DialogueUI.AutoPicker = picker ?? ((labels, heard) =>
            {
                // ask every unheard topic, then present (once), then leave
                for (int i = 0; i < labels.Count - 2; i++) if (!heard[i]) return i;
                if (present != null && presented++ == 0) return labels.Count - 2;
                return labels.Count - 1;
            });
            yield return Pause(0.5f);
            n.Interact();
            yield return WaitUntilOrTimeout(() => !DialogueRunner.I.Active, Walk ? 400f : 30f, $"talk {npc} finished");
            yield return WaitIdle();
        }

        IEnumerator Elevator(bool up)
        {
            yield return Use(up ? "i_elevator_1F" : "i_elevator_2F", up ? "엘리베이터(1F)" : "엘리베이터(2F)");
            yield return WaitUntilOrTimeout(() => P.OnSecondFloor == up && !EP01Director.I.Busy, 15f, up ? "2층 도착" : "1층 도착");
        }

        IEnumerator Look(Vector3 pos, Vector3 at, string shot)
        {
            yield return MoveTo(pos);
            yield return SmoothLook(at, 90f);
            yield return Wait(Walk ? 1.6f : 0.4f);
            yield return Shot(shot);
        }

        // ------------------------------------------------------------ scenario
        IEnumerator Start()
        {
            DialogueUI.AutoMode = true;
            NotebookUI.AutoMode = true;
            GameUI.Speed = Walk ? 1f : 6f;
            DialogueUI.AutoDelay = Walk ? 0f : 0.12f;
            recording = Walk;
            if (recording) StartCoroutine(File.Exists("Playtest/record.flag") ? AvLoop() : RecordLoop());
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Diner") { yield return EP02(); yield break; }
            if (Cinema) { yield return EP03(); yield break; }
            Line(Walk ? "== 0. 타이틀 (워크스루 녹화)" : "== 0. 타이틀");
            yield return Wait(Walk ? 4f : 1.5f);
            yield return Shot("00_title");
            GameUI.I.Menu.TestShowEpisodes(true);
            yield return Wait(Walk ? 3f : 0.4f);
            yield return UIShot("00b_episodes");
            GameUI.I.Menu.TestShowEpisodes(false);
            yield return Pause(0.8f);
            Check(cm != null && cm.Data.items.Length > 20, "사건 데이터 로드");

            Line("== 1. 새 게임 / 도착");
            GameUI.I.Menu.TestNewGame();
            yield return Wait(0.5f);
            Time.timeScale = 1f;
            yield return WaitUntilOrTimeout(() => !EP01Director.I.Busy && !GameInput.Locked, 30f, "인트로 종료");
            yield return Shot("01_lobby_start");
            Check(cm.Phase == Phase.Arrival, "Phase = Arrival");

            yield return Use("i_elevator_1F", "체크인 전 엘리베이터 (막혀야 함)");
            Check(!P.OnSecondFloor, "체크인 전엔 2층에 못 감");
            yield return Talk("manager");
            Check(cm.Phase == Phase.PreIncident && cm.HasFlag("checked_in"), "체크인 → PreIncident");

            Line("== 2. 1층 둘러보기 (사건 전)");
            yield return Use("i_notice"); yield return Use("i_bell"); yield return Use("i_terminal");
            yield return Use("i_safe"); yield return Use("i_keyrack"); yield return Use("i_entrance");
            yield return Use("i_newspaper"); Check(cm.Has("N01"), "신문 N01");
            yield return Talk("cleaner");
            if (PlayerArms.I != null && P.flashlight != null)
            {
                // first-person hands: torch up, then a reach to the desk bell
                P.flashlight.enabled = true;
                yield return Wait(Walk ? 1.5f : 0.7f);
                yield return Look(new Vector3(0, 0, 6.2f), new Vector3(0, 1.1f, 9.5f), "02b_torch");
                Line("   [arms] " + PlayerArms.I.DebugState());
                var bell = FindInteraction("i_bell");
                yield return Approach(bell, "벨(손 뻗기)");
                float sp = GameUI.Speed; GameUI.Speed = 1f;
                var bc = bell != null ? bell.GetComponentInChildren<Collider>() : null;
                if (bc != null) PlayerArms.I.Reach(bc.bounds.center, null, 1.2f);
                yield return Wait(0.5f);
                yield return Shot("02c_reach");
                Line("   [arms] " + PlayerArms.I.DebugState());
                GameUI.Speed = sp;
                yield return WaitUntilOrTimeout(() => !PlayerArms.I.Busy, 4f, "손 뻗기 종료");
                P.flashlight.enabled = false;
            }
            yield return Look(new Vector3(0, 0, 1.2f), new Vector3(0, 1.4f, 10f), "02_lobby_desk");
            yield return Look(new Vector3(8.0f, 0, 1.2f), new Vector3(12f, 0.8f, 7f), "03_lounge");

            Line("== 3. 2층 · 언쟁(B02)");
            Time.timeScale = Walk ? 1f : 3f;
            yield return Elevator(true);
            yield return WaitUntilOrTimeout(() => cm.Has("W5"), 30f, "언쟁 목격 W5");
            yield return WaitUntilOrTimeout(() => cm.Objective.Contains("201"), 30f, "B02 종료 → 201호 목표");
            yield return Look(new Vector3(0, 10, 1.3f), new Vector3(0, 11.3f, 12f), "04_corridor");

            Line("== 4. 201호 · 지배인 이동(B03)");
            var d201 = World.Comp<Door>("door_201");
            Check(d201 != null && !d201.Locked, "201호 문 열림 가능");
            d201.SetOpen(true, true);
            yield return Use("i_bed201", "침대 (아직 못 잠)");
            Check(cm.Phase == Phase.PreIncident, "B04 전엔 휴식 불가");
            // stand in the corridor facing north to witness the manager
            yield return MoveTo(new Vector3(0.3f, 10.05f, 5.5f));
            yield return SmoothLook(new Vector3(0, 11.3f, 17f));
            yield return WaitUntilOrTimeout(() => cm.HasFlag("beat_B03"), 60f, "B03 시작");
            yield return Wait(1.5f);
            yield return Shot("06_manager_walk");
            yield return WaitUntilOrTimeout(() => cm.HasFlag("beat_B04"), 40f, "B04 (지배인 203호 입실)");
            Check(cm.Has("W1"), "목격 W1 (지배인 → 203호)");
            yield return Use("i_ornament201", "201 청동 장식품"); Check(cm.Has("W4"), "W4");
            yield return Use("i_guide201"); yield return Use("i_wardrobe");
            yield return Look(new Vector3(-2.4f, 10, 5.6f), new Vector3(-6.3f, 10.6f, 3.2f), "05_room201");

            Line("== 5. 21:06 — 비어 있는 프런트");
            var d203 = World.Comp<Door>("door_203");
            yield return Approach(d203, "203호 문");
            Check(d203.Locked, "203호는 잠겨 있음 (사건 전)");
            d203.Interact();
            yield return Wait(Walk ? 1.2f : 0.3f);
            Check(cm.Has("W2"), "203호 문 너머 말소리 W2");
            yield return Elevator(false);
            yield return WaitUntilOrTimeout(() => NPCController.Get("guest").gameObject.activeInHierarchy, 5f, "윤태오가 프런트 앞에 있음");
            yield return Talk("guest");
            Check(cm.Has("W6") && cm.Has("W3"), "W6·W3");
            yield return Use("i_bell", "벨(빈 프런트)");
            yield return Shot("07_empty_desk");

            Line("== 6. 사건 (B05~B06)");
            yield return Elevator(true);
            yield return Use("i_bed201", "침대 → 휴식");
            yield return WaitUntilOrTimeout(() => cm.Phase == Phase.Incident && !EP01Director.I.Busy, 40f, "사건 발생 → Incident");
            yield return Shot("08_wake");
            var scene = World.T("a_c_scene");
            P.Teleport(scene.position + new Vector3(1.6f, 0.05f, 0), -90);
            yield return WaitUntilOrTimeout(() => cm.Phase == Phase.Investigation && !EP01Director.I.Busy, 40f, "집결 장면 → Investigation");
            yield return Look(new Vector3(-2.2f, 10, 9.6f), new Vector3(-4.3f, 10.4f, 11.6f), "09_crime_scene");

            Line("== 7. 1차 수사 — 203호");
            yield return Use("i_body", "시신"); Check(cm.Has("H00"), "H00");
            yield return Use("i_memo", "피해자 메모"); Check(cm.Has("H02"), "H02");
            yield return Use("i_shelf203", "선반 자국"); Check(cm.Has("H03"), "H03");
            yield return Use("i_briefcase"); yield return Use("i_chair");

            Line("== 8. HE1 — 203호의 노크");
            yield return MoveTo(new Vector3(0.2f, 10.05f, 2.5f));
            yield return WaitUntilOrTimeout(() => cm.HasFlag("he1_done"), 10f, "HE1 발동");
            yield return Wait(3f);

            Line("== 9. 린넨실 · HE2");
            var dl = World.Comp<Door>("door_linen"); Check(dl != null && !dl.Locked, "린넨실 열림");
            dl.SetOpen(true, true);
            yield return Talk("cleaner");
            Check(cm.Has("T_C1"), "T_C1");
            yield return Use("i_worklog", "근무일지"); Check(cm.Has("H07"), "H07");
            yield return Wait(0.5f);
            Check(cm.HasFlag("photo_changed"), "HE2 사진 변화");
            yield return Use("i_photo", "바뀐 사진"); Check(cm.Has("H09"), "H09");
            yield return Look(new Vector3(-0.3f, 10, 12.1f), new Vector3(1.4f, 11.6f, 12.1f), "10_photo_changed");
            yield return Talk("cleaner", null, "H07");
            Check(cm.Has("T_C2"), "박미정 증언 T_C2 (H07 제시)");

            Line("== 10. 1층 수사");
            yield return Elevator(false);
            yield return Talk("manager");
            Check(cm.Has("T_M1"), "지배인 알리바이 T_M1");
            if (P.flashlight != null)
            {
                // shine the torch in the manager's face: he shields his eyes
                var mg = NPCController.Get("manager");
                yield return Approach(mg, "지배인(손전등)", 1.6f);
                if (mg != null && mg.head != null) P.LookAtPoint(mg.head.position);
                P.flashlight.enabled = true;
                yield return Wait(Walk ? 2.5f : 1.4f);
                Check(mg != null && mg.Dazzle > 0.5f, $"손전등 눈부심 반응 (dazzle {(mg != null ? mg.Dazzle : 0):0.00})");
                yield return Shot("10b_dazzle");
                P.flashlight.enabled = false;
                yield return Wait(Walk ? 1.5f : 0.3f);
            }
            Line("== 10b. POV 반응 — 지배인");
            yield return PovProbe("manager", true);
            {
                int obs = 0, lines = 0; foreach (var e in GameUI.I.FieldLog) { if (e.obs) obs++; else lines++; }
                Check(lines > 0, $"현장 기록: 들은 대사가 쌓임 ({lines})");
                Check(obs > 0, $"관찰 메모가 기록됨 ({obs})");
                GameUI.I.ToggleFieldLog(true); yield return Wait(Walk ? 2.5f : 0.3f);
                Check(GameUI.I.FieldLogOpen, "현장 기록 패널 열림 (L)");
                yield return UIShot("pov_fieldlog");
                GameUI.I.ToggleFieldLog(false);
            }
            yield return Use("i_terminal", "키 로그"); Check(cm.Has("H01"), "H01");
            yield return Use("i_safe", "금고 앞 라이터"); Check(cm.Has("H06"), "H06");
            yield return Use("i_lostfound", "분실물 서랍"); Check(cm.Has("H08"), "H08");
            var dof = World.Comp<Door>("door_office"); Check(dof != null && !dof.Locked, "사무실 열림");
            dof.SetOpen(true, true);
            yield return Use("i_office_desk", "계약서"); Check(cm.Has("H04"), "H04");
            yield return Use("i_office_cabinet");
            yield return Look(new Vector3(-5f, 0, 12.6f), new Vector3(-5f, 0.8f, 15.2f), "11_office");
            yield return Talk("guest", null, "H06");
            Check(cm.Has("T_Y1") && cm.Has("T_Y2"), "윤태오 T_Y1 → (라이터) T_Y2");
            yield return PovProbe("guest", false);
            yield return Talk("manager", null, "H08");

            Line("== 11. 추론 연결");
            foreach (var pair in new[] { ("T_M1", "W1", "D1"), ("H01", "T_M1", "D2"), ("H02", "H04", "D3"), ("H03", "W4", "D4"), ("H06", "T_Y1", "D5") })
            {
                var d = cm.FindDeduction(pair.Item1, pair.Item2);
                Check(d != null && d.result == pair.Item3, $"연결 {pair.Item1}+{pair.Item2} → {pair.Item3}");
                if (d != null) cm.Give(d.result);
            }
            Check(cm.FindDeduction("H06", "H04") == null, "무관한 연결은 실패");

            Line("== 12. HE3 — 새로운 문");
            Check(cm.CountType("evidence") >= 5, $"증거 {cm.CountType("evidence")}개");
            yield return Elevator(true);
            yield return WaitUntilOrTimeout(() => cm.HasFlag("newdoor_open"), 10f, "HE3 발동");
            yield return Wait(2.5f);
            yield return Look(new Vector3(0.6f, 10, 12.4f), new Vector3(-1.5f, 11.1f, 14.5f), "12_new_door");
            var da = World.Comp<Door>("door_archive"); Check(da != null && da.gameObject.activeInHierarchy, "새 문 존재");
            if (da != null) da.SetOpen(true, true);
            yield return Use("i_archive", "명부"); Check(cm.Has("H10"), "H10");
            yield return Look(new Vector3(-1.9f, 10, 13.5f), new Vector3(-3.5f, 10.8f, 15f), "13_archive");

            Line("== 13. 이현");
            yield return MoveTo(new Vector3(0, 10.05f, 10.5f));
            yield return SmoothLook(World.T("st_glimpse_2").position + Vector3.up * 1.5f);
            HorrorDirector.I.ForceStranger(World.T("st_glimpse_2"));
            yield return null;
            yield return Talk("stranger");
            Check(cm.HasFlag("met_stranger") && cm.Has("T_S1"), "이현 대화");
            yield return StrangerProbe();

            float uiHold = Walk ? 3.5f : 0.5f;
            GameUI.I.Notebook.TestOpen(0); yield return Wait(uiHold); yield return UIShot("13b_board");
            GameUI.I.Notebook.TestOpen(1); yield return Wait(Walk ? 2.5f : 0.3f); yield return UIShot("13b2_evidence");
            GameUI.I.Notebook.TestOpen(3); yield return Wait(Walk ? 2.5f : 0.3f); yield return UIShot("13b3_timeline");
            GameUI.I.Notebook.TestOpen(4); yield return Wait(uiHold); yield return UIShot("13c_dossier");
            GameUI.I.Notebook.TestPerson("guest"); yield return Wait(Walk ? 2.5f : 0.3f); yield return UIShot("13d_dossier_guest");
            GameUI.I.Notebook.TestPerson("manager"); yield return Wait(Walk ? 2.5f : 0.3f); yield return UIShot("13e_dossier_manager");
            GameUI.I.Notebook.TestClose(); yield return Wait(0.3f);

            Line("== 13b. 과거 장면 재구성");
            if (FlashbackDirector.I != null)
            {
                var avail = FlashbackDirector.Available(cm);
                Check(avail.Count >= 3, $"재구성 가능 장면 {avail.Count}개");
                foreach (var fid in Walk ? new[] { "F2", "F5" } : new[] { "F2" })
                {
                    FlashbackDirector.I.Play(fid);
                    { float w = 0; while (w < 3f && GameUI.I.ObjectiveAlpha >= 0.05f) { w += Time.unscaledDeltaTime; yield return null; } }
                    Check(GameUI.I.ObjectiveAlpha < 0.05f, "재구성 중에는 현재 목표가 제목과 겹치지 않음");
                    yield return Wait(Walk ? 6f : 3.2f);
                    yield return Shot("13g_flashback_" + fid);
                    if (!Walk) FlashbackDirector.I.Skip();
                    yield return WaitUntilOrTimeout(() => !FlashbackDirector.I.Playing, Walk ? 90f : 20f, $"재구성 {fid} 종료");
                }
                Check(!GameInput.Locked && !P.Frozen, "재구성 후 조작 복귀");
            }

            Line("== 14. 저장 / 불러오기");
            SaveSystem.Save(cm, P.transform);
            var sd = SaveSystem.Load();
            Check(sd != null && sd.items.Length == cm.Collected.Count && sd.phase == (int)cm.Phase, $"저장 데이터 일치 ({sd?.items.Length} items)");

            Line("== 15. 최종 추리");
            yield return Elevator(false);
            if (Walk)
            {
                var ph = FindInteraction("i_phone");
                yield return Approach(ph, "프런트 전화");
                yield return Pause(0.5f);
                if (ph != null) ph.Interact();
                yield return WaitUntilOrTimeout(() => GameUI.I.Deduction.IsOpen, 8f, "추리 클립보드 열림");
                yield return Wait(3.5f); yield return UIShot("13f_deduction");
                GameUI.I.Deduction.TestClose();
                yield return Wait(0.4f);
            }
            var wrong = EP01Director.I.TestSubmit("guest", "debt", "push", "W5");
            Check(wrong.endingId == "wrong", "오답 → wrong 엔딩");
            yield return Wait(Walk ? 4f : 0.6f); yield return UIShot("14_result_wrong");
            ClickResultButton(1);
            yield return Wait(0.3f);
            var partial = EP01Director.I.TestSubmit("manager", "debt", "ornament", "H07");
            Check(partial.endingId == "partial", "범인만 정답 → partial");
            ClickResultButton(1);
            yield return Wait(0.3f);
            var right = EP01Director.I.TestSubmit("manager", "forgery", "ornament", "H07");
            Check(right.endingId == "correct" && right.Score == 4, "정답 → correct 4/4");
            yield return Wait(Walk ? 5f : 0.6f); yield return UIShot("15_result_correct");
            ClickResultButton(0);
            yield return WaitUntilOrTimeout(() => cm.Phase == Phase.Ending && !EP01Director.I.Busy, 20f, "엔딩 진입");
            Check(!NPCController.Get("manager").gameObject.activeInHierarchy, "NPC 소멸");
            yield return Look(new Vector3(0, 0, 6f), new Vector3(0, 1.2f, 9f), "16_ending_lobby");
            Flush();
            int scene0 = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
            yield return Use("i_receipt", "영수증");
            yield return Wait(1.2f);
            yield return Shot("17_lights_out");
            yield return WaitUntilOrTimeout(() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle != scene0, 40f, "엔딩 후 타이틀로 복귀(씬 재시작)");
            yield return Wait(2f);
            Check(GameUI.I != null && !GameUI.I.Menu.InGame, "타이틀 메뉴 표시");
            yield return Shot("18_title_again");

            yield return Finish();
        }

        IEnumerator Finish()
        {
            Line($"== 결과  PASS {pass} / FAIL {fail} / ERR {errors.Count}");
            Line("수집: " + string.Join(", ", cm.Collected));
            if (Walk) { yield return Wait(3f); recording = false; Line($"   [frames] {frameNo}"); }
            Flush();
            Time.timeScale = 1f;
            GameUI.Speed = 1f;
            DialogueUI.AutoMode = false; NotebookUI.AutoMode = false;
            yield return Wait(1f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        IEnumerator OpenDoor(string id)
        {
            var d = World.Comp<Door>(id);
            if (d == null) { Check(false, $"door {id} exists"); yield break; }
            if (d.IsOpen) yield break;
            yield return Approach(d, "문 " + id, 1.2f);
            yield return Pause(0.4f);
            d.Interact();
            yield return Wait(0.3f);
            yield return WaitIdle();
            if (!d.IsOpen) d.SetOpen(true, true);
        }

        // ============================================================ EP.02 「마지막 주문」
        IEnumerator EP02()
        {
            var D = EP02Director.I;
            float uiHold = Walk ? 4f : 0.5f;
            Line(Walk ? "== 0. EP.02 타이틀 (워크스루 녹화)" : "== 0. EP.02 타이틀");
            yield return Wait(Walk ? 4f : 1.5f);
            yield return Shot("e2_00_title");
            Check(cm != null && cm.Data.caseId == "ep02" && cm.Data.items.Length > 20, "EP.02 사건 데이터 로드");
            Check(D != null, "EP02Director 존재");

            Line("== 1. 도착 (00:40)");
            GameUI.I.Menu.TestNewGame();
            yield return Wait(0.5f);
            Time.timeScale = 1f;
            yield return WaitUntilOrTimeout(() => !DirBusy && !GameInput.Locked, 30f, "인트로 종료");
            yield return Shot("e2_01_entrance");
            Check(cm.Phase == Phase.Arrival, "Phase = Arrival");
            var seat = World.T("a2_player_seat");
            yield return MoveTo(seat.position + new Vector3(-1.1f, 0.05f, 0), 90f);
            yield return WaitUntilOrTimeout(() => cm.HasFlag("beat_B01") && !DialogueRunner.I.Active && !DirBusy, Walk ? 120f : 40f, "주인 인사 → B01");
            yield return Shot("e2_02_table7");
            yield return Use("i_menu", "메뉴판"); Check(cm.HasFlag("saw_menu"), "메뉴 확인");
            yield return Talk("owner");
            yield return WaitUntilOrTimeout(() => cm.HasFlag("beat_B02") && !DirBusy, Walk ? 200f : 60f, "커피 주문 → 언쟁(B02) 종료");
            Check(cm.Phase == Phase.PreIncident && cm.Has("W4"), "주문 → PreIncident, W4");
            Check(cm.Has("W1") && cm.Has("W5"), "언쟁 목격 W1·W5 (카운터 근처)");
            yield return Shot("e2_03_hall");

            Line("== 2. 식당 둘러보기 (사건 전)");
            yield return Use("i_window7"); yield return Use("i_jukebox"); yield return Use("i_tv");
            yield return Use("i_newspaper"); Check(cm.Has("N01"), "신문 N01");
            yield return Talk("stranger"); Check(cm.HasFlag("met_stranger"), "이현과 만남");
            yield return Talk("trucker");
            yield return OpenDoor("door_kitchen");
            yield return Talk("parttime");
            yield return MoveTo(seat.position + new Vector3(-1.1f, 0.05f, 0), -100f);     // back at the window, watching the hall
            yield return SmoothLook(World.T("a2_o_table3").position + Vector3.up * 1.2f, 120f);
            yield return WaitUntilOrTimeout(() => cm.HasFlag("beat_B03b") && !DirBusy, Walk ? 400f : 120f, "서빙(B03) → 뒷문(B03b)");
            // in the real-time walkthrough the beats may fire while the player is still elsewhere — witnessing is optional by design
            if (Walk) Line($"   [witness] W2={cm.Has("W2")} W3={cm.Has("W3")}"); else { Check(cm.Has("W2"), "주인이 직접 서빙 목격 W2"); Check(cm.Has("W3"), "뒷문으로 부축 목격 W3"); }
            yield return Shot("e2_04_after_backdoor");
            yield return WaitUntilOrTimeout(() => cm.HasFlag("beat_B04") && !DirBusy, Walk ? 300f : 90f, "영수증 재발행(B04)");
            if (Walk) Line($"   [witness] W6={cm.Has("W6")}"); else Check(cm.Has("W6"), "프린터 목격 W6");
            yield return Use("i_my_receipt", "내 영수증"); Check(cm.Has("H01"), "재발행 영수증 H01");
            yield return Use("i_window7");

            Line("== 3. 휴식 → 정전 → 비명 (B05)");
            yield return Use("i_seat7", "자리에서 눈 붙이기");
            yield return WaitUntilOrTimeout(() => cm.Phase == Phase.Incident && !DirBusy, 60f, "정전 → Incident");
            yield return Shot("e2_05_blackout");
            Check(World.Comp<Door>("door_back") != null && World.Comp<Door>("door_back").IsOpen, "뒷문 열림");
            yield return OpenDoor("door_kitchen");
            yield return MoveTo(World.T("a2_backdoor_in").position + Vector3.up * 0.05f);
            yield return MoveTo(World.T("a2_freezer_front").position + Vector3.up * 0.05f + Vector3.back * 1.2f);
            yield return WaitUntilOrTimeout(() => cm.Phase == Phase.Investigation && !DirBusy, 60f, "집결 → Investigation");
            yield return Shot("e2_06_freezer");

            Line("== 4. 수사 — 뒷마당");
            yield return Use("i_body", "피해자"); Check(cm.Has("H00"), "H00");
            yield return Use("i_freezer_door", "온도 기록지"); Check(cm.Has("H03"), "H03");
            yield return Use("i_backdoor", "눈 위의 발자국"); Check(cm.Has("H06"), "H06");

            Line("== 5. 수사 — 홀·주방·사무실");
            yield return Use("i_pos", "POS"); Check(cm.Has("H04"), "H04");
            yield return Use("i_printer");
            yield return WaitUntilOrTimeout(() => cm.HasFlag("he1_done"), Walk ? 60f : 20f, "HE1 프린터");
            yield return Use("i_sink", "설거지통"); Check(cm.Has("H05"), "H05");
            yield return Use("i_shelf_med");
            yield return Use("i_photo"); Check(cm.HasFlag("saw_photo"), "개업 사진(변경 전)");
            yield return OpenDoor("door_office");
            yield return Use("i_safe", "금고"); Check(cm.Has("H08"), "H08");
            yield return Use("i_ledger");
            yield return Use("i_truck_victim", "피해자 트럭"); Check(cm.Has("H02"), "H02");
            yield return Use("i_truck_trucker");

            Line("== 6. 진술");
            yield return Talk("owner"); Check(cm.Has("T_O1"), "서지완 T_O1");
            yield return Talk("parttime"); Check(cm.Has("H07") && cm.Has("T_H1"), "하유진 사진 H07, T_H1");
            yield return WaitUntilOrTimeout(() => cm.HasFlag("photo_changed"), 40f, "HE2 사진 변화");
            yield return Talk("parttime", null, "H07"); Check(cm.Has("T_H2"), "사진 제시 → T_H2");
            yield return Talk("trucker"); Check(cm.Has("T_J1"), "정도훈 T_J1");
            yield return Talk("trucker", null, "H02"); Check(cm.Has("T_J2"), "수첩 제시 → T_J2");
            yield return Use("i_photo"); Check(cm.Has("H09"), "변한 사진 H09");
            yield return Talk("owner", null, "H01");
            yield return Talk("owner", null, "W3");
            yield return Talk("stranger");
            Line("== 6b. POV 반응");
            yield return PovProbe("parttime", true);
            yield return PovProbe("trucker", false);
            yield return StrangerProbe();

            Line("== 7. 추론 연결");
            foreach (var pair in new[] { ("T_O1", "W3", "D1"), ("H01", "H04", "D2"), ("H02", "H08", "D3"), ("H05", "H07", "D4") })
            {
                var d = cm.FindDeduction(pair.Item1, pair.Item2);
                Check(d != null && d.result == pair.Item3, $"연결 {pair.Item1}+{pair.Item2} → {pair.Item3}");
                if (d != null) cm.Give(d.result);
            }

            Line("== 8. HE3 — 새로운 문");
            yield return WaitUntilOrTimeout(() => cm.HasFlag("newdoor_open"), 15f, "HE3 발동");
            yield return Wait(2f);
            yield return Look(new Vector3(-0.5f, 0.05f, 12.0f), new Vector3(-3f, 1.2f, 13.7f), "e2_07_new_door");
            var nd = World.Comp<Door>("door_newroom"); Check(nd != null && nd.gameObject.activeInHierarchy, "새 문 존재");
            if (nd != null) nd.SetOpen(true, true);
            yield return Use("i_kitchen_newdoor", "주문표 묶음"); Check(cm.Has("H10"), "H10");

            Line("== 9. 수사 노트 / 재구성");
            GameUI.I.Notebook.TestOpen(0); yield return Wait(uiHold); yield return UIShot("e2_08_board");
            GameUI.I.Notebook.TestOpen(3); yield return Wait(Walk ? 2.5f : 0.3f); yield return UIShot("e2_08b_timeline");
            GameUI.I.Notebook.TestOpen(4); yield return Wait(uiHold); yield return UIShot("e2_08c_dossier");
            GameUI.I.Notebook.TestPerson("owner"); yield return Wait(Walk ? 2.5f : 0.3f); yield return UIShot("e2_08d_dossier_owner");
            GameUI.I.Notebook.TestClose(); yield return Wait(0.3f);
            if (FlashbackDirector.I != null)
            {
                var avail = FlashbackDirector.Available(cm);
                Check(avail.Count >= 3, $"재구성 가능 {avail.Count}개");
                foreach (var fid in Walk ? new[] { "G1", "G3", "G4" } : new[] { "G3" })
                {
                    FlashbackDirector.I.Play(fid);
                    { float w = 0; while (w < 3f && GameUI.I.ObjectiveAlpha >= 0.05f) { w += Time.unscaledDeltaTime; yield return null; } }
                    Check(GameUI.I.ObjectiveAlpha < 0.05f, "재구성 중에는 현재 목표가 제목과 겹치지 않음");
                    yield return Wait(Walk ? 6f : 1.5f);
                    yield return Shot("e2_09_flashback_" + fid);
                    if (!Walk) FlashbackDirector.I.Skip();
                    yield return WaitUntilOrTimeout(() => !FlashbackDirector.I.Playing, Walk ? 90f : 20f, $"재구성 {fid} 종료");
                }
            }

            Line("== 10. 저장 / 불러오기");
            SaveSystem.Save(cm, P.transform);
            var sd = SaveSystem.Load();
            Check(sd != null && sd.caseId == "ep02" && sd.items.Length == cm.Collected.Count, $"EP.02 저장 데이터 일치 ({sd?.items.Length} items)");

            Line("== 11. 최종 추리 (공중전화)");
            if (Walk)
            {
                var ph = FindInteraction("i_payphone");
                yield return Approach(ph, "공중전화");
                yield return Pause(0.5f);
                if (ph != null) ph.Interact();
                yield return WaitUntilOrTimeout(() => GameUI.I.Deduction.IsOpen, 8f, "추리 클립보드 열림");
                yield return Wait(3.5f); yield return UIShot("e2_10_deduction");
                GameUI.I.Deduction.TestClose();
                yield return Wait(0.4f);
            }
            var wrong = D.TestSubmit("trucker", "debt", "freeze", "T_J1");
            Check(wrong.endingId == "wrong", "오답 → wrong 엔딩");
            yield return Wait(Walk ? 4f : 0.6f); yield return UIShot("e2_11_result_wrong");
            ClickResultButton(1);
            yield return Wait(0.3f);
            var right = D.TestSubmit(cm.Data.answer.culprit, cm.Data.answer.motive, cm.Data.answer.method, "H04");
            Check(right.endingId == "correct", "정답 → correct");
            yield return Wait(Walk ? 5f : 0.6f); yield return UIShot("e2_12_result_correct");
            ClickResultButton(0);
            yield return WaitUntilOrTimeout(() => cm.Phase == Phase.Ending && !DirBusy, 20f, "엔딩 진입");
            Check(!NPCController.Get("owner").gameObject.activeInHierarchy, "NPC 소멸");
            yield return Look(new Vector3(2f, 0.05f, 3f), new Vector3(0, 1.1f, 8.6f), "e2_13_ending_hall");
            Flush();
            int scene0 = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
            yield return Use("i_last_receipt", "마지막 영수증");
            yield return Wait(1.2f);
            yield return Shot("e2_14_lights_out");
            yield return WaitUntilOrTimeout(() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle != scene0, 40f, "엔딩 후 타이틀(호텔 씬)로 복귀");
            yield return Wait(2f);
            Check(GameUI.I != null && !GameUI.I.Menu.InGame, "타이틀 메뉴 표시");
            Check(PlayerPrefs.GetInt("lv_ep02_cleared", 0) == 1, "EP.02 클리어 기록");
            yield return Shot("e2_15_title_again");
            yield return Finish();
        }

        // ============================================================ EP.03 「마지막 상영」
        IEnumerator EP03()
        {
            var D = EP03Director.I;
            float uiHold = Walk ? 4f : 0.5f;
            Line(Walk ? "== 0. EP.03 타이틀 (워크스루 녹화)" : "== 0. EP.03 타이틀");
            yield return Wait(Walk ? 4f : 1.5f);
            yield return Shot("e3_00_title");
            Check(cm != null && cm.Data.caseId == "ep03" && cm.Data.items.Length > 20, "EP.03 사건 데이터 로드");
            Check(D != null, "EP03Director 존재");
            Check(ScreenPlayer.I != null, "ScreenPlayer 존재");

            Line("== 1. 도착 (22:10) · 매표소");
            GameUI.I.Menu.TestNewGame();
            yield return Wait(0.5f);
            Time.timeScale = 1f;
            yield return WaitUntilOrTimeout(() => !DirBusy && !GameInput.Locked, 30f, "인트로 종료");
            yield return Shot("e3_01_lobby");
            Check(cm.Phase == Phase.Arrival, "Phase = Arrival");
            var front = World.T("a3_counter_front");
            yield return MoveTo(front.position + Vector3.up * 0.05f, -90f);
            yield return SmoothLook(World.T("a3_o_booth").position + Vector3.up * 1.5f);
            yield return WaitUntilOrTimeout(() => cm.HasFlag("beat_B01") && !DialogueRunner.I.Active, Walk ? 120f : 40f, "매표소 인사 → B01");
            Check(cm.Phase == Phase.PreIncident, "티켓 확인 → PreIncident");
            yield return WaitUntilOrTimeout(() => cm.HasFlag("beat_B02") && !DirBusy, Walk ? 200f : 90f, "로비 언쟁(B02) 종료");
            Check(cm.Has("W1") && cm.Has("W5"), "언쟁 목격 W1·W5 (매표소 근처)");
            yield return Shot("e3_02_argument_after");

            Line("== 2. 로비 둘러보기 (사건 전)");
            yield return Talk("owner");
            yield return Use("i_schedule"); Check(cm.HasFlag("saw_schedule"), "시간표(지우기 전) 확인");
            yield return Use("i_photo"); Check(cm.HasFlag("saw_photo"), "개관 사진(변경 전)");
            yield return Use("i_newspaper"); Check(cm.Has("N01"), "신문 N01");
            yield return Use("i_poster"); yield return Use("i_concession"); yield return Use("i_my_ticket"); yield return Use("i_entrance");
            yield return Talk("critic"); yield return Talk("cleaner");
            yield return MoveTo(World.T("a3_aud_e").position + new Vector3(0, 0.05f, 1.5f));
            yield return Talk("stranger"); Check(cm.HasFlag("met_stranger"), "이현과 만남");
            yield return Use("i_screen");
            yield return MoveTo(front.position + new Vector3(0.6f, 0.05f, 1.2f));
            yield return SmoothLook(World.T("pos_board").position, 120f);
            yield return WaitUntilOrTimeout(() => cm.HasFlag("beat_B03"), Walk ? 200f : 60f, "2회차 종료(B03)");
            yield return WaitUntilOrTimeout(() => cm.HasFlag("owner_up"), Walk ? 200f : 80f, "윤세라 2층으로(23:00)");
            yield return Shot("e3_03_owner_upstairs");
            yield return MoveTo(front.position + new Vector3(0.6f, 0.05f, 1.2f));
            yield return SmoothLook(World.T("pos_board").position, 120f);
            Line($"   [pos] player {P.transform.position} before B04");
            {
                // keep watching the board (a player would turn toward her when she comes down)
                float tw = 0, cap = Walk ? 1200f : 200f;
                var ow = NPCController.Get("owner");
                while (!cm.HasFlag("beat_B04") && tw < cap)
                {
                    tw += Time.unscaledDeltaTime;
                    if (!Walk && ow != null && ow.gameObject.activeInHierarchy && Vector3.Distance(ow.transform.position, World.T("pos_board").position) < 5f)
                        P.LookAtPoint(ow.transform.position + Vector3.up * 1.3f);
                    yield return null;
                }
            }
            Line($"   [pos] player {P.transform.position} after B04");
            Check(cm.HasFlag("beat_B04"), "시간표 지우기(B04)");
            if (Walk) Line($"   [witness] W3={cm.Has("W3")}"); else Check(cm.Has("W3"), "시간표 고치는 모습 목격 W3");
            yield return Shot("e3_04_board_wiped");
            yield return WaitUntilOrTimeout(() => !DirBusy && !NPCController.Get("owner").Walking, 60f, "윤세라 매표소 복귀");
            yield return Use("i_schedule", "시간표(지운 뒤)"); Check(cm.Has("H04"), "H04");
            P.flashlight.enabled = true; yield return null; yield return null;
            Check(cm.HasFlag("torch_on"), "손전등 → torch_on");
            yield return Use("i_schedule_close", "보드 가까이 (손전등)"); Check(cm.Has("H05"), "눌린 자국 H05");
            P.flashlight.enabled = false;

            Line("== 3. 마지막 상영 → 필름 끊김 → 비명 (B05)");
            yield return Use("i_seat77", "7열 7번");
            yield return WaitUntilOrTimeout(() => cm.Phase == Phase.Incident && !DirBusy, 120f, "상영 → Incident");
            Check(cm.Has("W2"), "제목 없는 상영 W2");
            yield return Shot("e3_05_freeze_frame");

            Line("== 4. 2층 영사실 앞 집결 (B06)");
            yield return MoveTo(World.T("a3_stair_top").position + Vector3.up * 0.05f);
            yield return MoveTo(World.T("a3_booth_front").position + new Vector3(1.2f, 0.05f, -0.4f));
            yield return WaitUntilOrTimeout(() => cm.Phase == Phase.Investigation && !DirBusy, 90f, "집결 → Investigation");
            Check(World.Comp<Door>("door_booth") != null && World.Comp<Door>("door_booth").IsOpen, "영사실 문 열림");
            yield return Shot("e3_06_booth");

            Line("== 5. 수사 — 영사실");
            yield return Use("i_body", "피해자"); Check(cm.Has("H00"), "H00");
            yield return Use("i_film_end", "필름 조각"); Check(cm.Has("H01"), "H01");
            yield return Use("i_logbook", "영사 일지"); Check(cm.Has("H03"), "H03");
            yield return Use("i_reel_shelf", "릴 보관함"); Check(cm.Has("H06"), "H06");
            yield return Use("i_projector");
            yield return Use("i_storage"); yield return Use("i_restroom");

            Line("== 6. 수사 — 로비 · 매표소 · 상영관");
            yield return OpenDoor("door_boxoffice");
            yield return Use("i_trash_box", "티켓 폐기함"); Check(cm.Has("H02") && cm.Has("W4"), "H02 · W4");
            yield return Use("i_safe", "매표소 금고"); Check(cm.Has("H08"), "H08");
            yield return MoveTo(World.T("a3_aud_e").position + new Vector3(-2f, 0.05f, 3f));
            yield return SmoothLook(World.T("pos_screen").position, 120f);
            yield return WaitUntilOrTimeout(() => cm.HasFlag("he1_done"), Walk ? 60f : 25f, "HE1 혼자 돌아가는 영사기");
            yield return Wait(Walk ? 5f : 1.2f);
            yield return Shot("e3_07_he1_screen");
            yield return Use("i_stairs");

            Line("== 7. 진술");
            yield return Talk("owner"); Check(cm.Has("T_O1"), "윤세라 T_O1");
            yield return Talk("critic"); Check(cm.Has("T_G1") && cm.Has("H07"), "고태성 T_G1 · 녹음기 H07");
            yield return WaitUntilOrTimeout(() => cm.HasFlag("photo_changed"), 40f, "HE2 사진 변화");
            yield return Talk("critic", null, "H07"); Check(cm.Has("T_G2"), "녹음기 제시 → T_G2");
            yield return Use("i_photo"); Check(cm.Has("H09"), "변한 사진 H09");
            yield return Talk("cleaner", null, "H09"); Check(cm.Has("T_C1"), "사진 제시 → T_C1");
            yield return Talk("cleaner", null, "H05"); Check(cm.Has("T_C2"), "눌린 자국 제시 → T_C2");
            yield return Talk("owner", null, "H05");
            yield return Talk("owner", null, "H08");
            yield return Talk("stranger");
            Line("== 7b. POV 반응");
            yield return PovProbe("cleaner", true);
            yield return PovProbe("critic", false);
            yield return StrangerProbe();

            Line("== 8. 추론 연결");
            foreach (var pair in new[] { ("T_O1", "T_G2", "D1"), ("H04", "H05", "D2"), ("H01", "H08", "D3"), ("H06", "T_C1", "D4"), ("T_G1", "H07", "D5") })
            {
                var d = cm.FindDeduction(pair.Item1, pair.Item2);
                Check(d != null && d.result == pair.Item3, $"연결 {pair.Item1}+{pair.Item2} → {pair.Item3}");
                if (d != null) cm.Give(d.result);
            }

            Line("== 9. HE3 — 영사실의 새 문");
            yield return WaitUntilOrTimeout(() => cm.HasFlag("newdoor_open"), 20f, "HE3 발동");
            yield return Wait(2f);
            yield return Look(new Vector3(1.2f, 4.55f, 8.0f), new Vector3(-2f, 5.6f, 9.0f), "e3_08_new_door");
            var nd = World.Comp<Door>("door_newroom"); Check(nd != null && nd.gameObject.activeInHierarchy, "새 문 존재");
            if (nd != null) nd.SetOpen(true, true);
            yield return Use("i_newdoor_reels", "방문자 릴"); Check(cm.Has("H10"), "H10");

            Line("== 10. 수사 노트 / 재구성");
            GameUI.I.Notebook.TestOpen(0); yield return Wait(uiHold); yield return UIShot("e3_09_board");
            GameUI.I.Notebook.TestOpen(3); yield return Wait(Walk ? 2.5f : 0.3f); yield return UIShot("e3_09b_timeline");
            GameUI.I.Notebook.TestOpen(4); yield return Wait(uiHold);
            GameUI.I.Notebook.TestPerson("owner"); yield return Wait(Walk ? 2.5f : 0.3f); yield return UIShot("e3_09c_dossier_owner");
            GameUI.I.Notebook.TestClose(); yield return Wait(0.3f);
            if (FlashbackDirector.I != null)
            {
                var avail = FlashbackDirector.Available(cm);
                Check(avail.Count >= 4, $"재구성 가능 {avail.Count}개");
                foreach (var fid in Walk ? new[] { "C1", "C3", "C4" } : new[] { "C3" })
                {
                    FlashbackDirector.I.Play(fid);
                    { float w = 0; while (w < 3f && GameUI.I.ObjectiveAlpha >= 0.05f) { w += Time.unscaledDeltaTime; yield return null; } }
                    Check(GameUI.I.ObjectiveAlpha < 0.05f, "재구성 중에는 현재 목표가 제목과 겹치지 않음");
                    yield return Wait(Walk ? 6f : 1.5f);
                    yield return Shot("e3_10_flashback_" + fid);
                    if (!Walk) FlashbackDirector.I.Skip();
                    yield return WaitUntilOrTimeout(() => !FlashbackDirector.I.Playing, Walk ? 90f : 20f, $"재구성 {fid} 종료");
                }
            }

            Line("== 11. 저장 / 불러오기");
            SaveSystem.Save(cm, P.transform);
            var sd = SaveSystem.Load();
            Check(sd != null && sd.caseId == "ep03" && sd.items.Length == cm.Collected.Count, $"EP.03 저장 데이터 일치 ({sd?.items.Length} items)");

            Line("== 12. 최종 추리 (매표소 인터폰)");
            if (Walk)
            {
                var ic = FindInteraction("i_intercom");
                yield return Approach(ic, "인터폰");
                yield return Pause(0.5f);
                if (ic != null) ic.Interact();
                yield return WaitUntilOrTimeout(() => GameUI.I.Deduction.IsOpen, 8f, "추리 클립보드 열림");
                yield return Wait(3.5f); yield return UIShot("e3_11_deduction");
                GameUI.I.Deduction.TestClose();
                yield return Wait(0.4f);
            }
            var wrong = D.TestSubmit("critic", "revenge", "blunt", "T_G1");
            Check(wrong.endingId == "wrong", "오답 → wrong 엔딩");
            yield return Wait(Walk ? 4f : 0.6f); yield return UIShot("e3_12_result_wrong");
            Check(RecordCollapse.Left(cm) == 2, $"추리 기회 2 / 3 표시 (남은 {RecordCollapse.Left(cm)})");
            ClickResultButton(1);
            yield return Wait(0.3f);
            Line("== 12b. 기록 붕괴 (오답 3회)");
            D.TestSubmit("stranger", "none", "poison", "T_S1"); yield return Wait(0.4f); ClickResultButton(1); yield return Wait(0.3f);
            D.TestSubmit("cleaner", "inherit", "shock", "N01");
            yield return WaitUntilOrTimeout(() => GameUI.I.Deduction.CollapseOpen, 15f, "기록 붕괴 화면");
            yield return Wait(Walk ? 4f : 0.6f); yield return UIShot("e3_12b_collapse");
            GameUI.I.Deduction.TestCollapseButton(0);
            yield return WaitUntilOrTimeout(() => !GameUI.I.Deduction.CollapseOpen && RecordCollapse.Wrong(cm) == 0 && cm.Phase == Phase.Investigation && GameUI.I.Menu.InGame, 15f, "마지막 저장에서 다시 → 기회 3 / 3 복구");
            yield return WaitIdle();
            var right = D.TestSubmit(cm.Data.answer.culprit, cm.Data.answer.motive, cm.Data.answer.method, "H07");
            Check(right.endingId == "correct", "정답 → correct");
            yield return Wait(Walk ? 5f : 0.6f); yield return UIShot("e3_13_result_correct");
            ClickResultButton(0);
            yield return WaitUntilOrTimeout(() => cm.Phase == Phase.Ending && !DirBusy, 25f, "엔딩 진입");
            Check(!NPCController.Get("owner").gameObject.activeInHierarchy, "NPC 소멸");
            Check(ScreenPlayer.I != null && ScreenPlayer.I.Current == "scr_end", "스크린: 다음 상영 ???");
            yield return Shot("e3_14_ending_hall");
            Flush();
            int scene0 = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
            yield return Use("i_last_ticket", "마지막 티켓");
            yield return Wait(1.2f);
            yield return Shot("e3_15_ticket");
            yield return WaitUntilOrTimeout(() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle != scene0, 45f, "엔딩 후 타이틀(호텔 씬)로 복귀");
            yield return Wait(2f);
            Check(GameUI.I != null && !GameUI.I.Menu.InGame, "타이틀 메뉴 표시");
            Check(PlayerPrefs.GetInt("lv_ep03_cleared", 0) == 1, "EP.03 클리어 기록");
            yield return Shot("e3_16_title_again");
            yield return Finish();
        }

        void ClickResultButton(int index)
        {
            var root = GameObject.Find("CaseRecord");
            if (root == null) { Check(false, "결과 화면"); return; }
            var buttons = root.GetComponentsInChildren<UnityEngine.UI.Button>();
            Check(buttons.Length > index, $"결과 버튼 {index}");
            if (buttons.Length > index) buttons[index].onClick.Invoke();
        }

        void OnApplicationQuit() { Flush(); }
    }
}

