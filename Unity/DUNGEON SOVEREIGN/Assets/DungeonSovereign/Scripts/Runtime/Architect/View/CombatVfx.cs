using System.Collections;
using System.Collections.Generic;
using DungeonSovereign.Combat;
using UnityEngine;

namespace DungeonSovereign.Architect.View
{
    /// <summary>
    /// U09 CP032: readable effects for the CP031 combat kit, driven by the real combat events of the active encounter
    /// (same pattern as the telegraph meshes of <see cref="EncounterView"/>: procedural meshes, URP Unlit materials):
    /// Kościana włócznia (bone spear projectile from the boss to its target + impact burst), Pancerz wiary (golden
    /// shell around the tank for the 5 s of the ward), Modlitwa skupienia (blue pillar on the healer for the cast and a
    /// flash when the mana returns). Effects are never parented to actors, so living portraits do not clone them.
    /// </summary>
    public sealed class CombatVfx : MonoBehaviour
    {
        public PartyRunner runner;
        public bool lights = true;
        public int spears, wards, prayers;          // counters for tests and evidence

        CombatSim sim; int seen;
        static Material boneMat, goldMat, blueMat, sparkMat;
        const float WardAlpha = 0.12f;   // CP032 review: 0.32 hid the tank model under bloom

        void Awake() { if (!runner) runner = FindAnyObjectByType<PartyRunner>(); }

        Transform At(int id) => runner && runner.encounter && runner.encounter.actors.TryGetValue(id, out var a) && a.t ? a.t : null;

        void Update()
        {
            var s = runner && runner.encounter ? runner.encounter.Sim : null;
            if (s != sim) { sim = s; seen = 0; }
            if (sim == null) return;
            for (; seen < sim.events.Count; seen++)
            {
                var e = sim.events[seen];
                string text = e.text ?? "";
                if (e.kind == CombatEventKind.Attack && text.Contains("Kościana włócznia")) { var a = At(e.source); var b = At(e.target); if (a && b) { spears++; StartCoroutine(Spear(a, b)); } }
                else if (e.kind == CombatEventKind.Defensive && text.Contains("Pancerz wiary")) { var t = At(e.target); if (t) { wards++; StartCoroutine(Ward(t, 5f)); } }
                else if (e.kind == CombatEventKind.Cast && text.Contains("Modlitwa skupienia")) { var h = At(e.source); if (h) { prayers++; StartCoroutine(Prayer(h, Mathf.Max(0.5f, e.amount))); } }
                else if (e.kind == CombatEventKind.Resource && text.Contains("Modlitwa skupienia")) { var h = At(e.source); if (h) StartCoroutine(Flash(h.position + Vector3.up * 1.2f, new Color(0.35f, 0.65f, 1f), 1.6f, 0.5f)); }
            }
        }

        // ------------------------------------------------------------------ materials (URP Unlit, transparent)
        static Material Mat(Color c, bool additive)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", additive ? 2 : 0); m.SetFloat("_Cull", 0);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return m;
        }

        static void EnsureMats()
        {
            if (boneMat) return;
            boneMat = Mat(new Color(0.92f, 0.88f, 0.76f, 1f), false);
            goldMat = Mat(new Color(1f, 0.78f, 0.3f, WardAlpha), true);
            blueMat = Mat(new Color(0.3f, 0.6f, 1f, 0.38f), true);
            sparkMat = Mat(new Color(1f, 0.95f, 0.85f, 0.8f), true);
        }

        static GameObject Prim(PrimitiveType p, string name, Material m)
        {
            var go = GameObject.CreatePrimitive(p); go.name = name;
            var col = go.GetComponent<Collider>(); if (col) Destroy(col);
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return go;
        }

        Light AddLight(GameObject go, Color c, float range, float intensity)
        {
            if (!lights) return null;
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            return l;
        }

        // ------------------------------------------------------------------ Kościana włócznia
        IEnumerator Spear(Transform from, Transform to)
        {
            EnsureMats();
            var root = new GameObject("VFX_BoneSpear");
            var shaft = Prim(PrimitiveType.Capsule, "Shaft", boneMat); shaft.transform.SetParent(root.transform, false);
            shaft.transform.localScale = new Vector3(0.18f, 1.1f, 0.18f); shaft.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var tip = Prim(PrimitiveType.Cube, "Tip", boneMat); tip.transform.SetParent(root.transform, false);
            tip.transform.localScale = new Vector3(0.16f, 0.16f, 0.5f); tip.transform.localPosition = new Vector3(0, 0, 1.15f); tip.transform.localRotation = Quaternion.Euler(0, 0, 45);
            var trail = root.AddComponent<TrailRenderer>(); trail.time = 0.25f; trail.widthMultiplier = 0.35f; trail.sharedMaterial = sparkMat; trail.minVertexDistance = 0.1f;
            trail.widthCurve = AnimationCurve.Linear(0, 1, 1, 0); trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            AddLight(root, new Color(1f, 0.9f, 0.7f), 6f, 3f);
            Vector3 a = from.position + Vector3.up * 2.4f;
            float dur = 0.45f;
            for (float k = 0; k < 1 && to; k += Time.deltaTime / dur)
            {
                Vector3 b = to.position + Vector3.up * 1.2f;
                var p = Vector3.Lerp(a, b, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.8f;
                var ahead = Vector3.Lerp(a, b, Mathf.Min(1, k + 0.05f)) + Vector3.up * Mathf.Sin(Mathf.Min(1, k + 0.05f) * Mathf.PI) * 0.8f;
                root.transform.position = p; if ((ahead - p).sqrMagnitude > 1e-4f) root.transform.rotation = Quaternion.LookRotation(ahead - p);
                yield return null;
            }
            Vector3 hit = to ? to.position + Vector3.up * 1.2f : root.transform.position;
            Destroy(root);
            StartCoroutine(Flash(hit, new Color(1f, 0.92f, 0.75f), 1.4f, 0.35f));
            Shards(hit);
        }

        void Shards(Vector3 at)
        {
            var go = new GameObject("VFX_BoneShards"); go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.duration = 0.3f; main.loop = false; main.startLifetime = 0.6f; main.startSpeed = 5f; main.startSize = 0.12f;
            main.startColor = new Color(0.95f, 0.9f, 0.8f); main.gravityModifier = 1.5f; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.2f;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = boneMat; r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            ps.Play(); Destroy(go, 1.2f);
        }

        // ------------------------------------------------------------------ Pancerz wiary
        IEnumerator Ward(Transform tank, float seconds)
        {
            EnsureMats();
            var shell = Prim(PrimitiveType.Sphere, "VFX_FaithWard", goldMat);
            var ring = Prim(PrimitiveType.Cylinder, "Ring", goldMat); ring.transform.SetParent(shell.transform, false);
            ring.transform.localScale = new Vector3(1.25f, 0.005f, 1.25f); ring.transform.localPosition = new Vector3(0, -0.48f, 0);
            var l = AddLight(shell, new Color(1f, 0.8f, 0.4f), 7f, 2.5f);
            for (float t = 0; t < seconds && tank; t += Time.deltaTime)
            {
                float rise = Mathf.Clamp01(t / 0.25f), fade = Mathf.Clamp01((seconds - t) / 0.5f);
                float pulse = 1f + 0.05f * Mathf.Sin(t * 6f);
                shell.transform.position = tank.position + Vector3.up * 1.1f;
                shell.transform.localScale = Vector3.one * 2.6f * rise * pulse;
                if (l) l.intensity = 2.5f * fade;
                goldMat.SetColor("_BaseColor", new Color(1f, 0.78f, 0.3f, WardAlpha * fade));
                yield return null;
            }
            goldMat.SetColor("_BaseColor", new Color(1f, 0.78f, 0.3f, WardAlpha));
            Destroy(shell);
        }

        // ------------------------------------------------------------------ Modlitwa skupienia
        IEnumerator Prayer(Transform healer, float seconds)
        {
            EnsureMats();
            var pillar = Prim(PrimitiveType.Cylinder, "VFX_FocusPrayer", blueMat);
            var l = AddLight(pillar, new Color(0.4f, 0.65f, 1f), 7f, 0f);
            var motes = new GameObject("Motes"); motes.transform.SetParent(pillar.transform, false);
            var ps = motes.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.startLifetime = 1.2f; main.startSpeed = 1.6f; main.startSize = 0.09f; main.startColor = new Color(0.55f, 0.8f, 1f); main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 40;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.9f; sh.rotation = new Vector3(-90, 0, 0);
            motes.GetComponent<ParticleSystemRenderer>().sharedMaterial = sparkMat;
            ps.Play();
            for (float t = 0; t < seconds && healer; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / 0.3f);
                pillar.transform.position = healer.position + Vector3.up * 2.2f;
                pillar.transform.localScale = new Vector3(1.9f * k, 2.2f, 1.9f * k);
                pillar.transform.Rotate(0, 90 * Time.deltaTime, 0);
                if (l) l.intensity = 2.2f * k;
                yield return null;
            }
            ps.Stop(); Destroy(pillar, 1.2f);
            if (l) l.intensity = 0;
            pillar.transform.localScale = Vector3.zero;
        }

        IEnumerator Flash(Vector3 at, Color c, float size, float seconds)
        {
            EnsureMats();
            var m = Mat(new Color(c.r, c.g, c.b, 0.6f), true);
            var go = Prim(PrimitiveType.Sphere, "VFX_Flash", m); go.transform.position = at;
            var l = AddLight(go, c, 6f, 3f);
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                go.transform.localScale = Vector3.one * size * (0.4f + k);
                m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, 0.6f * (1 - k)));
                if (l) l.intensity = 3f * (1 - k);
                yield return null;
            }
            Destroy(go); Destroy(m);
        }
    }
}
