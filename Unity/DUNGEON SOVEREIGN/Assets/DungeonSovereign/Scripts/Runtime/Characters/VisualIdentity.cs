using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Characters
{
    // One snapshot shared by the world and a separate portrait instance.
    // The simulation owns heroId. No names, prefab paths or random choices in the save.
    [Serializable]
    public sealed class VisualIdentity
    {
        public int version = 1;
        public string heroId, headId, materialId;
        public BodySex sex;
        public CharacterAppearance appearance;

        public void Validate()
        {
            if (version != 1 || appearance == null || appearance.version != CharacterAppearance.CurrentVersion)
                throw new FormatException("Unsupported identity schema");
            foreach (var id in new[]{heroId, headId, materialId, appearance.raceId, appearance.bodyVariantId})
                if (string.IsNullOrWhiteSpace(id)) throw new FormatException("Missing identity key");
            if (!Enum.IsDefined(typeof(BodySex), sex) || appearance.equipment == null ||
                !(appearance.faceVariant >= 0 && appearance.faceVariant <= 1))
                throw new FormatException("Invalid body or equipment");
            var slots = new HashSet<EquipmentSlot>();
            foreach (var item in appearance.equipment)
                if (!Enum.IsDefined(typeof(EquipmentSlot), item.slot) || !slots.Add(item.slot) || string.IsNullOrWhiteSpace(item.itemId))
                    throw new FormatException("Invalid or duplicate equipment slot");
        }

        public string Save() { Validate(); return JsonUtility.ToJson(this); }
        public static VisualIdentity Load(string json, string expectedHeroId)
        {
            var v = JsonUtility.FromJson<VisualIdentity>(json);
            if (v == null || v.heroId != expectedHeroId) throw new FormatException("HeroId mismatch");
            v.Validate();
            return v;
        }
    }

    // Hold on the client, not as a behaviour on the portrait clone.
    public readonly struct PortraitBlink
    {
        readonly SkinnedMeshRenderer body;
        readonly int index;
        public PortraitBlink(SkinnedMeshRenderer lod0)
        {
            body=lod0;
            index=body && body.sharedMesh ? body.sharedMesh.GetBlendShapeIndex("Blink") : -1;
        }

        public static float Weight(float seconds)
        {
            float phase=Mathf.Repeat(seconds,3.55f);
            float lid=phase<.08f ? phase/.08f : 1-Mathf.InverseLerp(.111f,.254f,phase);
            return Mathf.SmoothStep(0,100,lid);
        }

        public bool Sample(float seconds)
        {
            if (!body || index<0) return false;
            body.SetBlendShapeWeight(index,Weight(seconds));
            return true;
        }
    }

    public enum PortraitCue { Still, Idle, Combat, Casting, Speaking, Hit, LowHealth, Death, Victory }
    [Serializable]
    public struct PortraitCapabilities
    {
        public bool head, neck, eyeLeft, eyeRight, eyelids, blink, jaw;
        public int lod;
        public float centerBelowCrown, verticalSpan;
        public string[] visemes, expressions;
        public string Resolve(PortraitCue cue)
        {
            if (!head || cue == PortraitCue.Still || cue == PortraitCue.Death) return "Still";
            // Cast and hit are full-body clips, not verified portrait gestures.
            return "Idle";
        }
    }
}
