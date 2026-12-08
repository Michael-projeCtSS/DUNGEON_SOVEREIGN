using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonSovereign.EditorTools
{
    /// <summary>U05A: dungeon VFX as Shuriken particle prefabs with procedural textures (no third-party assets):
    /// fire, smoke, dust, mist, sparks, runes and necromancy. Status: TECHNICAL PLACEHOLDER quality, ART REVIEW REQUIRED.</summary>
    public static class U05VfxBuilder
    {
        public const string Dir = "Assets/DungeonSovereign/Art/VFX/U05/";
        public const string PrefabDir = "Assets/DungeonSovereign/Prefabs/VFX/";
        public static readonly string[] Ids = { "FIRE", "SMOKE", "DUST", "MIST", "SPARKS", "RUNES", "NECROMANCY" };

        static Texture2D Tex(string name, System.Func<float, float, float> alpha, int size = 128)
        {
            var path = Dir + name + ".png";
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2 - 1, v = (y + 0.5f) / size * 2 - 1;
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(alpha(u, v))));
                }
            t.Apply();
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.alphaIsTransparency = true; imp.mipmapEnabled = true; imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static float Noise(float u, float v, float f) => Mathf.PerlinNoise(u * f + 13.1f, v * f + 7.7f);

        static Material Mat(string name, Texture2D tex, bool additive)
        {
            var path = Dir + "M_VFX_" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Surface", 1); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetFloat("_Blend", additive ? 2 : 0);
            m.SetFloat("_SrcBlend", (float)(additive ? BlendMode.One : BlendMode.SrcAlpha));
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0); m.renderQueue = 3000;
            if (additive) m.EnableKeyword("_BLENDMODE_ADD"); else m.DisableKeyword("_BLENDMODE_ADD");
            m.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(m);
            return m;
        }

        static ParticleSystem System(string id, out GameObject go)
        {
            go = new GameObject("VFX_" + id);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.playOnAwake = true; main.loop = true; main.prewarm = true; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            return ps;
        }

        static Gradient Grad(params (Color c, float t)[] keys)
        {
            var g = new Gradient();
            var ck = new GradientColorKey[keys.Length]; var ak = new GradientAlphaKey[keys.Length];
            for (int i = 0; i < keys.Length; i++) { ck[i] = new GradientColorKey(keys[i].c, keys[i].t); ak[i] = new GradientAlphaKey(keys[i].c.a, keys[i].t); }
            g.SetKeys(ck, ak); return g;
        }

        public static string Build()
        {
            Directory.CreateDirectory(Dir); Directory.CreateDirectory(PrefabDir);
            var soft = Tex("T_VFX_Soft", (u, v) => Mathf.Pow(1 - Mathf.Clamp01(Mathf.Sqrt(u * u + v * v)), 2f));
            var puff = Tex("T_VFX_Puff", (u, v) => Mathf.Pow(1 - Mathf.Clamp01(Mathf.Sqrt(u * u + v * v)), 1.5f) * (0.55f + 0.45f * Noise(u, v, 3.2f)));
            var flame = Tex("T_VFX_Flame", (u, v) => { float w = 0.55f * (1 - (v + 1) / 2) + 0.12f; return Mathf.Clamp01(1 - Mathf.Abs(u) / w) * Mathf.Clamp01((1 - v) * 1.4f) * Mathf.Clamp01((v + 1) * 2.5f); });
            var spark = Tex("T_VFX_Spark", (u, v) => Mathf.Pow(Mathf.Clamp01(1 - Mathf.Sqrt(u * u * 6 + v * v * 0.6f)), 1.5f), 64);
            var rune = Tex("T_VFX_Rune", (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u);
                float ring = Mathf.Clamp01(1 - Mathf.Abs(r - 0.82f) * 28) + Mathf.Clamp01(1 - Mathf.Abs(r - 0.62f) * 40);
                float ticks = r > 0.64f && r < 0.8f && Mathf.Abs(Mathf.Sin(a * 9)) > 0.93f ? 1 : 0;
                float star = Mathf.Clamp01(1 - Mathf.Abs(r * Mathf.Cos(Mathf.Repeat(a, Mathf.PI * 2 / 5) - Mathf.PI / 5) - 0.36f) * 30) * (r < 0.62f ? 1 : 0);
                return ring + ticks + star;
            }, 256);

            var mFire = Mat("Fire", flame, true); var mSmoke = Mat("Smoke", puff, false); var mDust = Mat("Dust", soft, false);
            var mMist = Mat("Mist", puff, false); var mSpark = Mat("Sparks", spark, true); var mRune = Mat("Runes", rune, true); var mNecro = Mat("Necromancy", puff, true);

            GameObject go; ParticleSystem ps; ParticleSystem.MainModule main; ParticleSystem.EmissionModule em; ParticleSystem.ShapeModule sh;

            // FIRE: tall flame tongues + embers child
            ps = System("FIRE", out go); main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.7f); main.startRotation = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
            em = ps.emission; em.rateOverTime = 38; sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8; sh.radius = 0.18f; sh.rotation = new Vector3(-90, 0, 0);
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Grad((new Color(1f, 0.85f, 0.45f, 0f), 0), (new Color(1f, 0.6f, 0.2f, 0.9f), 0.15f), (new Color(0.9f, 0.25f, 0.06f, 0.5f), 0.6f), (new Color(0.3f, 0.05f, 0.02f, 0f), 1));
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, 0.25f));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mFire;
            var light = new GameObject("Light").AddComponent<Light>(); light.transform.SetParent(go.transform, false); light.transform.localPosition = Vector3.up * 0.6f;
            light.type = LightType.Point; light.color = new Color(1f, 0.6f, 0.28f); light.range = 6; light.intensity = 2.2f; light.shadows = LightShadows.None;
            light.gameObject.AddComponent<DungeonSovereign.Dungeon.TorchFlicker>();
            Save(go);

            // SMOKE: slow dark rising puffs
            ps = System("SMOKE", out go); main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.6f); main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            em = ps.emission; em.rateOverTime = 6; sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12; sh.radius = 0.3f; sh.rotation = new Vector3(-90, 0, 0);
            col = ps.colorOverLifetime; col.enabled = true; col.color = Grad((new Color(0.2f, 0.2f, 0.22f, 0), 0), (new Color(0.22f, 0.21f, 0.23f, 0.75f), 0.2f), (new Color(0.25f, 0.25f, 0.28f, 0), 1));
            sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.6f, 1, 2.2f));
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mSmoke; Save(go);

            // DUST: motes drifting in a room volume
            ps = System("DUST", out go); main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f); main.startSpeed = 0.05f; main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f); main.maxParticles = 400;
            em = ps.emission; em.rateOverTime = 34; sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(8, 3.5f, 8); sh.position = new Vector3(0, 2, 0);
            col = ps.colorOverLifetime; col.enabled = true; col.color = Grad((new Color(1f, 0.92f, 0.75f, 0), 0), (new Color(1f, 0.92f, 0.75f, 0.55f), 0.3f), (new Color(1f, 0.92f, 0.75f, 0), 1));
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.15f; noise.frequency = 0.3f;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mDust; Save(go);

            // MIST: low ground fog (chasms, crypt floors)
            ps = System("MIST", out go); main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f); main.startSpeed = 0.08f; main.startSize = new ParticleSystem.MinMaxCurve(2.5f, 4f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            em = ps.emission; em.rateOverTime = 5; sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(6, 0.2f, 6); sh.position = new Vector3(0, 0.3f, 0);
            col = ps.colorOverLifetime; col.enabled = true; col.color = Grad((new Color(0.55f, 0.75f, 0.8f, 0), 0), (new Color(0.6f, 0.8f, 0.85f, 0.32f), 0.4f), (new Color(0.55f, 0.75f, 0.8f, 0), 1));
            rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            var r1 = go.GetComponent<ParticleSystemRenderer>(); r1.sharedMaterial = mMist; r1.renderMode = ParticleSystemRenderMode.HorizontalBillboard; Save(go);

            // SPARKS: forge / impact sparks with gravity
            ps = System("SPARKS", out go); main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f); main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4.5f); main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
            main.gravityModifier = 0.9f; main.startColor = new Color(1f, 0.7f, 0.3f);
            em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0, 18, 26, 0, 0.7f) });
            sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35; sh.radius = 0.05f; sh.rotation = new Vector3(-90, 0, 0);
            var r2 = go.GetComponent<ParticleSystemRenderer>(); r2.sharedMaterial = mSpark; r2.renderMode = ParticleSystemRenderMode.Stretch; r2.velocityScale = 0.06f; r2.lengthScale = 1.5f; Save(go);

            // RUNES: a slowly turning ground glyph + rising motes
            ps = System("RUNES", out go); main = ps.main;
            main.startLifetime = 4f; main.startSpeed = 0; main.startSize = 2.4f; main.maxParticles = 2; main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startColor = new Color(0.3f, 0.95f, 0.85f, 1f);
            em = ps.emission; em.rateOverTime = 0.5f; sh = ps.shape; sh.enabled = false;
            col = ps.colorOverLifetime; col.enabled = true; col.color = Grad((new Color(1, 1, 1, 0), 0), (new Color(1, 1, 1, 0.9f), 0.25f), (new Color(1, 1, 1, 0.9f), 0.75f), (new Color(1, 1, 1, 0), 1));
            rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = 0.25f;
            var r3 = go.GetComponent<ParticleSystemRenderer>(); r3.sharedMaterial = mRune; r3.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            go.transform.localPosition = Vector3.zero;
            var motes = new GameObject("Motes").AddComponent<ParticleSystem>(); motes.transform.SetParent(go.transform, false); motes.transform.localPosition = Vector3.up * 0.05f;
            motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            main = motes.main; main.loop = true; main.prewarm = true; main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.5f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f); main.startColor = new Color(0.35f, 1f, 0.9f);
            em = motes.emission; em.rateOverTime = 14; sh = motes.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 1.1f; sh.rotation = new Vector3(-90, 0, 0);
            var mr = motes.GetComponent<ParticleSystemRenderer>(); mr.sharedMaterial = mSpark; mr.shadowCastingMode = ShadowCastingMode.Off;
            var rl = new GameObject("Light").AddComponent<Light>(); rl.transform.SetParent(go.transform, false); rl.transform.localPosition = Vector3.up * 0.5f;
            rl.type = LightType.Point; rl.color = new Color(0.32f, 0.95f, 0.86f); rl.range = 4.5f; rl.intensity = 1.6f; rl.shadows = LightShadows.None;
            Save(go);

            // NECROMANCY: swirling green-teal soul wisps spiralling up
            ps = System("NECROMANCY", out go); main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.5f); main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            em = ps.emission; em.rateOverTime = 26; sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 1.2f; sh.rotation = new Vector3(-90, 0, 0);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
            vel.orbitalY = new ParticleSystem.MinMaxCurve(1.4f); vel.radial = new ParticleSystem.MinMaxCurve(-0.35f); vel.y = new ParticleSystem.MinMaxCurve(0.9f);
            vel.x = new ParticleSystem.MinMaxCurve(0f); vel.z = new ParticleSystem.MinMaxCurve(0f);
            col = ps.colorOverLifetime; col.enabled = true; col.color = Grad((new Color(0.3f, 1f, 0.6f, 0), 0), (new Color(0.3f, 1f, 0.7f, 0.8f), 0.2f), (new Color(0.2f, 0.6f, 0.9f, 0.4f), 0.7f), (new Color(0.1f, 0.2f, 0.4f, 0), 1));
            sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 0.4f, 1, 1.2f));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mNecro;
            var nl = new GameObject("Light").AddComponent<Light>(); nl.transform.SetParent(go.transform, false); nl.transform.localPosition = Vector3.up * 1f;
            nl.type = LightType.Point; nl.color = new Color(0.35f, 1f, 0.65f); nl.range = 5f; nl.intensity = 1.8f; nl.shadows = LightShadows.None;
            Save(go);

            AssetDatabase.SaveAssets();
            return $"vfx: {Ids.Length} prefabs -> {PrefabDir}";
        }

        static void Save(GameObject go)
        {
            PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "PF_" + go.name + ".prefab");
            Object.DestroyImmediate(go);
        }
    }
}
