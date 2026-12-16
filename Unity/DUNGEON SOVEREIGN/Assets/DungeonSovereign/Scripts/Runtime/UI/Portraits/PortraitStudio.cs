using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DungeonSovereign.UI.Portraits
{
    public enum PortraitPriority { Hidden, Low, Normal, High }

    /// <summary>A live portrait: a RenderTexture fed by an isolated clone of a world actor. Owned by the UI element that
    /// shows it; the studio shares one rig per actor and frees it when the last owner releases it.</summary>
    public sealed class PortraitHandle
    {
        internal PortraitStudio.Rig rig;
        public RenderTexture Texture => rig?.rt;
        public Transform Actor => rig?.actor;
        public bool Valid => rig != null && rig.clone;
        public PortraitPriority Priority { get => rig?.priority ?? PortraitPriority.Hidden; set { if (rig != null) rig.SetPriority(this, value); } }
        public void Hit() => rig?.Hit();
        public void SetDead(bool dead) { if (rig != null) rig.dead = dead; }
        /// <summary>Loudness 0..1 of the voice actually playing (drives jaw / head motion; not lip-sync).</summary>
        public void SetSpeaking(float loudness) { if (rig != null) rig.speak = loudness; }
        /// <summary>VIS-05: health fraction 0..1 (below 0.35 the portrait breathes hard, droops and warms to red).</summary>
        public void SetHealth(float frac) { if (rig != null) rig.health = Mathf.Clamp01(frac); }
        /// <summary>VIS-05: casting (head lifts, a rim light pulses in the given colour).</summary>
        public void SetCasting(bool casting, Color tint = default) { if (rig != null) { rig.casting = casting; if (tint.a > 0) rig.castTint = tint; } }
        /// <summary>True when the model has eyelids the studio can drive (blend shape or lid bones); false = no blink.</summary>
        public bool CanBlink => rig != null && rig.CanBlink;
        /// <summary>Presentation only (CP048): show or hide the head-slot equipment (helmet) in this portrait; the hair it
        /// covers comes back. The world actor's equipment is not changed. Shared by every owner of the same actor.</summary>
        public void SetHelmetVisible(bool visible) { if (rig != null) rig.SetHelmet(visible); }
        public bool HelmetVisible => rig == null || rig.helmetVisible;
    }

    /// <summary>
    /// Roadmap UI-03: animated 3D portraits of the real characters. Each rig clones the world actor (inactive while its
    /// gameplay components are stripped, so no AI, NavMesh, audio or colliders run on the copy), places it far below the
    /// world on <see cref="Layer"/>, frames the head (humanoid head bone, a "Head" transform, or bounds) and renders it
    /// with its own lights into a pooled RenderTexture. Hidden portraits do not render; normal ones render every second
    /// frame, the speaker and the selected hero every frame. The gameplay actor is never touched. States: idle (the
    /// clone's Animator idle plus a slight sway), hit (head shake), speaking (jaw if the avatar maps one, otherwise a head
    /// nod driven by the real audio loudness – a prototype, not lip-sync) and dead (frozen, the UI greys it).
    /// </summary>
    public sealed class PortraitStudio : MonoBehaviour
    {
        /// <summary>Unnamed user layer reserved for portrait rigs (no ProjectSettings change; excluded from game cameras).</summary>
        public const int Layer = 31;
        /// <summary>CP042 A/B: true = portrait clones keep the actor's PhysX Cloth (before CP042). False = dropped (no
        /// 48-65 ms cloth creation hitch when a cloaked boss's portrait is built at fight start).</summary>
        public static bool portraitCloth;
        static PortraitStudio instance;
        public static PortraitStudio Instance => instance ? instance : instance = new GameObject("Portrait Studio").AddComponent<PortraitStudio>();
        public static bool Exists => instance;

        readonly Dictionary<Transform, Rig> rigs = new();
        readonly Stack<RenderTexture> freeTextures = new();
        int slot, frame;
        public int RigCount => rigs.Count;
        public int RenderingCount { get; private set; }
        /// <summary>VIS-05 raid budget: portrait cameras rendered per frame at most (High priority first, the rest
        /// round-robin; a portrait skipped this frame keeps its last image). 5 heroes + boss + unit + speaker = 8.</summary>
        public static int renderBudget = 8;
        /// <summary>VIS-05 A/B: posed-torso framing (read when a rig is built) and procedural reactions (glance, blink, low HP,
        /// cast, death slump). False = pre-VIS-05 portraits.</summary>
        public static bool reactions = true;
        public int SkippedLastFrame { get; private set; }
        readonly List<Rig> want = new();

        void Awake()
        {
            if (instance && instance != this) { Kill(gameObject); return; }
            instance = this;
            ExcludeFromWorld();
        }

        void OnDestroy()
        {
            foreach (var r in rigs.Values) r.Destroy();
            rigs.Clear();
            while (freeTextures.Count > 0) { var t = freeTextures.Pop(); if (t) { t.Release(); Kill(t); } }
            if (instance == this) instance = null;
        }

        /// <summary>World cameras and directional lights skip the portrait layer.</summary>
        public static void ExcludeFromWorld()
        {
            foreach (var c in FindObjectsByType<Camera>())
                if (!c.name.StartsWith("Portrait")) c.cullingMask &= ~(1 << Layer);
            foreach (var l in FindObjectsByType<Light>())
                if (l.type == LightType.Directional && !l.name.StartsWith("Portrait")) l.cullingMask &= ~(1 << Layer);
        }

        public PortraitHandle Acquire(Transform actor, int size = 256)
        {
            if (!actor) return null;
            if (!rigs.TryGetValue(actor, out var rig) || !rig.clone)
            {
                if (rig != null) { rig.Destroy(); rigs.Remove(actor); }
                rig = new Rig(this, actor, TakeTexture(size), slot++);
                rigs[actor] = rig;
            }
            var h = new PortraitHandle { rig = rig };
            rig.owners[h] = PortraitPriority.Normal;
            rig.Refresh();
            return h;
        }

        public void Release(PortraitHandle h)
        {
            if (h?.rig == null) return;
            var rig = h.rig;
            rig.owners.Remove(h);
            h.rig = null;
            if (rig.owners.Count > 0) { rig.Refresh(); return; }
            rigs.Remove(rig.actor);
            freeTextures.Push(rig.rt);
            rig.rt = null;
            rig.Destroy();
        }

        RenderTexture TakeTexture(int size)
        {
            while (freeTextures.Count > 0)
            {
                var t = freeTextures.Pop();
                if (t && t.width == size) return t;
                if (t) { t.Release(); Kill(t); }
            }
            var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { name = "Portrait RT", antiAliasing = 4 };
            rt.Create();
            return rt;
        }

        void LateUpdate() => Step();

        /// <summary>One studio frame: visibility, render throttling and procedural motion of every rig.</summary>
        public void Step()
        {
            frame++;
            want.Clear();
            foreach (var r in rigs.Values) { r.Tick(frame); if (r.cam && r.cam.enabled) want.Add(r); }
            // budget (hard cap, CP048): High first, then the others; each group rotates when it does not fit, so the number of
            // rendering cameras never exceeds renderBudget - even when more than renderBudget portraits are High - and every
            // visible portrait still refreshes within a few frames
            int budget = Mathf.Max(1, renderBudget), n = 0, skipped = 0, highs = 0;
            foreach (var r in want) if (r.priority >= PortraitPriority.High) highs++;
            int others = want.Count - highs;
            int highSlots = Mathf.Min(highs, budget), otherSlots = Mathf.Min(others, budget - highSlots);
            int hStart = highs > highSlots ? frame % highs : 0, oStart = others > otherSlots ? frame % Mathf.Max(1, others) : 0;
            int hk = 0, ok = 0;
            for (int i = 0; i < want.Count; i++)
            {
                var r = want[i];
                bool high = r.priority >= PortraitPriority.High;
                int order = high ? (hk++ - hStart + highs) % highs : (ok++ - oStart + others) % others;
                if (order < (high ? highSlots : otherSlots)) n++;
                else { r.cam.enabled = false; skipped++; }
            }
            RenderingCount = n; SkippedLastFrame = skipped;
            foreach (var r in want) if (r.cam && r.cam.enabled) r.Pose();
        }

        internal static void Kill(Object o) { if (!o) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        // ------------------------------------------------------------------ rig
        internal sealed class Rig
        {
            readonly PortraitStudio studio;
            public readonly Transform actor;
            public readonly Dictionary<PortraitHandle, PortraitPriority> owners = new();
            public RenderTexture rt;
            public GameObject root, clone;
            public Camera cam;
            public PortraitPriority priority;
            public bool dead, casting;
            public float speak, health = 1f;
            public Color castTint = new(0.45f, 0.75f, 1f, 1f);
            public bool CanBlink => blinkShapes.Count > 0 || lids.Count > 0;
            public bool helmetVisible = true;
            readonly List<Renderer> helmet = new(), underHelmet = new();
            public void SetHelmet(bool visible)
            {
                helmetVisible = visible;
                foreach (var r in helmet) if (r) r.enabled = visible;
                foreach (var r in underHelmet) if (r) r.enabled = !visible;
            }
            readonly List<(SkinnedMeshRenderer r, int i)> blinkShapes = new();
            readonly List<(Transform t, Quaternion rest)> lids = new();
            Light rim, key, fill; Color keyColor, fillColor; float keyIntensity, rimIntensity, fillIntensity;
            float pending;
            float blinkAt, blinkT = -1, glanceAt, glanceYaw, glanceTarget, deathT, castW, lowW;
            Animator anim;
            Transform head, jaw;
            Quaternion jawRest, headRest;
            float hitT = -1, t, seed;
            readonly int index;

            public Rig(PortraitStudio studio, Transform actor, RenderTexture rt, int index)
            {
                this.studio = studio; this.actor = actor; this.rt = rt; this.index = index;
                seed = index * 1.7f;
                Build();
            }

            public void SetPriority(PortraitHandle h, PortraitPriority p) { owners[h] = p; Refresh(); }

            public void Refresh()
            {
                priority = PortraitPriority.Hidden;
                foreach (var p in owners.Values) if (p > priority) priority = p;
            }

            public void Hit() => hitT = 0;

            void Build()
            {
                root = new GameObject($"Portrait Rig {index} · {actor.name}");
                root.transform.SetParent(studio.transform, false);
                root.transform.position = new Vector3(index * 12f, -2000f, 0);
                // clone under an inactive holder: Awake/OnEnable of gameplay scripts never run on the copy
                var holder = new GameObject("holder"); holder.SetActive(false); holder.transform.SetParent(root.transform, false);
                clone = Instantiate(actor.gameObject, holder.transform);
                clone.name = "Clone";
                // head-slot pieces worn by the actor and the renderers they hide (read before the scripts are stripped)
                var outfit = clone.GetComponent<DungeonSovereign.Characters.ModularOutfit>();
                if (outfit)
                    foreach (var p in outfit.pieces)
                        if (p.slot == DungeonSovereign.Characters.EquipmentSlot.Head && p.equipped && p.renderer)
                        {
                            helmet.Add(p.renderer);
                            if (p.hides != null) foreach (var h in p.hides) if (h) underHelmet.Add(h);
                        }
                Strip(clone);
                clone.transform.SetParent(root.transform, false);
                clone.transform.localPosition = Vector3.zero;
                clone.transform.localRotation = Quaternion.identity;
                clone.transform.localScale = actor.lossyScale;
                Kill(holder);
                foreach (var tr in clone.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = Layer;
                foreach (var r in clone.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                    if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true;
                }
                anim = clone.GetComponentInChildren<Animator>();
                if (anim)
                {
                    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    anim.applyRootMotion = false;
                    anim.enabled = false;   // VIS-05: stepped manually in Pose() only on frames the portrait renders
                    if (anim.isHuman) { head = anim.GetBoneTransform(HumanBodyBones.Head); jaw = anim.GetBoneTransform(HumanBodyBones.Jaw); }
                }
                var id = actor.GetComponent<PortraitIdentity>();
                if (!head && id && !string.IsNullOrEmpty(id.headPath)) head = clone.transform.Find(id.headPath);
                if (!head) head = FindHead(clone.transform);
                if (jaw) jawRest = jaw.localRotation;
                if (head) headRest = head.localRotation;
                FindEyelids();
                if (id && !id.portraitHelmet) SetHelmet(false);
                blinkAt = 1.5f + (seed % 2f); glanceAt = 2f + (seed % 3f);
                // VIS-05: frame the animated idle pose, not the bind pose (a combat stance turns the torso away)
                if (reactions && anim && anim.runtimeAnimatorController) anim.Update(0f);
                Frame(id);
            }

            static void Strip(GameObject go)
            {
                // scripts first (they may require the engine components removed next)
                foreach (var b in go.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(b);
                foreach (var b in go.GetComponentsInChildren<Behaviour>(true))
                    if (b is Light || b is Camera || b is AudioSource || b is UnityEngine.AI.NavMeshAgent || b is UnityEngine.AI.NavMeshObstacle || b is AudioListener)
                        Object.DestroyImmediate(b);
                // CP042 (ISS-007): a copied PhysX Cloth (the Death King's cape, CapeClothRig) was created on the clone's first
                // ClothScene.Update - 48-65 ms on the main thread in the first frame of the King fight, in every build run - and
                // then simulated every frame without its body colliders (removed below); the portrait cape follows its skinning
                if (!portraitCloth) foreach (var c in go.GetComponentsInChildren<Cloth>(true)) Object.DestroyImmediate(c);
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                foreach (var r in go.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(r);
                foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true)) if (ps) Object.DestroyImmediate(ps.gameObject);
            }

            /// <summary>Eyelids, when the model has them: blend shapes named blink / eye close / eyelid, or lid bones.</summary>
            void FindEyelids()
            {
                foreach (var r in clone.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (!r.sharedMesh) continue;
                    for (int i = 0; i < r.sharedMesh.blendShapeCount; i++)
                    {
                        var n = r.sharedMesh.GetBlendShapeName(i).ToLowerInvariant().Replace("_", "").Replace(" ", "");
                        if (n.Contains("blink") || n.Contains("eyeclose") || n.Contains("eyesclosed") || n.Contains("eyelid")) blinkShapes.Add((r, i));
                    }
                }
                foreach (var c in clone.GetComponentsInChildren<Transform>(true))
                {
                    var n = c.name.ToLowerInvariant();
                    if ((n.Contains("eyelid") || n.Contains("lid_") || n.EndsWith("lid")) && !n.Contains("end")) lids.Add((c, c.localRotation));
                }
            }

            static Transform FindHead(Transform t)
            {
                foreach (var c in t.GetComponentsInChildren<Transform>(true))
                {
                    var n = c.name.ToLowerInvariant();
                    if ((n == "head" || n.EndsWith(":head") || n.EndsWith("_head") || n.EndsWith(" head")) && !n.Contains("gear")) return c;
                }
                return null;
            }

            void Frame(PortraitIdentity id)
            {
                bool boss = id ? id.family == PortraitFamily.Boss : false;
                var b = new Bounds(root.transform.position, Vector3.zero);
                bool any = false;
                foreach (var r in clone.GetComponentsInChildren<Renderer>(true)) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                float height = Mathf.Max(0.5f, b.size.y);
                Vector3 face = head ? head.position : new Vector3(b.center.x, b.max.y - height * 0.09f, b.center.z);
                float headroom = id ? id.headroom : 0.12f;
                // frame: from the chest to just above the head; larger figures get a proportionally larger crop
                float frameH = Mathf.Clamp(height * (boss ? 0.3f : 0.34f), 0.45f, 2.6f);
                var look = face + Vector3.up * (headroom * 0.5f) - Vector3.up * frameH * 0.12f;
                var fwd = clone.transform.forward;
                // VIS-05: face the torso (shoulder line of the posed clone) - the tank's sword-and-shield idle turns the body
                // ~90 degrees, so the root's forward showed the back of his head
                if (reactions && anim && anim.isHuman)
                {
                    var l = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm); var r = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
                    if (l && r)
                    {
                        var f = Vector3.Cross(r.position - l.position, Vector3.up); f.y = 0;
                        if (f.sqrMagnitude > 1e-4f) { f.Normalize(); if (Vector3.Dot(f, fwd) > -0.5f) fwd = f; }
                    }
                }
                var camGo = new GameObject("Portrait Camera");
                camGo.transform.SetParent(root.transform, false);
                cam = camGo.AddComponent<Camera>();
                cam.fieldOfView = 24f;
                float dist = frameH * 0.5f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                var side = Quaternion.AngleAxis(boss ? -14f : -18f, Vector3.up) * fwd;
                camGo.transform.position = look + side * dist + Vector3.up * frameH * 0.06f;
                camGo.transform.LookAt(look);
                cam.nearClipPlane = 0.05f; cam.farClipPlane = dist + height * 2f;
                cam.cullingMask = 1 << Layer;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0, 0, 0, 0);
                cam.targetTexture = rt;
                cam.enabled = false;
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = false; data.renderShadows = false; data.antialiasing = AntialiasingMode.None;
                data.requiresDepthOption = CameraOverrideOption.Off; data.requiresColorOption = CameraOverrideOption.Off;
                // own lights (point lights with short range: they cannot reach the world 2 km above)
                key = Light(root.transform, look + (Quaternion.AngleAxis(-55, Vector3.up) * fwd) * dist * 0.8f + Vector3.up * frameH * 0.7f, new Color(1f, 0.9f, 0.78f), boss ? 6f : 3.2f, dist * 2.5f);
                rim = Light(root.transform, look + (Quaternion.AngleAxis(140, Vector3.up) * fwd) * dist * 0.7f + Vector3.up * frameH * 0.5f, new Color(0.55f, 0.68f, 1f), boss ? 5f : 2.6f, dist * 2.5f);
                keyColor = key.color; keyIntensity = key.intensity; rimIntensity = rim.intensity;
                fill = Light(root.transform, look + (Quaternion.AngleAxis(25, Vector3.up) * fwd) * dist + Vector3.down * frameH * 0.2f, new Color(0.8f, 0.78f, 0.82f), boss ? 1.6f : 0.9f, dist * 2.5f);
                fillColor = fill.color; fillIntensity = fill.intensity;
            }

            static Light Light(Transform parent, Vector3 at, Color c, float intensity, float range)
            {
                var go = new GameObject("Portrait Light");
                go.transform.SetParent(parent, false);
                go.transform.position = at;
                var l = go.AddComponent<Light>();
                l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
                l.cullingMask = 1 << Layer;
                return l;
            }

            public void Tick(int frame)
            {
                if (!clone) return;
                bool show = priority != PortraitPriority.Hidden;
                if (clone.activeSelf != show) clone.SetActive(show);
                if (!show) { cam.enabled = false; return; }
                float dt = Time.unscaledDeltaTime;
                t += dt; pending += dt;
                if (anim) anim.speed = dead ? 0 : 1;
                cam.enabled = priority >= PortraitPriority.High || (priority == PortraitPriority.Normal ? (frame + index) % 2 == 0 : (frame + index) % 4 == 0);
            }

            /// <summary>Only for portraits that render this frame (after the budget): the clone's Animator is stepped by
            /// the time since its last render (manual update - throttled portraits cost no animation or skinning on
            /// skipped frames), then the procedural layer is applied on top of the fresh pose.</summary>
            public void Pose()
            {
                if (!clone || !clone.activeSelf) return;
                float dt = pending; pending = 0;
                if (anim && anim.runtimeAnimatorController) anim.Update(dt);
                if (!reactions) { if (dead || !head) return; Legacy(dt); return; }
                React(dt);
            }

            /// <summary>VIS-05 procedural layer on top of the animator pose (LateUpdate, after animation): sway, occasional
            /// glance, blink (models with eyelids only), low-HP breathing and droop with a warmer key light, cast lift with a
            /// pulsing rim light in the class colour, hit shake, speech nod / jaw, and a slump when the hero dies.</summary>
            void React(float dt)
            {
                bool low = !dead && health < 0.35f;
                lowW = Mathf.MoveTowards(lowW, low ? 1 : 0, dt * 2f);
                castW = Mathf.MoveTowards(castW, casting && !dead ? 1 : 0, dt * 4f);
                deathT = dead ? deathT + dt : 0;
                float pulse = 0.75f + 0.25f * Mathf.Sin(t * 9f), beat = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(t * 2.6f));
                if (key) { key.color = Color.Lerp(keyColor, new Color(1f, 0.38f, 0.3f), lowW * 0.85f * beat); key.intensity = keyIntensity * (1f - lowW * 0.2f); }
                if (rim)
                {
                    rim.color = Color.Lerp(Color.Lerp(new Color(0.55f, 0.68f, 1f), new Color(1f, 0.25f, 0.2f), lowW * 0.7f), castTint, castW);
                    rim.intensity = rimIntensity * (1f + castW * 1.8f * pulse);
                }
                // casting: the hands' glow lights the face from below in the class colour
                if (fill) { fill.color = Color.Lerp(fillColor, castTint, castW); fill.intensity = fillIntensity * (1f + castW * 3.5f * pulse); }
                // blink (eyes stay shut once dead)
                if (CanBlink)
                {
                    if (!dead && blinkT < 0 && t >= blinkAt) { blinkT = 0; blinkAt = t + 2.2f + Mathf.Abs(Mathf.Sin(t * 7.3f + seed)) * 3.5f; }
                    float closed = dead ? 1 : 0;
                    if (blinkT >= 0) { blinkT += dt; closed = Mathf.Sin(Mathf.Clamp01(blinkT / 0.16f) * Mathf.PI); if (blinkT > 0.16f) blinkT = -1; }
                    foreach (var (r, i) in blinkShapes) if (r) r.SetBlendShapeWeight(i, closed * 100f);
                    foreach (var (lt, rest) in lids) if (lt) lt.localRotation = rest * Quaternion.Euler(closed * 25f, 0, 0);
                }
                if (!head) return;
                var basePose = anim && anim.runtimeAnimatorController ? head.localRotation : headRest;
                if (dead)
                {
                    float slump = Mathf.SmoothStep(0, 1, Mathf.Clamp01(deathT / 0.7f));
                    head.localRotation = basePose * Quaternion.Euler(16f * slump, 0, 7f * slump);
                    return;
                }
                // glance: a quick look aside and back every few seconds (not while casting or speaking)
                if (t >= glanceAt) { glanceTarget = Mathf.Approximately(glanceTarget, 0) && castW < 0.1f && speak < 0.05f ? (Mathf.Sin(t * 3.1f + seed) > 0 ? 9f : -9f) : 0; glanceAt = t + (glanceTarget != 0 ? 0.9f : 2.5f + Mathf.Abs(Mathf.Cos(t + seed)) * 3f); }
                glanceYaw = Mathf.MoveTowards(glanceYaw, glanceTarget, dt * 60f);
                float sway = Mathf.Sin((t + seed) * (0.9f + lowW * 1.3f)) * (1.6f + lowW * 1.4f);
                float breathe = Mathf.Sin(t * (1.4f + lowW * 3.2f)) * (0.6f + lowW * 2.4f);
                float nod = speak * (Mathf.Sin(t * 11f) * 0.5f + 0.5f) * 5f;
                float shake = 0;
                if (hitT >= 0) { hitT += dt; shake = Mathf.Sin(hitT * 45f) * 9f * Mathf.Max(0, 1 - hitT / 0.4f); if (hitT > 0.4f) hitT = -1; }
                float pitch = nod * 0.6f + breathe + lowW * 7f - castW * 6f;
                head.localRotation = basePose * Quaternion.Euler(pitch, sway + shake + glanceYaw, sway * 0.3f);
                if (jaw) jaw.localRotation = jawRest * Quaternion.Euler(speak * 18f, 0, 0);
            }

            void Legacy(float dt)
            {
                // procedural layer on top of the animator pose (applied in LateUpdate after animation)
                float sway = Mathf.Sin((t + seed) * 0.9f) * 1.6f;
                float nod = speak * (Mathf.Sin(t * 11f) * 0.5f + 0.5f) * 5f;
                float shake = 0;
                if (hitT >= 0) { hitT += dt; shake = Mathf.Sin(hitT * 45f) * 9f * Mathf.Max(0, 1 - hitT / 0.4f); if (hitT > 0.4f) hitT = -1; }
                // with an Animator the head pose is rewritten every frame; without one start from the rest pose (no drift)
                var basePose = anim && anim.runtimeAnimatorController ? head.localRotation : headRest;
                head.localRotation = basePose * Quaternion.Euler(nod * 0.6f, sway + shake, sway * 0.3f);
                if (jaw) jaw.localRotation = jawRest * Quaternion.Euler(speak * 18f, 0, 0);
            }

            public void Destroy()
            {
                if (root) Kill(root);
                clone = null; cam = null;
                if (rt) { rt.Release(); Kill(rt); rt = null; }
            }
        }
    }
}
