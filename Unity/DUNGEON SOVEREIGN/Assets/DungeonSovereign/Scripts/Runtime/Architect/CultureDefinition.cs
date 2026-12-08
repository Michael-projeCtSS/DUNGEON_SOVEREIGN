using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Architect
{
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Architect/Culture")]
    public class CultureDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string direction;
        public List<string> materials = new();
        public List<string> ornaments = new();
        public Color primary = Color.gray, accent = Color.white, light = new(1f, 0.7f, 0.4f);
        public List<string> unitFamilies = new();
        public List<string> trapFamilies = new();
        public List<string> environmentMechanics = new();
        [Tooltip("Folder of the culture's module kit under Prefabs/Environment (crypt = U04 kit).")]
        public string kitFolder;
        public bool inProduction;
    }
}
