using System.Collections.Generic;
using UnityEngine;

namespace LastVisitor
{
    /// <summary>
    /// Facial blend shapes of the imported (Rocketbox facial) characters: blink, jaw while talking,
    /// a resting expression per person, and closed eyes for the victim's body.
    /// Blend shape names are matched by suffix ("AU_45_Blink", "AK_25_JawOpen" ...).
    /// </summary>
    public class FaceController : MonoBehaviour
    {
        public SkinnedMeshRenderer smr;
        [Tooltip("name=weight pairs of the resting expression, e.g. AU_01_InnerBrowRaiser=45")]
        public string[] expression = new string[0];
        public bool eyesShut;
        public float blinkSpeed = 1f;

        readonly Dictionary<string, int> idx = new Dictionary<string, int>();
        int blinkL = -1, blinkR = -1, blink = -1, jaw = -1, lipsPart = -1, browL = -1, browR = -1;
        int squintL = -1, squintR = -1, lidDroop = -1, browInner = -1;
        int wideL = -1, wideR = -1, outerL = -1, outerR = -1, smileL = -1, smileR = -1;
        int lookDnL = -1, lookDnR = -1, lookOutL = -1, lookOutR = -1, lookInL = -1, lookInR = -1;
        float baseWideL, baseWideR, baseOuterL, baseOuterR, baseSmileL, baseSmileR, baseInner, tension, tensionT;
        float baseBrowL, baseBrowR, baseSquintL, baseSquintR, baseDroop;
        float talk, talkPhase;
        bool ready;

        void Awake() { Init(); }

        public void Init()
        {
            if (ready) return;
            if (smr == null) smr = GetComponentInChildren<SkinnedMeshRenderer>();
            if (smr == null || smr.sharedMesh == null) return;
            var m = smr.sharedMesh;
            for (int i = 0; i < m.blendShapeCount; i++) idx[m.GetBlendShapeName(i)] = i;
            blink = Find("AU_45_Blink"); blinkL = Find("AK_09_EyeBlinkLeft"); blinkR = Find("AK_10_EyeBlinkRight");
            jaw = Find("AK_25_JawOpen"); lipsPart = Find("AU_25_LipsPart");
            browL = Find("AK_01_BrowDownLeft"); browR = Find("AK_02_BrowDownRight");
            squintL = Find("AK_19_EyeSquintLeft"); squintR = Find("AK_20_EyeSquintRight"); lidDroop = Find("AU_41_LidDroop"); browInner = Find("AK_03_BrowInnerUp");
            wideL = Find("EyeWideLeft"); wideR = Find("EyeWideRight"); outerL = Find("BrowOuterUpLeft"); outerR = Find("BrowOuterUpRight");
            smileL = Find("MouthSmileLeft"); smileR = Find("MouthSmileRight");
            lookDnL = Find("EyeLookDownLeft"); lookDnR = Find("EyeLookDownRight"); lookOutL = Find("EyeLookOutLeft"); lookOutR = Find("EyeLookOutRight");
            lookInL = Find("EyeLookInLeft"); lookInR = Find("EyeLookInRight");
            ready = true;
            ApplyExpression();
            baseBrowL = W(browL); baseBrowR = W(browR); baseSquintL = W(squintL); baseSquintR = W(squintR); baseDroop = W(lidDroop);
            baseWideL = W(wideL); baseWideR = W(wideR); baseOuterL = W(outerL); baseOuterR = W(outerR); baseSmileL = W(smileL); baseSmileR = W(smileR); baseInner = W(browInner);
            if (eyesShut) SetBlink(1f);
        }

        int Find(string suffix)
        {
            foreach (var kv in idx) if (kv.Key.EndsWith(suffix)) return kv.Value;
            return -1;
        }

        public void ApplyExpression()
        {
            if (!ready) return;
            foreach (var e in expression)
            {
                var p = e.Split('=');
                if (p.Length != 2) continue;
                int i = Find(p[0].Trim());
                if (i >= 0 && float.TryParse(p[1], out float w)) smr.SetBlendShapeWeight(i, w);
            }
        }

        /// <summary>0 = open, 1 = closed.</summary>
        public void SetBlink(float closed)
        {
            if (!ready) return;
            float w = Mathf.Clamp01(closed) * 100f;
            if (blink >= 0) smr.SetBlendShapeWeight(blink, w);
            else { if (blinkL >= 0) smr.SetBlendShapeWeight(blinkL, w); if (blinkR >= 0) smr.SetBlendShapeWeight(blinkR, w); }
        }

        /// <summary>Mouth movement while a line is being spoken (0..1 intensity).</summary>
        public void SetTalk(float amount)
        {
            if (!ready) return;
            talk = amount;
            if (amount > 0.01f)
            {
                talkPhase += Time.deltaTime * 11f;
                float o = Mathf.Abs(Mathf.Sin(talkPhase)) * (0.6f + 0.4f * Mathf.PerlinNoise(Time.time * 3f, 0.3f));
                if (jaw >= 0) smr.SetBlendShapeWeight(jaw, o * 28f * amount);
                if (lipsPart >= 0) smr.SetBlendShapeWeight(lipsPart, o * 35f * amount);
            }
            else
            {
                if (jaw >= 0) smr.SetBlendShapeWeight(jaw, 0);
                if (lipsPart >= 0) smr.SetBlendShapeWeight(lipsPart, 0);
            }
        }

        float W(int i) => i >= 0 ? smr.GetBlendShapeWeight(i) : 0f;
        void Set(int i, float w) { if (i >= 0) smr.SetBlendShapeWeight(i, w); }

        /// <summary>Dazzled by a light in the eyes: squint, lids down, brows knit (0..1, on top of the resting face).</summary>
        public void SetSquint(float t) => SetReactions(t, 0, 0, 0, 0, 0);

        /// <summary>Extra frown while a tense line is spoken (held for a moment, blended in by SetReactions).</summary>
        public void SetTension(float t) { tension = Mathf.Clamp01(t); tensionT = Time.time; }

        /// <summary>
        /// All reactive face channels in one place, every frame (0..1 each, on top of the resting expression):
        /// squint = light in the eyes, surprise = eyes wide, brows up, frown = brows down /
        /// smile = a thin smile, gazeSide (-1..1) / gazeDown (0..1) = eyes slide away from the player.
        /// </summary>
        public void SetReactions(float squint, float surprise, float frown, float smile, float gazeSide, float gazeDown)
        {
            if (!ready) return;
            squint = Mathf.Clamp01(squint); surprise = Mathf.Clamp01(surprise) * (1f - squint);
            float ten = Time.time - tensionT < 0.6f ? tension : 0f;
            frown = Mathf.Max(Mathf.Clamp01(frown), ten);
            Set(squintL, Mathf.Lerp(baseSquintL, 85f, squint)); Set(squintR, Mathf.Lerp(baseSquintR, 85f, squint));
            Set(lidDroop, Mathf.Lerp(baseDroop, 55f, squint) * (1f - surprise));
            float bd = Mathf.Max(squint * 70f, frown * 62f) * (1f - surprise);
            Set(browL, Mathf.Max(baseBrowL * (1f - surprise), bd)); Set(browR, Mathf.Max(baseBrowR * (1f - surprise), bd));
            Set(wideL, Mathf.Lerp(baseWideL, 80f, surprise)); Set(wideR, Mathf.Lerp(baseWideR, 80f, surprise));
            Set(outerL, Mathf.Lerp(baseOuterL, 70f, surprise)); Set(outerR, Mathf.Lerp(baseOuterR, 70f, surprise));
            Set(browInner, Mathf.Lerp(baseInner, 75f, Mathf.Max(surprise, gazeDown * 0.35f)));
            Set(smileL, Mathf.Lerp(baseSmileL, 38f, smile)); Set(smileR, Mathf.Lerp(baseSmileR, 22f, smile));   // lopsided on purpose
            float side = Mathf.Clamp(gazeSide, -1f, 1f), dn = Mathf.Clamp01(gazeDown);
            // eyes to the character's left: left eye looks out, right eye looks in (and vice versa)
            Set(lookOutL, Mathf.Max(0, side) * 70f); Set(lookInR, Mathf.Max(0, side) * 70f);
            Set(lookInL, Mathf.Max(0, -side) * 70f); Set(lookOutR, Mathf.Max(0, -side) * 70f);
            Set(lookDnL, dn * 65f); Set(lookDnR, dn * 65f);
        }
    }
}
