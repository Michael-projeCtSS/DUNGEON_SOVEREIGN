using UnityEngine;

namespace DungeonSovereign.Presentation
{
    /// <summary>U09-CP053: live bow string for a bow model without a modelled string (NOCK_TOP / NOCK_BOTTOM children).
    /// Presentation only, driven by where the animated draw hand is - no combat timing or event is read or changed:
    /// the hand near the quiver opening takes an arrow, the hand on the string nocks it and pulls the string to the
    /// pinch point, the hand leaving the drawn string releases it (string snaps back, the arrow flies for a moment).
    /// A hand that never reaches the quiver or the string (melee clips) leaves the bow at rest.</summary>
    [DisallowMultipleComponent]
    public sealed class BowString : MonoBehaviour
    {
        public Transform nockTop, nockBottom, drawHand, quiverMouth;
        public GameObject arrowPrefab;
        public Material stringMaterial;
        [Tooltip("String radius in metres.")] public float width = 0.0026f;
        [Tooltip("Hand-to-string distance that catches the string.")] public float catchRadius = 0.32f;
        [Tooltip("Hand-to-quiver-mouth distance that takes an arrow.")] public float quiverRadius = 0.16f;
        [Tooltip("Pinch point offset from the hand bone towards the fingers, metres.")] public float pinch = 0.07f;

        public enum Phase { Rest, Holding, Drawn, Released }
        public Phase phase { get; private set; }
        public float drawMetres { get; private set; }

        LineRenderer line;
        Vector3 lastPinch; float maxDraw, heldFor; bool anchored;
        Transform arrow;
        float releasedFor;
        Vector3 flyDir;

        void Awake()
        {
            if (!nockTop) nockTop = Find("NOCK_TOP");
            if (!nockBottom) nockBottom = Find("NOCK_BOTTOM");
            line = GetComponent<LineRenderer>();
            if (!line) line = gameObject.AddComponent<LineRenderer>();     // not '??': a missing component is a fake null in the editor
            line.positionCount = 3; line.useWorldSpace = true; line.widthMultiplier = width * 2f;
            line.numCapVertices = 0; line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (stringMaterial) line.sharedMaterial = stringMaterial;
        }

        Transform Find(string n)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
            return null;
        }

        Vector3 Pinch => drawHand ? drawHand.position + (drawHand.position - drawHand.parent.position).normalized * pinch : Vector3.zero;

        void LateUpdate() => Step(Time.deltaTime);

        /// <summary>One presentation step (LateUpdate, after the Animator); public for tests.</summary>
        public void Step(float dt)
        {
            if (!nockTop || !nockBottom) return;
            if (!line) Awake();
            Vector3 a = nockTop.position, b = nockBottom.position, rest = (a + b) * 0.5f, mid = rest;
            Vector3 grip = transform.position;
            Vector3 back = rest - grip; back -= Vector3.Project(back, a - b);
            if (back.sqrMagnitude < 1e-6f) back = -transform.right;
            back.Normalize();                                       // from the grip towards the string (the archer's side)
            var p = Pinch;
            switch (phase)
            {
                case Phase.Rest:
                    if (drawHand && arrowPrefab && (ReachesQuiver(p) || (quiverMouth && (p - quiverMouth.position).magnitude < quiverRadius))) { Take(); phase = Phase.Holding; }
                    break;
                case Phase.Holding:
                    if (arrow) { arrow.position = p - (p - drawHand.position).normalized * 0.04f; arrow.rotation = Quaternion.LookRotation((p - drawHand.position).normalized); }
                    if (Near(p, a, b) < catchRadius) { phase = Phase.Drawn; maxDraw = 0f; heldFor = 0f; anchored = false; }
                    break;
                case Phase.Drawn:
                    {
                        // the string follows the pinch; release = the hand held at full draw, then jumping further back
                        // (the recoil after the loose) - a slow creep at anchor or the draw itself never releases
                        float d = (p - rest).magnitude;
                        float speed = (p - lastPinch).magnitude / Mathf.Max(dt, 1e-4f);
                        heldFor = speed < 0.35f ? heldFor + dt : 0f;
                        if (heldFor > 0.25f) anchored = true;
                        if (d > 0.95f || (anchored && d > maxDraw + 0.05f)) { Release(grip - p); break; }
                        maxDraw = Mathf.Max(maxDraw, d);
                        mid = p; drawMetres = Mathf.Max(0f, Vector3.Dot(p - rest, back));
                        if (arrow) { arrow.position = mid; arrow.rotation = Quaternion.LookRotation(grip - mid, a - b); }
                    }
                    break;
                case Phase.Released:
                    if (arrow) arrow.position += flyDir * 38f * dt;
                    releasedFor += dt;
                    if (releasedFor > 0.45f) { if (arrow) Kill(arrow.gameObject); arrow = null; phase = Phase.Rest; }
                    break;
            }
            if (phase != Phase.Drawn) drawMetres = 0f;
            lastPinch = p;
            line.SetPosition(0, a); line.SetPosition(1, mid); line.SetPosition(2, b);
        }

        /// <summary>The draw hand over the shoulder behind the back (a back quiver), in the hero's own frame.</summary>
        bool ReachesQuiver(Vector3 p)
        {
            if (!hero) { var an = GetComponentInParent<Animator>(); hero = an ? an.transform : transform.root; }
            var l = hero.InverseTransformPoint(p);
            return l.z < -0.2f && l.y > 1.12f;
        }
        Transform hero;

        static float Near(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            return (a + ab * t - p).magnitude;
        }

        void Take()
        {
            if (arrow) Kill(arrow.gameObject);
            arrow = Instantiate(arrowPrefab).transform; arrow.name = "Arrow (held)";
            foreach (var c in arrow.GetComponentsInChildren<Collider>(true)) Kill(c);
        }

        void Release(Vector3 dir)
        {
            phase = Phase.Released; releasedFor = 0f;
            flyDir = dir.sqrMagnitude > 1e-6f ? dir.normalized : transform.forward;
            if (arrow) arrow.rotation = Quaternion.LookRotation(flyDir);
        }

        static void Kill(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        void OnDisable()
        {
            if (arrow) Kill(arrow.gameObject);
            arrow = null; phase = Phase.Rest;
        }
    }
}
