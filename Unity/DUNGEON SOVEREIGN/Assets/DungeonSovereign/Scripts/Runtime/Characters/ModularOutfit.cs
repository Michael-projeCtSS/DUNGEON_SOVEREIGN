using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>
    /// Modular armour of one character (U09 CP024 · GD P0 "rzeczywista separacja wyposażenia").
    /// The body is a complete anatomy (skin, underlayer clothes) skinned to the shared skeleton; every armour
    /// piece is its own mesh on the same skeleton (rigid plates: uniform weights on one or two bones, soft parts:
    /// weights transferred from the body). The body mesh carries one submesh per region covered by a piece
    /// (exported as material slots BODY__&lt;piece&gt;); a worn piece hides its covered body submeshes so the skin
    /// never pokes through the plates, and an unequipped piece shows the anatomy again.
    /// Equip / Unequip / Swap work at runtime; the visible body is rebuilt as one submesh (one draw call).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ModularOutfit : MonoBehaviour
    {
        [Serializable]
        public class Piece
        {
            [Tooltip("Stable piece id (e.g. CUIRASS, PAULDRON_L).")]
            public string id = "";
            public EquipmentSlot slot = EquipmentSlot.Chest;
            public EquipmentRigidity rigidity = EquipmentRigidity.Rigid;
            [Tooltip("Renderer of the piece (child skinned to the character skeleton).")]
            public Renderer renderer;
            [Tooltip("Body submeshes hidden while this piece is worn.")]
            public int[] coveredSubmeshes = Array.Empty<int>();
            [Tooltip("Other renderers hidden while this piece is worn (e.g. the hair under a helmet). CP025.")]
            public Renderer[] hides = Array.Empty<Renderer>();
            public bool equipped = true;
        }

        [Tooltip("Complete body (anatomy + underlayer) with one submesh per covered region.")]
        public SkinnedMeshRenderer body;
        [Tooltip("Material of the visible body (all body submeshes share it). Empty: the first body material.")]
        public Material bodyMaterial;
        public List<Piece> pieces = new();

        public event Action<ModularOutfit> Changed;

        Mesh _source, _instance;
        int[][] _sourceTriangles;

        void Awake() => Apply();

        void OnDestroy()
        {
            if (_instance == null) return;
            if (body != null && body.sharedMesh == _instance) body.sharedMesh = _source;
            if (Application.isPlaying) Destroy(_instance); else DestroyImmediate(_instance);
        }

        public Piece Find(string id) => pieces.Find(p => p.id == id);
        Piece Find(Renderer r) => pieces.Find(p => p.renderer == r);
        public bool IsEquipped(string id) => Find(id)?.equipped ?? false;
        public IEnumerable<Piece> InSlot(EquipmentSlot slot) => pieces.FindAll(p => p.slot == slot);

        /// <summary>Wear or remove one piece. Returns false for an unknown id.</summary>
        public bool SetEquipped(string id, bool on)
        {
            var p = Find(id);
            if (p == null) return false;
            if (p.equipped == on) return true;
            p.equipped = on;
            Apply();
            return true;
        }

        public bool Equip(string id) => SetEquipped(id, true);
        public bool Unequip(string id) => SetEquipped(id, false);

        /// <summary>Wear or remove every piece of a slot (e.g. both pauldrons, both gauntlets).</summary>
        public int SetSlot(EquipmentSlot slot, bool on)
        {
            int n = 0;
            foreach (var p in pieces) if (p.slot == slot && p.equipped != on) { p.equipped = on; n++; }
            if (n > 0) Apply();
            return n;
        }

        /// <summary>Swap: remove one piece and wear another in a single rebuild.</summary>
        public bool Swap(string removeId, string equipId)
        {
            var a = Find(removeId); var b = Find(equipId);
            if (a == null || b == null) return false;
            a.equipped = false; b.equipped = true;
            Apply();
            return true;
        }

        /// <summary>Wear exactly the listed pieces (others removed). Unknown ids are ignored.</summary>
        public void SetLoadout(IEnumerable<string> ids)
        {
            var set = new HashSet<string>(ids);
            foreach (var p in pieces) p.equipped = set.Contains(p.id);
            Apply();
        }

        /// <summary>Body submeshes visible for the given pieces: every submesh not covered by a worn piece.</summary>
        public static List<int> VisibleSubmeshes(int subMeshCount, IEnumerable<Piece> pieces)
        {
            var hidden = new HashSet<int>();
            foreach (var p in pieces)
                if (p != null && p.equipped && p.coveredSubmeshes != null)
                    foreach (var s in p.coveredSubmeshes) hidden.Add(s);
            var vis = new List<int>(subMeshCount);
            for (int s = 0; s < subMeshCount; s++) if (!hidden.Contains(s)) vis.Add(s);
            return vis;
        }

        public int VisibleBodyTriangles => _instance != null ? (int)(_instance.GetIndexCount(0) / 3) : -1;
        public int SourceSubmeshCount => _source != null ? _source.subMeshCount : body != null && body.sharedMesh != null ? body.sharedMesh.subMeshCount : 0;

        /// <summary>Show worn pieces, hide the others and rebuild the visible body.</summary>
        public void Apply()
        {
            foreach (var p in pieces)
                if (p.renderer != null) p.renderer.enabled = p.equipped;
            var hidden = new HashSet<Renderer>();
            foreach (var p in pieces)
                if (p.equipped && p.hides != null) foreach (var r in p.hides) if (r != null) hidden.Add(r);
            foreach (var p in pieces)
                if (p.hides != null) foreach (var r in p.hides) if (r != null) r.enabled = !hidden.Contains(r) && (Find(r) is not { } owner || owner.equipped);
            if (body == null) { Changed?.Invoke(this); return; }
            if (_source == null)
            {
                _source = body.sharedMesh;
                if (_source == null) return;
                if (!_source.isReadable)
                {
                    // The body stays whole (pieces still toggle) instead of being rebuilt from unreadable data.
                    Debug.LogError($"ModularOutfit '{name}': body mesh '{_source.name}' needs Read/Write (import modular bodies as *_MOD_*).", this);
                    _source = null;
                    Changed?.Invoke(this);
                    return;
                }
                _sourceTriangles = new int[_source.subMeshCount][];
                for (int s = 0; s < _source.subMeshCount; s++) _sourceTriangles[s] = _source.GetTriangles(s);
                if (bodyMaterial == null && body.sharedMaterials.Length > 0) bodyMaterial = body.sharedMaterials[0];
                _instance = Instantiate(_source);
                _instance.name = _source.name + " (outfit)";
            }
            var tris = new List<int>();
            foreach (var s in VisibleSubmeshes(_sourceTriangles.Length, pieces)) tris.AddRange(_sourceTriangles[s]);
            _instance.subMeshCount = 1;
            _instance.SetTriangles(tris, 0, false);
            body.sharedMesh = _instance;
            if (bodyMaterial != null) body.sharedMaterials = new[] { bodyMaterial };
            Changed?.Invoke(this);
        }
    }
}
