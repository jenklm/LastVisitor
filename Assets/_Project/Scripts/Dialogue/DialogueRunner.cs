using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LastVisitor
{
    /// <summary>
    /// State-based conversation flow:
    ///   open → auto topics (cond) → topic menu [topics…, 증거 제시, 대화 종료] → lines → menu …
    /// Heard topics are stored as flags "topic:&lt;id&gt;" so they persist in saves and can be conditions.
    /// </summary>
    public class DialogueRunner : MonoBehaviour
    {
        public static DialogueRunner I { get; private set; }
        public bool Active { get; private set; }
        public event Action<string> ConversationEnded;

        NPCController npc;
        CaseManager cm => CaseManager.I;

        void Awake() { I = this; }

        public void StartConversation(NPCController who)
        {
            if (Active || who == null) return;
            npc = who;
            StartCoroutine(Run());
        }

        /// <summary>Plays lines as a blocking cutscene conversation (no menu).</summary>
        public IEnumerator PlayLines(LineDef[] lines, NPCController who = null)
        {
            bool prevActive = Active;
            Active = true;
            GameInput.PushLock();
            if (who != null) who.Talking = true;
            yield return LinesRoutine(lines);
            if (who != null) who.Talking = false;
            GameUI.I.Dialogue.Hide();
            GameInput.PopLock();
            Active = prevActive;
        }

        IEnumerator Run()
        {
            Active = true;
            GameInput.PushLock();
            npc.Talking = true;
            var player = FirstPersonController.I;
            if (player != null) npc.FaceTowards(player.transform.position);

            // auto topics (in priority order)
            foreach (var t in Topics(true, null))
                yield return PlayTopic(t);

            bool done = false;
            while (!done)
            {
                var menu = Topics(false, null);
                var labels = new List<string>();
                var heard = new List<bool>();
                foreach (var t in menu) { labels.Add(t.label); heard.Add(cm.HasFlag("topic:" + t.id)); }
                int presentIndex = labels.Count;
                labels.Add("증거 제시"); heard.Add(false);
                int endIndex = labels.Count;
                labels.Add("대화 종료"); heard.Add(false);

                int choice = -1;
                GameUI.I.Dialogue.ShowMenu(cm.SpeakerName(npc.npcId), labels, heard, i => choice = i);
                while (choice < 0) yield return null;

                if (choice == endIndex) done = true;
                else if (choice == presentIndex)
                {
                    string picked = null; bool cancelled = false;
                    GameUI.I.Notebook.OpenPicker("제시할 단서를 선택하세요", id => picked = id, () => cancelled = true);
                    while (picked == null && !cancelled) yield return null;
                    if (picked != null) yield return Present(picked);
                }
                else yield return PlayTopic(menu[choice]);
            }

            GameUI.I.Dialogue.Hide();
            npc.Talking = false;
            GameInput.PopLock();
            Active = false;
            ConversationEnded?.Invoke(npc.npcId);
        }

        IEnumerator Present(string itemId)
        {
            TopicDef hit = null;
            foreach (var t in cm.Data.topics)
            {
                if (t.npc != npc.npcId || string.IsNullOrEmpty(t.present)) continue;
                if (Array.IndexOf(t.present.Split('|'), itemId) < 0) continue;
                if (!cm.Check(t.cond)) continue;
                if (hit == null || t.priority > hit.priority) hit = t;
            }
            if (hit != null) { yield return PlayTopic(hit); yield break; }
            var def = cm.Npc(npc.npcId);
            yield return LinesRoutine(new[] { new LineDef { s = npc.npcId, t = def != null ? def.presentDefault : "…" } });
        }

        List<TopicDef> Topics(bool auto, string present)
        {
            var list = new List<TopicDef>();
            foreach (var t in cm.Data.topics)
            {
                if (t.npc != npc.npcId) continue;
                if (!string.IsNullOrEmpty(t.present)) continue;
                if (t.auto != auto) continue;
                if (!auto && string.IsNullOrEmpty(t.label)) continue;
                if (t.once && cm.HasFlag("topic:" + t.id) && auto) continue;
                if (!cm.Check(t.cond)) continue;
                list.Add(t);
            }
            list.Sort((a, b) => b.priority.CompareTo(a.priority));
            return list;
        }

        IEnumerator PlayTopic(TopicDef t)
        {
            yield return LinesRoutine(t.lines);
            cm.SetFlag("topic:" + t.id);
            cm.Apply(t.effects);
        }

        IEnumerator LinesRoutine(LineDef[] lines)
        {
            foreach (var l in lines)
            {
                bool next = false;
                GameUI.I.Dialogue.ShowLine(cm.SpeakerName(l.s), l.t, l.s == "narr", () => next = true, l.s);
                while (!next) yield return null;
            }
        }
    }
}
