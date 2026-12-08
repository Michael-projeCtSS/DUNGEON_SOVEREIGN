using System;
using DungeonSovereign.Cameras;
using UnityEngine;

namespace DungeonSovereign.Lab
{
    /// <summary>One generated neutral base standing in the U03 Race Lab lineup.</summary>
    [Serializable]
    public sealed class RaceLabEntry
    {
        public string key;
        public string displayPl;
        [Tooltip("QA status from the U03 report: PASS / REVISE / BLOCKED / NOT RUN per stage.")]
        public string status;
        public GameObject instance;
        public Animator animator;
        public SkinnedMeshRenderer body;
        [Tooltip("Index 0 = generator albedo; then the race palette tones (skin mask + URP Lit detail albedo).")]
        public Material[] tones = new Material[0];
        public string[] toneNames = new string[0];
        public float height = 2f;
        public int Tone { get; set; }
        public int Face { get; set; }

        /// <summary>Face variants = blend shapes named Face_* on the base mesh (index 0 = Standard, all weights 0).</summary>
        public string[] FaceShapes()
        {
            if (body == null || body.sharedMesh == null) return new string[0];
            var m = body.sharedMesh;
            var list = new System.Collections.Generic.List<string>();
            for (int i = 0; i < m.blendShapeCount; i++)
                if (m.GetBlendShapeName(i).StartsWith("Face_")) list.Add(m.GetBlendShapeName(i));
            return list.ToArray();
        }
    }

    /// <summary>
    /// U03 Race Lab: production review of the neutral race bases (not game UI, not a character creator).
    /// Select a base, close-up camera, palette tone, clip or bind pose, turntable. Every base keeps its own clips.
    /// </summary>
    public sealed class RaceLab : MonoBehaviour
    {
        public RaceLabEntry[] entries = new RaceLabEntry[0];
        public StrategyCameraController cameraController;
        public string[] states = { "Idle", "Walk", "Run", "Attack", "Cast", "Hit", "Death" };
        public bool turntable;
        public float turntableSpeed = 30f;
        public bool showPanel = true;
        public string title = "RACE LAB · U03 (narzędzie oceny)";

        public int Selected { get; private set; } = -1;
        public string LastState { get; private set; } = "Idle";
        public bool BindPose { get; private set; }

        Vector2 scroll;
        GUIStyle box, header;

        void Update()
        {
            if (!turntable || Selected < 0) return;
            var e = entries[Selected];
            if (e.instance != null) e.instance.transform.Rotate(0f, turntableSpeed * Time.deltaTime, 0f, Space.World);
        }

        public void Select(int index)
        {
            if (index < 0 || index >= entries.Length) return;
            if (Selected >= 0 && entries[Selected].instance != null) entries[Selected].instance.transform.localRotation = Quaternion.identity;
            Selected = index;
            var e = entries[index];
            if (cameraController == null || e.instance == null) return;
            cameraController.pivot = e.instance.transform.position;
            cameraController.pivotHeight = e.height * 0.55f;
            cameraController.distance = Mathf.Max(cameraController.minDistance, e.height * 1.7f);
            cameraController.pitch = 14f;
            cameraController.yaw = 180f;
        }

        /// <summary>Camera view relative to the model front (+Z): Front, Side (left profile), Back.</summary>
        public void View(string view)
        {
            if (cameraController == null) return;
            cameraController.yaw = view == "Back" ? 0f : view == "Side" ? 270f : 180f;
        }

        /// <summary>Zoom presets: Strategic (whole lineup from above), Tactical (2.5D), Close (selected base), Face.</summary>
        public void Zoom(string preset)
        {
            var c = cameraController;
            if (c == null) return;
            bool sel = Selected >= 0 && entries[Selected].instance != null;
            var e = sel ? entries[Selected] : null;
            if (preset == "Strategic") { c.pivot = sel ? e.instance.transform.position : Vector3.zero; c.pivotHeight = 0.5f; c.pitch = 60f; c.distance = sel ? 22f : 45f; }
            else if (preset == "Tactical") { if (sel) c.pivot = e.instance.transform.position; c.pivotHeight = 0.9f; c.pitch = 50f; c.distance = 12f; }
            else if (preset == "Close" && sel) { c.pivot = e.instance.transform.position; c.pivotHeight = e.height * 0.55f; c.pitch = 10f; c.distance = e.height * 1.6f; }
            else if (preset == "Face" && sel) { c.pivot = e.instance.transform.position; c.pivotHeight = e.height * 0.9f; c.pitch = 4f; c.distance = Mathf.Max(0.35f, e.height * 0.28f); }
        }

        public void Play(string state)
        {
            LastState = state;
            BindPose = false;
            foreach (var e in entries)
            {
                if (e.animator == null) continue;
                e.animator.enabled = true;
                if (state == "Idle" || state == "Walk" || state == "Run")
                {
                    e.animator.SetFloat("Speed", state == "Run" ? 4.5f : state == "Walk" ? 1.5f : 0f);
                    e.animator.CrossFadeInFixedTime("Locomotion", 0.2f);
                }
                else e.animator.CrossFadeInFixedTime(state, 0.12f);
            }
        }

        /// <summary>Generated rest pose (T or A pose as modelled): animators stopped, bones placed from the mesh bind poses.</summary>
        public void ShowBindPose()
        {
            BindPose = true;
            foreach (var e in entries)
            {
                if (e.animator != null) { e.animator.Rebind(); e.animator.enabled = false; }
                ApplyBindPose(e.body);
            }
        }

        /// <summary>Exact skinning rest pose: bone world matrix = renderer matrix * inverse(bindpose).</summary>
        public static void ApplyBindPose(SkinnedMeshRenderer smr)
        {
            if (smr == null || smr.sharedMesh == null) return;
            var bones = smr.bones;
            var bind = smr.sharedMesh.bindposes;
            var root = smr.transform.localToWorldMatrix;
            for (int i = 0; i < bones.Length && i < bind.Length; i++)    // parents precede children in Blender exports
            {
                if (bones[i] == null) continue;
                var m = root * bind[i].inverse;
                bones[i].SetPositionAndRotation(m.GetColumn(3), m.rotation);
            }
        }

        /// <summary>0 = Standard; n = only the n-th Face_* blend shape at 100.</summary>
        public void SetFace(int entry, int face)
        {
            if (entry < 0 || entry >= entries.Length) return;
            var e = entries[entry];
            if (e.body == null || e.body.sharedMesh == null) return;
            var shapes = e.FaceShapes();
            if (face < 0 || face > shapes.Length) return;
            for (int i = 0; i < shapes.Length; i++)
                e.body.SetBlendShapeWeight(e.body.sharedMesh.GetBlendShapeIndex(shapes[i]), i + 1 == face ? 100f : 0f);
            e.Face = face;
        }

        public void SetTone(int entry, int tone)
        {
            if (entry < 0 || entry >= entries.Length) return;
            var e = entries[entry];
            if (e.body == null || tone < 0 || tone >= e.tones.Length || e.tones[tone] == null) return;
            e.Tone = tone;
            e.body.sharedMaterial = e.tones[tone];
        }

        void OnGUI()
        {
            box ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, padding = new RectOffset(8, 8, 8, 8) };
            header ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            if (GUI.Button(new Rect(8, 8, 120, 24), showPanel ? "Ukryj panel" : "Panel")) showPanel = !showPanel;
            if (!showPanel) return;
            GUILayout.BeginArea(new Rect(8, 36, 340, Screen.height - 44), box);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label(title, header);
            GUILayout.Label("Kamera: PPM obrót, kółko zoom, WASD przesuw.");
            GUILayout.Label("Baza", header);
            for (int i = 0; i < entries.Length; i++)
            {
                var e = entries[i];
                if (GUILayout.Toggle(Selected == i, $"{e.displayPl}  [{e.status}]", "Button")) { if (Selected != i) Select(i); }
            }
            GUILayout.Label("Animacja (wszystkie bazy)", header);
            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(BindPose, "Poza T/A", "Button") && !BindPose) ShowBindPose();
            for (int i = 0; i < states.Length; i++)
            {
                if (i == 3) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
                if (GUILayout.Toggle(!BindPose && LastState == states[i], states[i], "Button") && (BindPose || LastState != states[i])) Play(states[i]);
            }
            GUILayout.EndHorizontal();
            turntable = GUILayout.Toggle(turntable, "Obrót wybranej bazy");
            GUILayout.Label("Widok / zoom (bez limitu zbliżenia)", header);
            GUILayout.BeginHorizontal();
            foreach (var (v, pl) in new[] { ("Front", "Przód"), ("Side", "Bok"), ("Back", "Tył") }) if (GUILayout.Button(pl)) View(v);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            foreach (var (z, pl) in new[] { ("Strategic", "Strateg."), ("Tactical", "Taktycz."), ("Close", "Blisko"), ("Face", "Twarz") }) if (GUILayout.Button(pl)) Zoom(z);
            GUILayout.EndHorizontal();
            if (Selected >= 0)
            {
                var e = entries[Selected];
                GUILayout.Label("Kolor skóry / futra (maska materiału)", header);
                for (int t = 0; t < e.tones.Length; t++)
                {
                    string name = t < e.toneNames.Length ? e.toneNames[t] : $"#{t}";
                    if (GUILayout.Toggle(e.Tone == t, name, "Button") && e.Tone != t) SetTone(Selected, t);
                }
                var faces = e.FaceShapes();
                if (faces.Length > 0)
                {
                    GUILayout.Label("Wariant twarzy (blend shape, roboczy)", header);
                    for (int f = 0; f <= faces.Length; f++)
                    {
                        string name = f == 0 ? "Standard" : faces[f - 1].Substring(5);
                        if (GUILayout.Toggle(e.Face == f, name, "Button") && e.Face != f) SetFace(Selected, f);
                    }
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
