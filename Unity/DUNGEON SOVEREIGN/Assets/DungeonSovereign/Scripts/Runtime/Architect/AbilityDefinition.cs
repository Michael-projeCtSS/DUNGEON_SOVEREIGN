using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Architect
{
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Architect/Ability")]
    public class AbilityDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public AbilityFamily family;
        [Tooltip("Mechanic budget points; the boss budget caps the sum.")]
        public int budget = 1;
        [Tooltip("Telegraph shown to the party before the effect (readability requirement).")]
        public string telegraph;
        [Tooltip("Empty = available; otherwise an effect id (BossAbility) from synergies, research, equipment or alliances.")]
        public string requiresUnlock;
    }
}
