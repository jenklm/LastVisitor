using System;

namespace LastVisitor
{
    // ---------------------------------------------------------------
    // Episode data model. Loaded from Resources/Data/case_ep01.json.
    // Logic lives in CaseManager; this file is pure data.
    // ---------------------------------------------------------------

    public enum Phase { Arrival = 0, PreIncident = 1, Incident = 2, Investigation = 3, Deduction = 4, Ending = 5 }

    [Serializable]
    public class CaseData
    {
        public string caseId = "";
        public string title = "";
        public string subtitle = "";
        public string introText = "";
        public ItemDef[] items = new ItemDef[0];
        public NpcDef[] npcs = new NpcDef[0];
        public TopicDef[] topics = new TopicDef[0];
        public InteractionDef[] interactions = new InteractionDef[0];
        public DeductionDef[] deductions = new DeductionDef[0];
        public HintDef[] hints = new HintDef[0];
        public ChoiceSet[] verdictChoices = new ChoiceSet[0];
        public VerdictAnswer answer = new VerdictAnswer();
        public string[] coreItems = new string[0];
        public EndingDef[] endings = new EndingDef[0];
        public TimelineDef[] timeline = new TimelineDef[0];
        public string truthText = "";
    }

    [Serializable]
    public class ItemDef
    {
        public string id = "";
        public string type = "evidence";   // evidence | testimony | experience | deduction | world
        public string title = "";
        public string summary = "";
        public string detail = "";          // long document text (shown in document viewer)
        public string time = "";            // story time "21:05" (for the timeline)
        public string person = "";          // related npc id
        public string image = "";           // optional Resources texture name
    }

    [Serializable]
    public class NpcDef
    {
        public string id = "";
        public string name = "";
        public string role = "";
        public string age = "";
        public string profile = "";
        public string presentDefault = "그건 잘 모르겠군요.";
    }

    [Serializable]
    public class LineDef
    {
        public string s = "";   // speaker: npc id | "player" | "narr"
        public string t = "";
    }

    [Serializable]
    public class TopicDef
    {
        public string id = "";
        public string npc = "";
        public string label = "";        // shown in the topic menu ("" = not a menu topic)
        public string cond = "";
        public bool auto = false;        // plays automatically when the conversation opens
        public bool once = true;
        public string present = "";      // item ids that trigger this topic when presented (a|b|c)
        public int priority = 0;
        public LineDef[] lines = new LineDef[0];
        public string[] effects = new string[0];
    }

    [Serializable]
    public class CaseDef
    {
        public string cond = "";
        public string text = "";
        public string doc = "";          // item id whose detail is shown in the document viewer
        public string sound = "";
        public string[] effects = new string[0];
    }

    [Serializable]
    public class InteractionDef
    {
        public string id = "";
        public string prompt = "조사하기";
        public CaseDef[] cases = new CaseDef[0];
    }

    [Serializable]
    public class DeductionDef
    {
        public string id = "";
        public string[] a = new string[0];
        public string[] b = new string[0];
        public string result = "";
    }

    [Serializable]
    public class HintDef
    {
        public string cond = "";
        public string text = "";
    }

    [Serializable]
    public class OptionDef
    {
        public string id = "";
        public string label = "";
    }

    [Serializable]
    public class ChoiceSet
    {
        public string id = "";           // culprit | motive | method
        public string title = "";
        public OptionDef[] options = new OptionDef[0];
    }

    [Serializable]
    public class VerdictAnswer
    {
        public string culprit = "";
        public string motive = "";
        public string method = "";
        public string[] keyEvidence = new string[0];
    }

    /// <summary>One mark on the case timeline. Unlocked when <see cref="item"/> is collected ("" = always).</summary>
    [Serializable]
    public class TimelineDef
    {
        public string item = "";
        public string person = "";      // lane: victim | manager | guest | cleaner | player
        public string t = "";           // "21:05"
        public string t2 = "";          // end of a span (claims)
        public string place = "";
        public string kind = "fact";    // fact | claim | witness
        public string note = "";
    }

    [Serializable]
    public class EndingDef
    {
        public string id = "";           // correct | partial | wrong | stranger
        public string title = "";
        public string text = "";
    }
}
