using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LastVisitor.EditorTools
{
    /// <summary>
    /// Renders each character (posed, lit) into Resources/UI: portrait_&lt;id&gt;.png (head, toned like an old photo)
    /// and ill_&lt;id&gt;.png (full body with alpha) — used by the dialogue, case file and result screens.
    /// </summary>
    public static class CharacterPortraits
    {
        const string UiDir = ModelLibrary.Root + "/Resources/UI";
        static readonly Vector3 Stage = new Vector3(400f, -200f, 400f);
        /// <summary>Full-colour, untoned 2× renders for the illustration pass (Tools/illustrate.py → Resources/UI).</summary>
        public const string RawDir = "ArtSource/renders";
        /// <summary>When set, Render() only writes the raw renders and leaves the finished illustrations alone.</summary>
        public static bool RawMode;

        public static void Render(NPCController npc, string id)
        {
            if (npc == null || npc.head == null) return;
            var root = npc.transform;
            var oldPos = root.position; var oldRot = root.rotation;
            root.position = Stage; root.rotation = Quaternion.identity;
            npc.ApplyPoseImmediate(id == "manager" || id == "owner" ? NpcPose.HandsClasped : id == "guest" || id == "trucker" ? NpcPose.HandsInPockets : id == "cleaner" || id == "parttime" ? NpcPose.Nervous : NpcPose.Idle);
            if (npc.face != null) { npc.face.Init(); npc.face.ApplyExpression(); }

            var rig = new GameObject("__PortraitRig");
            rig.transform.position = Stage;
            Light L(string n, Vector3 p, Color c, float i, float range)
            {
                var g = new GameObject(n); g.transform.SetParent(rig.transform, false); g.transform.position = Stage + p;
                var l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.intensity = i; l.range = range; l.shadows = LightShadows.None;
                return l;
            }
            float H = npc.head.position.y - Stage.y + 0.12f;
            L("Key", new Vector3(-0.9f, H + 0.3f, 1.1f), new Color(1f, 0.88f, 0.74f), 14f, 6f);
            L("Fill", new Vector3(1.1f, H - 0.2f, 1.2f), new Color(0.55f, 0.65f, 0.8f), 5f, 6f);
            L("Rim", new Vector3(0.3f, H + 0.5f, -1.2f), new Color(0.9f, 0.85f, 0.8f), 9f, 5f);
            L("Low", new Vector3(0f, 0.6f, 1.6f), new Color(1f, 0.8f, 0.6f), 3f, 5f);

            var camGo = new GameObject("__PortraitCam"); camGo.transform.SetParent(rig.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0);
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 20f;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false; data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            bool fog = RenderSettings.fog; RenderSettings.fog = false;
            var amb = RenderSettings.ambientLight; RenderSettings.ambientLight = new Color(0.22f, 0.21f, 0.2f);

            // portrait: head and shoulders, looking slightly off-axis
            Vector3 eye = npc.head.position + Vector3.up * 0.06f;
            cam.fieldOfView = 24f;
            cam.transform.position = eye + new Vector3(0.24f, 0.0f, 1.08f);
            cam.transform.LookAt(eye + Vector3.down * 0.09f);
            if (RawMode)
            {
                Directory.CreateDirectory(RawDir);
                var rawP = Shoot(cam, 2048, 2560, true);
                File.WriteAllBytes($"{RawDir}/portrait_{id}.png", rawP.EncodeToPNG()); Object.DestroyImmediate(rawP);
            }
            var portrait = Shoot(cam, 512, 640, true);
            Tone(portrait, id == "stranger" ? 0.85f : 0.62f);
            if (!RawMode) File.WriteAllBytes($"{UiDir}/portrait_{id}.png", portrait.EncodeToPNG());

            // full-body illustration (alpha), three-quarter view
            float h = npc.head.position.y - Stage.y + 0.2f;
            cam.fieldOfView = 26f;
            cam.transform.position = Stage + new Vector3(0.9f, h * 0.58f, 3.9f * h / 1.8f);
            cam.transform.LookAt(Stage + new Vector3(0, h * 0.5f, 0));
            if (RawMode)
            {
                var rawI = Shoot(cam, 1680, 3360, true);
                File.WriteAllBytes($"{RawDir}/ill_{id}.png", rawI.EncodeToPNG()); Object.DestroyImmediate(rawI);
            }
            var ill = Shoot(cam, 560, 1120, true);
            if (!RawMode) File.WriteAllBytes($"{UiDir}/ill_{id}.png", ill.EncodeToPNG());

            Object.DestroyImmediate(portrait); Object.DestroyImmediate(ill);
            RenderSettings.fog = fog; RenderSettings.ambientLight = amb;
            Object.DestroyImmediate(rig);
            root.position = oldPos; root.rotation = oldRot;
            if (!RawMode) foreach (var f in new[] { $"{UiDir}/portrait_{id}.png", $"{UiDir}/ill_{id}.png" })
            {
                AssetDatabase.ImportAsset(f, ImportAssetOptions.ForceUpdate);
                var ti = AssetImporter.GetAtPath(f) as TextureImporter;
                if (ti != null) { ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.wrapMode = TextureWrapMode.Clamp; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.SaveAndReimport(); }
            }
        }

        /// <summary>
        /// Re-render every character of the three scenes as raw 2× colour images (ArtSource/renders) without
        /// touching the scenes or the finished illustrations. Then run Tools/illustrate.py.
        /// </summary>
        [MenuItem("마지막 방문자/R. 인물 일러스트 원본 렌더 (2×)", priority = 35)]
        public static void RenderAllRaw()
        {
            var scenes = new[] { ("Assets/_Project/Scenes/Hotel.unity", 1), ("Assets/_Project/Scenes/Diner.unity", 2), ("Assets/_Project/Scenes/Cinema.unity", 3) };
            int n = 0;
            RawMode = true;
            try
            {
                foreach (var (path, ep) in scenes)
                {
                    if (!File.Exists(path)) continue;
                    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path);
                    foreach (var npc in Object.FindObjectsByType<NPCController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    {
                        string id = npc.npcId;
                        if (string.IsNullOrEmpty(id) || id.StartsWith("photo_") || npc.head == null) continue;
                        string outId = ep == 1 ? id : ep == 2 ? (id == "victim" || id == "stranger" ? "ep02_" + id : id) : "ep03_" + id;
                        bool was = npc.gameObject.activeSelf; npc.gameObject.SetActive(true);
                        var body = npc.body; Vector3 bp = body != null ? body.localPosition : Vector3.zero; Quaternion br = body != null ? body.localRotation : Quaternion.identity;
                        Render(npc, outId); n++;
                        if (body != null) { body.localPosition = bp; body.localRotation = br; }
                        npc.gameObject.SetActive(was);
                    }
                }
            }
            finally { RawMode = false; }
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
            Debug.Log($"[Portraits] raw renders: {n} → {RawDir}");
        }

        /// <summary>
        /// The 1998 staff photograph, shot in the lobby in front of the front desk with the real characters:
        /// A = four staff, B = the same photo with the pale fifth figure. Written to Art/Textures (wall frame)
        /// and Resources/UI/thumb_H09 (evidence thumbnail, B).
        /// </summary>
        public class PhotoSpec
        {
            public (string id, NpcPose pose, float x, float z, float yaw)[] row;    // ids from npcs or temp avatars
            public (float h, string id)[] temps = new (float, string)[0];           // (height, id) avatars to instantiate just for the photo
            public string strangerId = "stranger"; public Vector3 strangerPos; public float strangerYaw = 184f;
            public Vector3 camPos, camLook, flashPos; public float fov = 36f;
            public string outA, outB, thumb;
        }

        public static void GroupPhoto(System.Collections.Generic.Dictionary<string, NPCController> npcs, Transform npcRoot)
        {
            GroupPhoto(npcs, npcRoot, new PhotoSpec
            {
                row = new[] { ("staff_b", NpcPose.Idle, -1.35f, 7.9f + 1.35f * 0.12f, 180f - 1.35f * 4f), ("manager", NpcPose.HandsClasped, -0.45f, 7.9f + 0.45f * 0.12f, 180f - 0.45f * 4f),
                              ("staff_a", NpcPose.Idle, 0.45f, 7.9f + 0.45f * 0.12f, 180f + 0.45f * 4f), ("cleaner", NpcPose.Nervous, 1.3f, 7.9f + 1.3f * 0.12f, 180f + 1.3f * 4f) },
                temps = new[] { (1.76f, "staff_a"), (1.63f, "staff_b") },
                strangerPos = new Vector3(1.92f, 0, 8.85f), strangerYaw = 184f,
                camPos = new Vector3(0.1f, 1.42f, 4.0f), camLook = new Vector3(0.1f, 1.45f, 8.4f), flashPos = new Vector3(0.2f, 1.7f, 4.3f), fov = 36f,
                outA = ModelLibrary.Root + "/Art/Textures/P_GroupPhoto_A.png", outB = ModelLibrary.Root + "/Art/Textures/P_GroupPhoto_B.png", thumb = UiDir + "/thumb_H09.png",
            });
        }

        public static void GroupPhoto(System.Collections.Generic.Dictionary<string, NPCController> npcs, Transform npcRoot, PhotoSpec spec)
        {
            var temps = new System.Collections.Generic.List<GameObject>();
            NPCController Temp(string id, float height)
            {
                if (!CharacterRig.HasModel(id)) return null;
                var go = new GameObject("Photo_" + id); go.transform.SetParent(npcRoot, false);
                var n = go.AddComponent<NPCController>(); n.npcId = "photo_" + id;
                CharacterRig.Setup(n, go.transform, id, height);
                temps.Add(go);
                return n;
            }
            var row = new System.Collections.Generic.List<(NPCController n, NpcPose pose, float x, float z, float yaw)>();
            NPCController N(string id) => npcs.TryGetValue(id, out var v) ? v : null;
            var tempMap = new System.Collections.Generic.Dictionary<string, NPCController>();
            foreach (var (h, id) in spec.temps) { var t = Temp(id, h); if (t != null) tempMap[id] = t; }
            foreach (var (id, pose, x, z, yaw) in spec.row)
            {
                var n = tempMap.TryGetValue(id, out var tn) ? tn : N(id);
                if (n != null) row.Add((n, pose, x, z, yaw));
            }
            var stranger = N(spec.strangerId);

            var saved = new System.Collections.Generic.Dictionary<NPCController, (Vector3, Quaternion)>();
            foreach (var (n, pose, x, z, yaw) in row)
            {
                saved[n] = (n.transform.position, n.transform.rotation);
                n.transform.position = new Vector3(x, 0, z);
                n.transform.rotation = Quaternion.Euler(0, yaw, 0);
                n.ApplyPoseImmediate(pose);
                if (n.face != null) { n.face.Init(); n.face.ApplyExpression(); }
            }
            if (stranger != null)
            {
                saved[stranger] = (stranger.transform.position, stranger.transform.rotation);
                stranger.transform.position = spec.strangerPos;
                stranger.transform.rotation = Quaternion.Euler(0, spec.strangerYaw, 0);
                stranger.ApplyPoseImmediate(NpcPose.Idle);
                stranger.gameObject.SetActive(false);
            }

            var rig = new GameObject("__PhotoRig");
            var flashGo = new GameObject("Flash"); flashGo.transform.SetParent(rig.transform, false);
            flashGo.transform.position = spec.flashPos;
            var flash = flashGo.AddComponent<Light>(); flash.type = LightType.Point; flash.color = new Color(1f, 0.95f, 0.88f); flash.intensity = 10f; flash.range = 9f; flash.shadows = LightShadows.Soft;
            var camGo = new GameObject("__PhotoCam"); camGo.transform.SetParent(rig.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox; cam.nearClipPlane = 0.1f; cam.farClipPlane = 60f; cam.fieldOfView = spec.fov;
            cam.transform.position = spec.camPos;
            cam.transform.LookAt(spec.camLook);
            var data = cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = false; data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            bool fog = RenderSettings.fog; RenderSettings.fog = false;
            var amb = RenderSettings.ambientLight; RenderSettings.ambientLight = new Color(0.30f, 0.29f, 0.27f);

            var a = Shoot(cam, 800, 600, false); OldPhoto(a, 0.0f);
            File.WriteAllBytes(spec.outA, a.EncodeToPNG());
            if (stranger != null) stranger.gameObject.SetActive(true);
            var b = Shoot(cam, 800, 600, false); OldPhoto(b, stranger != null ? 1f : 0f);
            File.WriteAllBytes(spec.outB, b.EncodeToPNG());
            var th = Downscale(b, 360, 270);
            File.WriteAllBytes(spec.thumb, th.EncodeToPNG());
            Object.DestroyImmediate(a); Object.DestroyImmediate(b); Object.DestroyImmediate(th);

            RenderSettings.fog = fog; RenderSettings.ambientLight = amb;
            Object.DestroyImmediate(rig);
            foreach (var kv in saved) { kv.Key.transform.position = kv.Value.Item1; kv.Key.transform.rotation = kv.Value.Item2; kv.Key.gameObject.SetActive(true); }
            foreach (var g in temps) Object.DestroyImmediate(g);
            foreach (var f in new[] { spec.outA, spec.outB, spec.thumb })
                AssetDatabase.ImportAsset(f, ImportAssetOptions.ForceUpdate);
        }

        /// <summary>
        /// EP.02 H07: the part-timer's phone selfie in the back alley (01:17) — her face in the near corner, and through the open back
        /// door the owner carrying the tray toward the hall. Written as a 360x270 evidence thumbnail (phone look: cool, noisy, flash).
        /// </summary>
        public static void PhoneSelfie(System.Collections.Generic.Dictionary<string, NPCController> npcs, Vector3 selfiePos, float selfieYaw,
                                       Vector3 ownerPos, float ownerYaw, Vector3 camPos, Vector3 camLook, Door backDoor, string outThumb)
        {
            if (!npcs.TryGetValue("parttime", out var h) || !npcs.TryGetValue("owner", out var o)) return;
            var saved = new System.Collections.Generic.Dictionary<NPCController, (Vector3, Quaternion)> { [h] = (h.transform.position, h.transform.rotation), [o] = (o.transform.position, o.transform.rotation) };
            h.transform.position = selfiePos; h.transform.rotation = Quaternion.Euler(0, selfieYaw, 0); h.ApplyPoseImmediate(NpcPose.Idle);
            o.transform.position = ownerPos; o.transform.rotation = Quaternion.Euler(0, ownerYaw, 0); o.ApplyPoseImmediate(NpcPose.HandsClasped);
            foreach (var n in new[] { h, o }) if (n.face != null) { n.face.Init(); n.face.ApplyExpression(); }
            // raise her right arm toward the phone (selfie)
            if (h.upperArmR != null) h.upperArmR.localRotation = h.upperArmR.localRotation * Quaternion.Euler(-70, 0, -40);
            Transform leaf = backDoor != null ? backDoor.transform.Find("Leaf") : null;
            Quaternion leafRot = leaf != null ? leaf.localRotation : Quaternion.identity;
            if (leaf != null) leaf.localRotation = leafRot * Quaternion.Euler(0, backDoor.openAngle, 0);

            var rig = new GameObject("__SelfieRig");
            var flashGo = new GameObject("Flash"); flashGo.transform.SetParent(rig.transform, false);
            flashGo.transform.position = camPos + Vector3.up * 0.05f;
            var flash = flashGo.AddComponent<Light>(); flash.type = LightType.Point; flash.color = new Color(0.92f, 0.95f, 1f); flash.intensity = 5f; flash.range = 4f;
            var camGo = new GameObject("__SelfieCam"); camGo.transform.SetParent(rig.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.02f, 0.025f, 0.04f);
            cam.nearClipPlane = 0.08f; cam.farClipPlane = 40f; cam.fieldOfView = 72f;
            cam.transform.position = camPos; cam.transform.LookAt(camLook);
            var data = cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = false; data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            bool fog = RenderSettings.fog; RenderSettings.fog = false;
            var amb = RenderSettings.ambientLight; RenderSettings.ambientLight = new Color(0.12f, 0.13f, 0.17f);

            var a = Shoot(cam, 720, 540, false);
            PhoneLook(a);
            var th = Downscale(a, 360, 270);
            File.WriteAllBytes(outThumb, th.EncodeToPNG());
            Object.DestroyImmediate(a); Object.DestroyImmediate(th);

            RenderSettings.fog = fog; RenderSettings.ambientLight = amb;
            Object.DestroyImmediate(rig);
            if (leaf != null) leaf.localRotation = leafRot;
            foreach (var kv in saved) { kv.Key.transform.position = kv.Value.Item1; kv.Key.transform.rotation = kv.Value.Item2; kv.Key.ApplyPoseImmediate(NpcPose.Idle); }
            AssetDatabase.ImportAsset(outThumb, ImportAssetOptions.ForceUpdate);
        }

        /// <summary>Cheap phone camera at night: cool white balance, lifted shadows, luminance noise, slight soft focus.</summary>
        static void PhoneLook(Texture2D t)
        {
            var px = t.GetPixels(); int w = t.width, h = t.height;
            var src = (Color[])px.Clone();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color c = Color.black; int n = 0;
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                        { int xx = Mathf.Clamp(x + dx, 0, w - 1), yy = Mathf.Clamp(y + dy, 0, h - 1); c += src[yy * w + xx]; n++; }
                    c /= n;
                    c = new Color(Mathf.Pow(c.r, 0.9f) * 0.92f + 0.05f, Mathf.Pow(c.g, 0.9f) * 0.95f + 0.055f, Mathf.Pow(c.b, 0.88f) * 1.0f + 0.07f);
                    float grain = (Random.value - 0.5f) * 0.11f;
                    c += new Color(grain, grain, grain);
                    c.a = 1f;
                    px[y * w + x] = c;
                }
            t.SetPixels(px); t.Apply();
        }

        /// <summary>1998 print: faded, warm, grainy, soft, with a light leak and a dark vignette. ghost = pale figure emphasis.</summary>
        static void OldPhoto(Texture2D t, float ghost)
        {
            var px = t.GetPixels(); int w = t.width, h = t.height;
            var src = (Color[])px.Clone();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // soft focus: 3x3 box
                    Color c = Color.black; int n = 0;
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                        { int xx = Mathf.Clamp(x + dx, 0, w - 1), yy = Mathf.Clamp(y + dy, 0, h - 1); c += src[yy * w + xx]; n++; }
                    c /= n;
                    // lift blacks / crush whites (faded print)
                    c = new Color(Mathf.Pow(c.r, 0.85f) * 0.86f + 0.09f, Mathf.Pow(c.g, 0.85f) * 0.84f + 0.08f, Mathf.Pow(c.b, 0.85f) * 0.78f + 0.06f);
                    float g = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                    var sep = new Color(g * 1.10f, g * 0.96f, g * 0.80f);
                    c = Color.Lerp(c, sep, 0.72f);
                    float u = (x / (float)w - 0.5f) * 2f, v = (y / (float)h - 0.5f) * 2f;
                    float vig = Mathf.Clamp01(1f - 0.5f * (u * u + v * v) * (0.6f + 0.4f * (u * u + v * v)));
                    float leak = Mathf.Clamp01(1f - Mathf.Abs(u - 0.9f) * 1.6f) * Mathf.Clamp01(1f - Mathf.Abs(v + 0.7f) * 1.1f) * 0.22f;
                    float grain = (Mathf.PerlinNoise(x * 0.9f, y * 0.9f) - 0.5f) * 0.09f + (Random.value - 0.5f) * 0.05f;
                    c = c * vig + new Color(leak * 1.0f, leak * 0.6f, leak * 0.3f) + new Color(grain, grain, grain);
                    c.a = 1f;
                    px[y * w + x] = c;
                }
            t.SetPixels(px); t.Apply();
        }

        static Texture2D Downscale(Texture2D src, int w, int h)
        {
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(src, rt);
            var old = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
            RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt);
            return t;
        }

        static Texture2D Shoot(Camera cam, int w, int h, bool alpha)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 1;
            cam.targetTexture = rt;
            cam.Render(); cam.Render();   // first render warms shader variants (otherwise the first portrait comes out black)
            var old = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = old; cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            return tex;
        }

        /// <summary>Old-photo toning: partial desaturation, warm shift, soft vignette, paper backdrop.</summary>
        static void Tone(Texture2D t, float strength)
        {
            var px = t.GetPixels();
            int w = t.width, h = t.height;
            var paper = new Color(0.58f, 0.55f, 0.50f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var c = px[y * w + x];
                    float a = c.a;
                    float u = (x / (float)w - 0.5f) * 2f, v = (y / (float)h - 0.5f) * 2f;
                    float vig = Mathf.Clamp01(1f - 0.55f * (u * u + v * v));
                    var bg = paper * (0.75f + 0.25f * vig) * (0.9f + 0.1f * Mathf.PerlinNoise(x * 0.07f, y * 0.07f));
                    var col = Color.Lerp(bg, c, a);
                    float g = col.r * 0.3f + col.g * 0.59f + col.b * 0.11f;
                    var sep = new Color(g * 1.08f, g * 0.95f, g * 0.78f);
                    col = Color.Lerp(col, sep, strength) * vig;
                    col.a = 1f;
                    px[y * w + x] = col;
                }
            t.SetPixels(px); t.Apply();
        }
    }
}
