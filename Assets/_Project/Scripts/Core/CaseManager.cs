using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastVisitor
{
    /// <summary>
    /// Owns the case state: phase, flags, collected items, story time, objective.
    /// Evaluates data conditions and applies data effects. No scene knowledge.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class CaseManager : MonoBehaviour
    {
        public static CaseManager I { get; private set; }

        [Tooltip("Resources path of the episode json")]
        public string dataPath = "Data/case_ep01";

        public CaseData Data { get; private set; }
        public Phase Phase { get; private set; }
        public string StoryTime { get; private set; } = "20:30";
        public string Objective { get; private set; } = "";

        readonly HashSet<string> flags = new HashSet<string>();
        readonly List<string> collected = new List<string>();
        readonly Dictionary<string, ItemDef> itemMap = new Dictionary<string, ItemDef>();
        readonly Dictionary<string, NpcDef> npcMap = new Dictionary<string, NpcDef>();
        readonly Dictionary<string, InteractionDef> interactionMap = new Dictionary<string, InteractionDef>();

        public IReadOnlyList<string> Collected => collected;
        public IEnumerable<string> Flags => flags;

        // ---- events
        public event Action<ItemDef> ItemAdded;
        public event Action<Phase> PhaseChanged;
        public event Action<string> FlagSet;
        public event Action<string> ObjectiveChanged;
        public event Action<string> TimeChanged;
        /// <summary>Effects the case layer does not understand (rest, elevator:2F, deduction ...).</summary>
        public event Action<string, string> CustomEffect;

        void Awake()
        {
            I = this;
            var ta = Resources.Load<TextAsset>(dataPath);
            if (ta == null) { Debug.LogError("[CaseManager] missing " + dataPath); Data = new CaseData(); return; }
            Data = JsonUtility.FromJson<CaseData>(ta.text);
            foreach (var it in Data.items) itemMap[it.id] = it;
            foreach (var n in Data.npcs) npcMap[n.id] = n;
            foreach (var x in Data.interactions) interactionMap[x.id] = x;
            Debug.Log($"[CaseManager] loaded {Data.items.Length} items, {Data.topics.Length} topics, {Data.interactions.Length} interactions");
        }

        // ------------------------------------------------------------ lookups
        public ItemDef Item(string id) { itemMap.TryGetValue(id, out var it); return it; }
        public NpcDef Npc(string id) { npcMap.TryGetValue(id, out var n); return n; }
        public InteractionDef Interaction(string id) { interactionMap.TryGetValue(id, out var x); return x; }
        public bool Has(string id) => collected.Contains(id);
        public bool HasFlag(string f) => flags.Contains(f);

        public string SpeakerName(string s)
        {
            if (s == "player") return "나";
            if (s == "narr" || string.IsNullOrEmpty(s)) return "";
            var n = Npc(s);
            return n != null ? n.name : s;
        }

        public int CountType(string type)
        {
            int c = 0;
            foreach (var id in collected) { var it = Item(id); if (it != null && it.type == type) c++; }
            return c;
        }

        // ------------------------------------------------------------ state
        public void ResetState()
        {
            flags.Clear(); collected.Clear();
            Phase = Phase.Arrival; StoryTime = "20:30"; Objective = "";
            PhaseChanged?.Invoke(Phase);
            TimeChanged?.Invoke(StoryTime);
            ObjectiveChanged?.Invoke(Objective);
        }

        public void SetPhase(Phase p)
        {
            if (Phase == p) return;
            Phase = p;
            Debug.Log("[Case] phase -> " + p);
            PhaseChanged?.Invoke(p);
        }

        public void SetFlag(string f)
        {
            if (string.IsNullOrEmpty(f) || !flags.Add(f)) return;
            FlagSet?.Invoke(f);
        }

        public void ClearFlag(string f) { flags.Remove(f); }

        public void SetTime(string t) { StoryTime = t; TimeChanged?.Invoke(t); }

        public void SetObjective(string o) { Objective = o; ObjectiveChanged?.Invoke(o); }

        /// <summary>Adds an item to the notebook. Returns true if it was new.</summary>
        public bool Give(string id)
        {
            if (string.IsNullOrEmpty(id) || collected.Contains(id)) return false;
            var it = Item(id);
            if (it == null) { Debug.LogWarning("[Case] unknown item " + id); return false; }
            collected.Add(id);
            ItemAdded?.Invoke(it);
            return true;
        }

        public void RestoreState(Phase p, string time, string objective, IEnumerable<string> fl, IEnumerable<string> items)
        {
            flags.Clear(); collected.Clear();
            foreach (var f in fl) flags.Add(f);
            foreach (var i in items) if (itemMap.ContainsKey(i)) collected.Add(i);
            Phase = p; StoryTime = time; Objective = objective;
            PhaseChanged?.Invoke(p); TimeChanged?.Invoke(time); ObjectiveChanged?.Invoke(objective);
        }

        // ------------------------------------------------------------ conditions
        /// <summary>
        /// Grammar: terms joined by '&amp;'. A term may hold alternatives joined by '|'.
        /// Atoms: phase=X, phase&gt;=X, phase&lt;X, phase&gt;X, phase&lt;=X, flag:x, has:ID, count&gt;=N (evidence), items&gt;=N,
        /// prefix '!' negates. Empty = true.
        /// </summary>
        public bool Check(string cond)
        {
            if (string.IsNullOrEmpty(cond)) return true;
            foreach (var rawTerm in cond.Split('&'))
            {
                var term = rawTerm.Trim();
                if (term.Length == 0) continue;
                bool any = false;
                foreach (var alt in term.Split('|'))
                {
                    if (Atom(alt.Trim())) { any = true; break; }
                }
                if (!any) return false;
            }
            return true;
        }

        bool Atom(string a)
        {
            if (a.Length == 0) return true;
            if (a[0] == '!') return !Atom(a.Substring(1));
            if (a.StartsWith("flag:")) return flags.Contains(a.Substring(5));
            if (a.StartsWith("has:")) return collected.Contains(a.Substring(4));
            if (a.StartsWith("phase")) return ComparePhase(a.Substring(5));
            if (a.StartsWith("count")) return CompareInt(a.Substring(5), CountType("evidence"));
            if (a.StartsWith("items")) return CompareInt(a.Substring(5), collected.Count);
            Debug.LogWarning("[Case] unknown condition atom: " + a);
            return false;
        }

        static void SplitOp(string s, out string op, out string rhs)
        {
            string[] ops = { ">=", "<=", "=", ">", "<" };
            foreach (var o in ops)
                if (s.StartsWith(o)) { op = o; rhs = s.Substring(o.Length).Trim(); return; }
            op = "="; rhs = s.Trim();
        }

        static bool Cmp(int l, string op, int r)
        {
            switch (op)
            {
                case ">=": return l >= r;
                case "<=": return l <= r;
                case ">": return l > r;
                case "<": return l < r;
                default: return l == r;
            }
        }

        bool ComparePhase(string s)
        {
            SplitOp(s, out var op, out var rhs);
            if (!Enum.TryParse(rhs, out Phase p)) { Debug.LogWarning("[Case] bad phase " + rhs); return false; }
            return Cmp((int)Phase, op, (int)p);
        }

        bool CompareInt(string s, int value)
        {
            SplitOp(s, out var op, out var rhs);
            int.TryParse(rhs, out var n);
            return Cmp(value, op, n);
        }

        // ------------------------------------------------------------ effects
        public void Apply(string[] effects)
        {
            if (effects == null) return;
            foreach (var e in effects) Apply(e);
        }

        public void Apply(string e)
        {
            if (string.IsNullOrEmpty(e)) return;
            int c = e.IndexOf(':');
            string key = c < 0 ? e : e.Substring(0, c);
            string arg = c < 0 ? "" : e.Substring(c + 1);
            switch (key)
            {
                case "give": Give(arg); break;
                case "flag": SetFlag(arg); break;
                case "unflag": ClearFlag(arg); break;
                case "time": SetTime(arg); break;
                case "objective": SetObjective(arg); break;
                case "phase":
                    if (Enum.TryParse(arg, out Phase p)) SetPhase(p);
                    break;
                case "sound": AudioManager.Play2D(arg); break;
                default: CustomEffect?.Invoke(key, arg); break;
            }
        }

        // ------------------------------------------------------------ deductions
        public DeductionDef FindDeduction(string x, string y)
        {
            foreach (var d in Data.deductions)
            {
                bool xa = Array.IndexOf(d.a, x) >= 0, yb = Array.IndexOf(d.b, y) >= 0;
                bool ya = Array.IndexOf(d.a, y) >= 0, xb = Array.IndexOf(d.b, x) >= 0;
                if ((xa && yb) || (ya && xb)) return d;
            }
            return null;
        }

        // ------------------------------------------------------------ verdict
        public struct Verdict
        {
            public bool culprit, motive, method, key;
            public int Score => (culprit ? 1 : 0) + (motive ? 1 : 0) + (method ? 1 : 0) + (key ? 1 : 0);
            public string endingId;
        }

        public Verdict Evaluate(string culprit, string motive, string method, string key)
        {
            var a = Data.answer;
            var v = new Verdict
            {
                culprit = culprit == a.culprit,
                motive = motive == a.motive,
                method = method == a.method,
                key = Array.IndexOf(a.keyEvidence, key) >= 0
            };
            if (culprit == "stranger") v.endingId = "stranger";
            else if (!v.culprit) v.endingId = "wrong";
            else if (v.Score == 4) v.endingId = "correct";
            else v.endingId = "partial";
            return v;
        }

        public EndingDef Ending(string id)
        {
            foreach (var e in Data.endings) if (e.id == id) return e;
            return new EndingDef { id = id, title = id, text = "" };
        }

        public string CurrentHint()
        {
            foreach (var h in Data.hints) if (Check(h.cond)) return h.text;
            return "";
        }
    }
}
