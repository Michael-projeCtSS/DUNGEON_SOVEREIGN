using System;
using System.Collections.Generic;
using DungeonSovereign.Cameras;
using DungeonSovereign.Characters;
using UnityEngine;

namespace DungeonSovereign.Lab
{
    [Serializable]
    public struct LightingPreset
    {
        public string name;
        public Vector3 keyEuler;
        public Color keyColor;
        public float keyIntensity;
        public Color ambientSky, ambientEquator, ambientGround;
    }

    /// <summary>
    /// U02 Character Lab: a production review tool (not game UI). Switch bodies, play animations, change hair,
    /// colours, face variant and equipment, change lighting and camera. Everything goes through
    /// <see cref="CharacterInstance"/> and <see cref="CharacterAppearance"/>, the same path the game will use.
    /// </summary>
    public sealed class CharacterLab : MonoBehaviour
    {
        public CharacterInstance hero;
        public StrategyCameraController cameraController;
        public Light keyLight;
        public LightingPreset[] lighting = new LightingPreset[0];
        public string[] animationStates = { "Idle", "Walk", "Run", "Attack", "Cast", "Hit", "Death" };
        public bool turntable;
        public float turntableSpeed = 30f;
        public bool showPanel = true;

        public int LightingIndex { get; private set; }
        public string LastState { get; private set; } = "Idle";

        Vector2 scroll;
        GUIStyle box, header;
        ulong nextSeed = 1;
        static readonly EquipmentSlot[] Slots =
            { EquipmentSlot.Head, EquipmentSlot.Shoulders, EquipmentSlot.Chest, EquipmentSlot.MainHand, EquipmentSlot.OffHand };

        void Start()
        {
            if (lighting.Length > 0) SetLighting(0);
        }

        void Update()
        {
            if (turntable && hero != null) hero.transform.Rotate(0f, turntableSpeed * Time.deltaTime, 0f, Space.World);
        }

        public void Play(string state)
        {
            if (hero == null || hero.Animator == null) return;
            LastState = state;
            if (state == "Walk" || state == "Run" || state == "Idle")
            {
                hero.Animator.SetFloat("Speed", state == "Run" ? 4.5f : state == "Walk" ? 1.5f : 0f);
                hero.Animator.CrossFadeInFixedTime("Locomotion", 0.2f);
            }
            else hero.Animator.CrossFadeInFixedTime(state, 0.12f);
        }

        public void SetLighting(int index)
        {
            if (index < 0 || index >= lighting.Length) return;
            LightingIndex = index;
            var p = lighting[index];
            if (keyLight != null)
            {
                keyLight.transform.rotation = Quaternion.Euler(p.keyEuler);
                keyLight.color = p.keyColor;
                keyLight.intensity = p.keyIntensity;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = p.ambientSky;
            RenderSettings.ambientEquatorColor = p.ambientEquator;
            RenderSettings.ambientGroundColor = p.ambientGround;
        }

        public void Change(Action<CharacterAppearance> edit)
        {
            var a = hero.appearance.Clone();
            edit(a);
            hero.Apply(a);
            Play(LastState);
        }

        void OnGUI()
        {
            if (hero == null || hero.catalog == null) return;
            box ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, padding = new RectOffset(8, 8, 8, 8) };
            header ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            if (GUI.Button(new Rect(8, 8, 120, 24), showPanel ? "Ukryj panel" : "Panel")) showPanel = !showPanel;
            if (!showPanel) return;
            var catalog = hero.catalog;
            var a = hero.appearance;
            var body = hero.BodyDefinition;
            GUILayout.BeginArea(new Rect(8, 36, 330, Screen.height - 44), box);
            scroll = GUILayout.BeginScrollView(scroll);

            GUILayout.Label("CHARACTER LAB · U02 (narzędzie oceny)", header);
            GUILayout.Label("Ciało / rasa", header);
            foreach (var b in catalog.bodies)
            {
                if (b == null || b.riggedPrefab == null) continue;
                if (Toggle(b == body, b.name.Replace("Body_", "")))
                    Change(x => { x.bodyVariantId = b.bodyVariantId; x.raceId = b.race.raceId; x.hairId = ""; x.facialHairId = ""; x.skinTone = 0; x.equipment.Clear(); });
            }
            if (body == null) { GUILayout.EndScrollView(); GUILayout.EndArea(); return; }

            GUILayout.Label("Animacja", header);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < animationStates.Length; i++)
            {
                if (i == 4) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
                if (Toggle(LastState == animationStates[i], animationStates[i])) Play(animationStates[i]);
            }
            GUILayout.EndHorizontal();

            PartRow("Fryzura", catalog.PartsFor(body, AppearanceKind.Hair), a.hairId, id => Change(x => x.hairId = id));
            PartRow("Zarost", catalog.PartsFor(body, AppearanceKind.FacialHair), a.facialHairId, id => Change(x => x.facialHairId = id));

            GUILayout.Label("Kolor skóry", header);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < body.skinTones.Length; i++)
            {
                int k = i;
                if (Toggle(a.skinTone == i, body.skinTones[i].displayNamePl)) Change(x => x.skinTone = k);
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Kolor włosów", header);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < body.race.hairColors.Length; i++)
            {
                int k = i;
                var old = GUI.backgroundColor;
                GUI.backgroundColor = body.race.hairColors[i];
                if (Toggle(a.hairColor == i, a.hairColor == i ? "●" : " ")) Change(x => x.hairColor = k);
                GUI.backgroundColor = old;
            }
            GUILayout.EndHorizontal();
            if (body.faceBlendShapes.Length > 0)
            {
                GUILayout.Label($"Twarz ({body.faceBlendShapes[0]}): {a.faceVariant:0.00}", header);
                float f = GUILayout.HorizontalSlider(a.faceVariant, 0f, 1f);
                if (Mathf.Abs(f - a.faceVariant) > 0.01f) Change(x => x.faceVariant = f);
            }

            GUILayout.Label("Wyposażenie", header);
            foreach (var slot in Slots)
            {
                var items = catalog.ItemsFor(body, slot);
                if (items.Count == 0) continue;
                GUILayout.BeginHorizontal();
                GUILayout.Label(slot.ToString(), GUILayout.Width(70));
                string current = a.ItemIn(slot);
                var s = slot;
                if (Toggle(current == "", "—")) Change(x => x.SetItem(s, ""));
                foreach (var it in items)
                    if (Toggle(current == it.itemId, $"T{it.tier}")) Change(x => x.SetItem(s, it.itemId));
                GUILayout.EndHorizontal();
            }

            GUILayout.Label("Oświetlenie", header);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < lighting.Length; i++)
                if (Toggle(LightingIndex == i, lighting[i].name)) SetLighting(i);
            GUILayout.EndHorizontal();

            if (cameraController != null)
            {
                GUILayout.Label("Kamera (1/2/3, PPM obrót, kółko zoom, WASD, Home)", header);
                GUILayout.BeginHorizontal();
                for (int i = 0; i < cameraController.views.Length; i++)
                    if (Toggle(cameraController.CurrentView == cameraController.views[i].name, cameraController.views[i].name)) cameraController.SetView(i);
                if (GUILayout.Button("Reset")) cameraController.ResetView();
                GUILayout.EndHorizontal();
            }
            turntable = GUILayout.Toggle(turntable, "Obrót postaci (turntable)");

            GUILayout.Label("Bohater z ziarna (powtarzalny)", header);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button($"Losuj z ziarna {nextSeed}"))
            {
                var g = CharacterAppearance.Generate(nextSeed, catalog, a.raceId);
                g.equipment = new List<EquippedItem>(a.equipment);
                hero.Apply(g);
                Play(LastState);
                nextSeed++;
            }
            GUILayout.EndHorizontal();
            GUILayout.Label($"seed {a.seed} · {a.bodyVariantId}\nhair {Or(a.hairId)} · beard {Or(a.facialHairId)}\nskin {a.skinTone} · hairColor {a.hairColor} · face {a.faceVariant:0.00}");

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        static string Or(string s) => string.IsNullOrEmpty(s) ? "—" : s;

        static bool Toggle(bool on, string label)
        {
            var old = GUI.color;
            if (on) GUI.color = new Color(1f, 0.85f, 0.45f);
            bool clicked = GUILayout.Button(label);
            GUI.color = old;
            return clicked && !on;
        }

        void PartRow(string title, List<AppearancePartDefinition> parts, string current, Action<string> set)
        {
            if (parts.Count == 0) return;
            GUILayout.Label(title, header);
            GUILayout.BeginHorizontal();
            if (Toggle(string.IsNullOrEmpty(current), "brak")) set("");
            foreach (var p in parts)
                if (Toggle(current == p.partId, p.displayNamePl)) set(p.partId);
            GUILayout.EndHorizontal();
        }
    }
}
