using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LastVisitor
{
    /// <summary>
    /// EP.01 horror layer. Every event is tied to case progress and never removes evidence:
    ///  HE1 203호의 노크, HE2 바뀐 사진, HE3 새로운 문, 공포 레벨(조명/드론), 이현의 출몰.
    /// HE4(마지막 체크아웃)는 엔딩 연출이라 EP01Director가 담당한다.
    /// </summary>
    public class HorrorDirector : MonoBehaviour
    {
        public static HorrorDirector I { get; private set; }

        CaseManager cm => CaseManager.I;
        FirstPersonController P => FirstPersonController.I;
        bool busy;
        float strangerSeenT, strangerAwayT, nextGlimpse;
        bool strangerOut, strangerSeen;
        readonly List<FlickerLight> lights = new List<FlickerLight>();

        void Awake() { I = this; }

        void Start()
        {
            lights.AddRange(FindObjectsByType<FlickerLight>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            cm.FlagSet += OnFlag;
            cm.ItemAdded += _ => UpdateFear();
            cm.PhaseChanged += _ => UpdateFear();
            nextGlimpse = Time.time + 25f;
        }

        public void ApplyWorldState()
        {
            bool changed = cm.HasFlag("photo_changed");
            World.SetActive("photo_a", !changed);
            World.SetActive("photo_b", changed);
            bool door = cm.HasFlag("newdoor_open");
            World.SetActive("newdoor_root", door);
            World.SetActive("newdoor_wall", !door);
            UpdateFear();
        }

        void UpdateFear()
        {
            int f = 0;
            if (cm.Phase >= Phase.Incident) f = 1;
            if (cm.Phase >= Phase.Investigation && cm.CountType("evidence") >= 4) f = 2;
            if (cm.HasFlag("newdoor_open")) f = 3;
            if (cm.Phase >= Phase.Ending) f = 0;
            FlickerLight.Fear = f;
            AudioManager.SetFear(Mathf.RoundToInt(f * MenuUI.HorrorIntensity));
        }

        void OnFlag(string f)
        {
            if (f == "photo_changed" || f == "newdoor_open") ApplyWorldState();
        }

        void Update()
        {
            if (P == null || cm == null || !GameUI.I.Menu.InGame) return;
            if (cm.Phase != Phase.Investigation) { StrangerTick(); return; }

            // HE2: the photo changes once the cleaner's log is found (player is in the linen room, can't see it)
            if (!cm.HasFlag("photo_changed") && cm.Has("H07")) cm.SetFlag("photo_changed");

            // HE1: knock from 203 after 2+ evidence, while the player walks the 2F corridor
            if (!busy && !cm.HasFlag("he1_done") && cm.CountType("evidence") >= 2 && P.OnSecondFloor)
            {
                var door = World.Comp<Door>("door_203");
                var p203 = World.T("pos_203_door");
                if (door != null && p203 != null)
                {
                    float d = Vector3.Distance(P.transform.position, p203.position);
                    bool inCorridor = Mathf.Abs(P.transform.position.x - p203.position.x) < 3.5f;
                    if (inCorridor && d > 4f && d < 11f) StartCoroutine(HE1(door, p203));
                }
            }

            // HE3: a new door appears next to 203 when 5+ evidence are collected and the player arrives on 2F
            if (!busy && !cm.HasFlag("newdoor_open") && cm.CountType("evidence") >= 5 && cm.HasFlag("arrived_2F_recent"))
                StartCoroutine(HE3());

            StrangerTick();
        }

        IEnumerator HE1(Door door, Transform p203)
        {
            busy = true;
            cm.SetFlag("he1_done");
            if (door.IsOpen) { door.SetOpen(false, false, 2.2f); yield return new WaitForSeconds(2.6f); }
            else yield return new WaitForSeconds(0.5f);
            AudioManager.PlayAt("sfx_knock", p203.position, 1f, 18f);
            yield return new WaitForSeconds(1.2f);
            GameUI.I.Subtitle("", "(203호 안쪽에서 노크 소리가 난다)", 3f);
            var l = World.Comp<FlickerLight>("light_203");
            if (l != null) l.Burst(2.5f);
            yield return new WaitForSeconds(1.5f);
            busy = false;
        }

        IEnumerator HE3()
        {
            busy = true;
            cm.ClearFlag("arrived_2F_recent");
            foreach (var l in lights) if (l != null && l.transform.position.y > 5f) l.Burst(1.6f);
            AudioManager.Play2D("sfx_flicker", 0.8f);
            yield return new WaitForSeconds(0.8f);
            cm.SetFlag("newdoor_open");
            AudioManager.Play2D("sfx_stinger", 0.5f);
            yield return new WaitForSeconds(1.2f);
            GameUI.I.Subtitle("", "(203호 옆 벽에… 아까는 없던 문이 있다)", 4f);
            cm.SetObjective("복도에 나타난 문을 확인하자");
            busy = false;
        }

        // ------------------------------------------------------------ 이현 (stranger) glimpses
        void StrangerTick()
        {
            var s = NPCController.Get("stranger");
            if (s == null) return;
            bool allowed = (cm.Phase == Phase.PreIncident && cm.HasFlag("beat_B02")) || cm.Phase == Phase.Investigation;
            if (!allowed || DialogueRunner.I.Active && !s.Talking)
            {
                if (strangerOut && !s.Talking) HideStranger(s);
                return;
            }
            if (s.Talking) { strangerAwayT = 0; return; }

            if (!strangerOut)
            {
                if (Time.time < nextGlimpse) return;
                var spot = PickGlimpseSpot();
                if (spot == null) { nextGlimpse = Time.time + 5f; return; }
                s.Place(spot);
                s.FaceTowards(P.transform.position);
                strangerOut = true; strangerSeen = false; strangerSeenT = 0; strangerAwayT = 0;
                return;
            }

            bool visible = InView(s.transform.position + Vector3.up * 1.5f, 18f);
            float dist = Vector3.Distance(P.transform.position, s.transform.position);
            s.FaceTowards(P.transform.position);
            if (visible) { strangerSeenT += Time.deltaTime; strangerAwayT = 0; if (strangerSeenT > 0.4f) strangerSeen = true; }
            else if (strangerSeen && dist > 2.5f)
            {
                strangerAwayT += Time.deltaTime;
                if (strangerAwayT > 0.8f) { HideStranger(s); AudioManager.Play2D("sfx_whisper", 0.35f * MenuUI.HorrorIntensity); }
            }
            // give up after a while if never noticed
            if (!strangerSeen && Time.time > nextGlimpse + 50f) HideStranger(s);
        }

        /// <summary>Playtest/debug: place the stranger at a spot and keep him there until seen and left.</summary>
        public void ForceStranger(Transform spot)
        {
            var s = NPCController.Get("stranger");
            s.Place(spot);
            strangerOut = true; strangerSeen = true; strangerSeenT = 1f; strangerAwayT = 0;
            nextGlimpse = Time.time + 999f;
        }

        void HideStranger(NPCController s)
        {
            s.Hide();
            strangerOut = false;
            nextGlimpse = Time.time + Random.Range(45f, 90f);
        }

        Transform PickGlimpseSpot()
        {
            var cand = new List<Transform>();
            for (int i = 1; i <= 8; i++)
            {
                var t = World.Get("st_glimpse_" + i);
                if (t == null) continue;
                bool sameFloor = (t.transform.position.y > 5f) == P.OnSecondFloor;
                float d = Vector3.Distance(t.transform.position, P.transform.position);
                if (sameFloor && d > 5f && d < 16f && !InView(t.transform.position + Vector3.up * 1.5f, 30f)) cand.Add(t.transform);
            }
            return cand.Count > 0 ? cand[Random.Range(0, cand.Count)] : null;
        }

        bool InView(Vector3 p, float maxDist)
        {
            var cam = P.Cam;
            var v = cam.WorldToViewportPoint(p);
            if (v.z <= 0 || v.z > maxDist || v.x < 0.05f || v.x > 0.95f || v.y < 0.05f || v.y > 0.95f) return false;
            var dir = p - cam.transform.position;
            if (Physics.Raycast(cam.transform.position, dir.normalized, out var hit, dir.magnitude - 0.4f, ~0, QueryTriggerInteraction.Ignore))
                return hit.collider.GetComponentInParent<NPCController>() != null;
            return true;
        }

        public void LightsAll(System.Action<FlickerLight> f) { foreach (var l in lights) if (l != null) f(l); }
        public List<FlickerLight> Lights => lights;
    }
}
