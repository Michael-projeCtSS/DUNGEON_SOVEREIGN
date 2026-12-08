using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonSovereign.Dungeon
{
    /// <summary>
    /// Camera cutaway for the 2.5D view: an occluder module whose room side (+Z) faces away from the camera, and that
    /// stands between the camera and the focus, renders shadows only. Walls behind the focus stay visible, so the room
    /// keeps its silhouette while units stay readable. Wall props parented under the module hide with it.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class WallCutaway : MonoBehaviour
    {
        public bool cutaway = true;
        [Tooltip("Only modules this close to the focus (horizontal metres) are considered.")]
        public float radius = 22f;
        [Tooltip("How directly the camera must look along the wall's room side to hide it.")]
        public float facing = 0.25f;
        public Transform focus;
        public int Hidden { get; private set; }

        void LateUpdate() => Apply();

        /// <summary>Recompute which occluders hide (also callable in edit mode for captures and tests).</summary>
        public void Apply()
        {
            Hidden = 0;
            var fwd = transform.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = transform.up; fwd.y = 0f; fwd.Normalize();
            var ctrl = GetComponent<DungeonSovereign.Cameras.StrategyCameraController>();
            Vector3 f = focus != null ? focus.position : ctrl != null ? ctrl.pivot : transform.position + transform.forward * 10f;
            foreach (var m in DungeonModule.Occluders)
            {
                if (m == null) continue;
                bool hide = false;
                if (cutaway)
                {
                    var n = m.transform.forward; n.y = 0f; n.Normalize();
                    var to = f - m.transform.position; to.y = 0f;
                    float d = to.magnitude;
                    // room side faces away from the camera, the focus lies on the room side, wall is near the focus
                    hide = d < radius && Vector3.Dot(n, fwd) > facing && Vector3.Dot(n, to) > -0.5f
                           && Vector3.Dot(m.transform.position - transform.position, fwd) > 0f;
                }
                if (hide) Hidden++;
                foreach (var r in m.GetComponentsInChildren<Renderer>())
                    r.shadowCastingMode = hide ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }
        }
    }
}
