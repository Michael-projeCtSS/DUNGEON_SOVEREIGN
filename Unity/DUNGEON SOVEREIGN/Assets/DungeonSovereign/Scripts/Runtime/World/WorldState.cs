using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DungeonSovereign.World
{
    public enum CharacterRole { Lord, Boss, Commander, Ally, Rival, Prisoner, FactionLeader, EventParticipant, Absent, Defeated }

    /// <summary>What a character does now; history keeps earlier roles. Identity stays in LegendaryCharacterDefinition.</summary>
    [Serializable]
    public class CharacterRoleAssignment
    {
        public string characterId;
        public CharacterRole role;
        [Tooltip("Domain, dungeon, encounter or event the role refers to.")]
        public string contextId;
        public int sinceChapter;
        public int untilChapter = -1;
        public string note;
    }

    public enum Stance { Hostile, Rivalry, Neutral, Distrust, Cooperation, TemporaryPact, StrategicAlliance, Subordination, Vassal, War, Betrayed }

    [Serializable]
    public class PactTerms
    {
        public List<string> sharedUnits = new();
        public List<string> sharedTechnologies = new();
        public List<string> sharedAbilities = new();
        public int expiresAtTurn = -1;
    }

    /// <summary>Directed relation (a's view of b). Separate axes, not a single good/evil bar (GDD).</summary>
    [Serializable]
    public class Relation
    {
        public string a, b;
        public Stance stance = Stance.Neutral;
        [Range(-100, 100)] public int trust, respect, fear;
        public PactTerms pact;
    }

    public enum ThreatStage { Unknown, Noticed, GuildAnalysis, FactionInterest, SpecialistExpeditions, LegendaryIntervention, RaidOrStrategicEvent }

    /// <summary>How the world sees one lord (the player or an NPC lord). Drives escalation from ordinary parties up to
    /// legendary interventions; works for every lord, not only the player.</summary>
    [Serializable]
    public class LordStanding
    {
        public string lordId;
        public int notoriety, influence, power;
        public int expeditions, failedExpeditions, clearedExpeditions;
        public ThreatStage stage;
        public List<string> interveningCharacters = new();

        /// <summary>Working thresholds (balance later): failures and notoriety raise the stage step by step; a stage
        /// never jumps over the ones before it, so the world reacts visibly before a legendary intervention.</summary>
        public ThreatStage NextStage()
        {
            float failRate = expeditions == 0 ? 0 : failedExpeditions / (float)expeditions;
            var target = ThreatStage.Unknown;
            if (notoriety >= 10) target = ThreatStage.Noticed;
            if (notoriety >= 25 && failRate >= 0.3f) target = ThreatStage.GuildAnalysis;
            if (notoriety >= 45 && failRate >= 0.4f) target = ThreatStage.FactionInterest;
            if (notoriety >= 65 && failRate >= 0.5f && expeditions >= 10) target = ThreatStage.SpecialistExpeditions;
            if (notoriety >= 80 && failRate >= 0.6f && expeditions >= 20) target = ThreatStage.LegendaryIntervention;
            if (notoriety >= 95 && failRate >= 0.7f && expeditions >= 30) target = ThreatStage.RaidOrStrategicEvent;
            return target > stage ? stage + 1 : target < stage - 1 ? stage - 1 : stage;
        }
    }

    [Serializable]
    public class WorldState
    {
        public int formatVersion = 1;
        public int chapter = 1, turn;
        public List<CharacterRoleAssignment> roles = new();
        public List<Relation> relations = new();
        public List<LordStanding> standings = new();

        public CharacterRoleAssignment CurrentRole(string characterId) =>
            roles.Where(r => r.characterId == characterId && r.sinceChapter <= chapter && (r.untilChapter < 0 || r.untilChapter >= chapter))
                 .OrderByDescending(r => r.sinceChapter).FirstOrDefault();

        /// <summary>Change a character's role without duplicating the character: closes the current assignment.</summary>
        public void AssignRole(string characterId, CharacterRole role, string context, string note = null)
        {
            var cur = CurrentRole(characterId);
            if (cur != null) { if (cur.sinceChapter == chapter) roles.Remove(cur); else cur.untilChapter = chapter - 1; }
            roles.Add(new CharacterRoleAssignment { characterId = characterId, role = role, contextId = context, sinceChapter = chapter, note = note });
        }

        public Relation RelationOf(string a, string b)
        {
            var r = relations.FirstOrDefault(x => x.a == a && x.b == b);
            if (r == null) relations.Add(r = new Relation { a = a, b = b });
            return r;
        }
    }
}
