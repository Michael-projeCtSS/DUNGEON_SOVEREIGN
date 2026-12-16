using System;
using System.Collections.Generic;
using DungeonSovereign.Combat;

namespace DungeonSovereign.Audio.Sfx
{
    /// <summary>One sound to play: contract key, the combatant it sounds at, priority (higher wins when voices run out).</summary>
    public readonly struct SfxCue
    {
        public readonly string key; public readonly int at; public readonly int priority;
        /// <summary>Seconds after the event (CP035: the bone spear hit lands when the projectile arrives).</summary>
        public readonly float delay;
        public SfxCue(string key, int at, int priority, float delay = 0f) { this.key = key; this.at = at; this.priority = priority; this.delay = delay; }
        public override string ToString() => $"{key}@{at}";
    }

    /// <summary>
    /// AUD-07 (U09 CP032): pure logic of the combat SFX director - maps real <see cref="CombatEvent"/>s to contract keys
    /// (docs/production/contracts/AUDIO_EVENTS_CONTRACT.md v1.1) and enforces the playback budget: voices per key,
    /// 32 voices in total, minimum retrigger gap per key and source, priority on overflow. No Unity objects: tested in
    /// EditMode; <see cref="SfxDirector"/> plays the accepted cues.
    /// Mix V2 (CP034, reports/U09/data/sfx_mix_audit_cp03*.json): the CP032 fight had 17 of 19 headline cues (boss casts,
    /// interrupts, boss death, voice) masked by swings and impacts (median -5.7 dB against everything else, swings + impacts
    /// 64% of the energy) and a +5 dBFS pre-limit peak from identical files started in the same simulation tick. V2 adds
    /// category trims, a sidechain duck of weapons/creatures/steps under headline cues and dialogue, and at most two
    /// starts of one key within 30 ms (the second 25 ms late). <see cref="mixV2"/> = false restores the CP032 mix.
    /// </summary>
    public sealed class SfxDirectorCore
    {
        public const int MaxVoices = 32;
        /// <summary>Flight time of the bone spear projectile (CombatVfx) = delay of its hit sound.</summary>
        public const float SpearFlight = 0.45f;
        public const int PBoss = 5, PSpell = 4, PWeapon = 3, PCreature = 2, PFoot = 1;

        public static int VoicesFor(string key) =>
            key.StartsWith("sfx.foot.") ? 10 : key.StartsWith("sfx.weapon.swing") ? 6 : key.StartsWith("sfx.weapon.impact") || key == "sfx.shield.block" ? 8
            : key.StartsWith("sfx.spell.") || key.StartsWith("sfx.heal.") ? 6 : 3;

        /// <summary>Minimum seconds between two plays of the same key from the same combatant.</summary>
        public static float GapFor(string key) => key == "sfx.heal.holy" ? 0.8f : key.StartsWith("sfx.foot.") ? 0.12f : 0.06f;

        readonly Dictionary<(string, int), float> lastPlay = new();
        readonly List<(string key, float end, int priority)> playing = new();
        public int accepted, droppedGap, droppedVoices;

        // ------------------------------------------------------------------ mix V2 (CP034)
        public bool mixV2 = true;
        public const float CoincidenceWindow = 0.03f, CoincidenceDelay = 0.025f;
        public const int CoincidenceMax = 2;
        public const float DuckHeadlineDb = -8f, DuckVoiceDb = -6f, DuckAttack = 0.03f, DuckRelease = 0.25f, DuckHoldMax = 1f;
        /// <summary>Requested cues, cues dropped as coincident (same key, same instant), voices stolen on overflow.</summary>
        public int requested, droppedCoincident, stolen;
        /// <summary>Keys asked for that the bank has no file for (silent keys), with counts.</summary>
        public readonly Dictionary<string, int> missing = new();
        /// <summary>Delay (s) the last admitted cue must start with (staggered coincident start).</summary>
        public float LastDelay { get; private set; }
        /// <summary>Every duck window (from, to, depth dB), in order: recorders replay the envelope offline.</summary>
        public readonly List<(float from, float to, float db)> duckLog = new();
        readonly List<(float from, float to, float db)> ducks = new();
        readonly Dictionary<string, (float t, int n)> coincident = new();
        float voiceFrom = -1f;

        /// <summary>Cues that must stay readable over the fight: boss casts and warnings, interrupts, boss death, stingers.</summary>
        public static bool IsHeadline(string key) =>
            key == "sfx.spell.cast.shadow" || key == "sfx.telegraph.warn" || key == "sfx.spell.interrupt" || key == "sfx.death.boss"
            || key.StartsWith("sfx.boss.") || key.StartsWith("sfx.encounter.") || key.StartsWith("sfx.stinger.");

        /// <summary>Weapons, creatures and steps give way to headline cues and dialogue.</summary>
        public static bool Duckable(int priority) => priority <= PWeapon;

        /// <summary>V2 category level (dB) against the bank volume: the dense families down, warnings up.</summary>
        public static float TrimDb(SfxCue c)
        {
            string k = c.key;
            if (IsHeadline(k)) return 3f;
            if (k.StartsWith("sfx.foot.")) return -6f;
            if (k.StartsWith("sfx.weapon.impact.")) return -4f;
            if (k.StartsWith("sfx.weapon.swing.") || k == "sfx.bow.release") return c.priority >= PBoss ? 0f : -4f;
            if (k == "sfx.shield.block") return -2f;
            if (k.StartsWith("sfx.spell.cast.")) return -2f;
            return 0f;
        }

        /// <summary>Duck (dB, ≤ 0) for a cue of this priority at <paramref name="now"/>.</summary>
        public float DuckDb(float now, int priority)
        {
            if (!mixV2 || !Duckable(priority)) return 0f;
            float d = 0f;
            if (voiceFrom >= 0 && now >= voiceFrom) d = DuckVoiceDb * Math.Min(1f, (now - voiceFrom) / DuckAttack);
            for (int i = ducks.Count - 1; i >= 0; i--)
            {
                var w = ducks[i];
                if (now > w.to + DuckRelease + 5f) { ducks.RemoveAt(i); continue; }
                if (now < w.from) continue;
                float a = now < w.from + DuckAttack ? (now - w.from) / DuckAttack : now <= w.to ? 1f : 1f - (now - w.to) / DuckRelease;
                if (a > 0) d = Math.Min(d, w.db * a);
            }
            return d;
        }

        /// <summary>Linear gain of a cue relative to the bank volume, without the duck (trim only; 1 in V1).</summary>
        public float Trim(SfxCue c) => mixV2 ? AudioBusLevels.DbToLinear(TrimDb(c)) : 1f;

        /// <summary>Dialogue on/off (VoiceDirector): ducks weapons, creatures and steps while a line plays.</summary>
        public void Voice(bool speaking, float now)
        {
            if (!mixV2) return;
            if (speaking && voiceFrom < 0) voiceFrom = now;
            else if (!speaking && voiceFrom >= 0) { var w = (voiceFrom, now, DuckVoiceDb); ducks.Add(w); duckLog.Add(w); voiceFrom = -1f; }
        }

        public void Missing(string key) => missing[key] = (missing.TryGetValue(key, out var n) ? n : 0) + 1;

        /// <summary>Key to play when the bank has no file for <paramref name="key"/> (null = stay silent).
        /// CP038: Audio Factory batch 2 keys fall back to the nearest batch 1 sound; stingers, phase and enrage stay silent.</summary>
        public static string Fallback(string key) => key switch
        {
            "sfx.telegraph.warn" => "sfx.spell.cast.shadow",
            "sfx.summon.rise" => "sfx.creature.skeleton.aggro",
            "sfx.foot.bone.stone" => "sfx.foot.light.stone",
            "sfx.weapon.impact.flesh" => "sfx.weapon.impact.metal",
            "sfx.arrow.impact" => "sfx.weapon.impact.bone",
            _ => null,
        };

        /// <summary>Contract keys for one combat event (empty when the event has no sound).</summary>
        public static void Map(in CombatEvent e, Combatant src, Combatant tgt, List<SfxCue> outCues)
        {
            string text = e.text ?? "";
            switch (e.kind)
            {
                case CombatEventKind.Attack:
                    if (src == null) break;
                    if (src.side == Side.Party)
                    {
                        string swing = src.role switch
                        {
                            HeroRole.Tank => "sfx.weapon.swing.heavy", HeroRole.Melee => "sfx.weapon.swing.dagger",
                            HeroRole.Ranged => "sfx.bow.release", HeroRole.Caster => "sfx.spell.cast.frost", _ => "sfx.weapon.swing.sword",
                        };
                        outCues.Add(new SfxCue(swing, src.id, src.role == HeroRole.Caster ? PSpell : PWeapon));
                        if (tgt != null && e.amount > 0 && src.role != HeroRole.Caster)
                            outCues.Add(new SfxCue(src.role == HeroRole.Ranged ? "sfx.arrow.impact" : "sfx.weapon.impact.bone", tgt.id, PWeapon));
                    }
                    else
                    {
                        if (text.Contains("Kościana włócznia"))
                        {
                            outCues.Add(new SfxCue("sfx.boss.bone_spear", src.id, PBoss));
                            if (tgt != null) outCues.Add(new SfxCue("sfx.boss.bone_spear.hit", tgt.id, PBoss, SpearFlight));
                            break;
                        }
                        outCues.Add(new SfxCue(src.isBoss || src.isElite ? "sfx.weapon.swing.heavy" : "sfx.weapon.swing.claw", src.id, src.isBoss ? PBoss : PCreature));
                        if (tgt != null && e.amount > 0)
                            outCues.Add(new SfxCue(HitOnHero(tgt), tgt.id, PWeapon));
                    }
                    break;
                case CombatEventKind.MechanicHit:
                    if (tgt != null) outCues.Add(new SfxCue("sfx.weapon.impact.metal", tgt.id, PBoss));
                    break;
                case CombatEventKind.Cast:
                    if (src == null) break;
                    if (src.side == Side.Dungeon) outCues.Add(new SfxCue("sfx.spell.cast.shadow", src.id, PBoss));
                    else if (text.Contains("skupienia")) outCues.Add(new SfxCue("sfx.heal.focus", src.id, PSpell));
                    else if (src.role == HeroRole.Healer) outCues.Add(new SfxCue("sfx.heal.holy", src.id, PSpell));
                    else outCues.Add(new SfxCue("sfx.spell.cast.fire", src.id, PSpell));
                    break;
                case CombatEventKind.Telegraph:
                    // enemy casts (amount = cast time); informational lines (amount 0) are silent. Contract v1.1: the warning key;
                    // until Audio Factory batch 2 delivers it the director falls back to sfx.spell.cast.shadow (Fallback).
                    if (src != null && src.side == Side.Dungeon && e.amount > 0) outCues.Add(new SfxCue("sfx.telegraph.warn", src.id, PBoss));
                    break;
                case CombatEventKind.Heal:
                    if (tgt != null) outCues.Add(new SfxCue("sfx.heal.holy", tgt.id, PSpell));
                    break;
                case CombatEventKind.Interrupt:
                    if (text.Contains(" przerywa:") && tgt != null) outCues.Add(new SfxCue("sfx.spell.interrupt", tgt.id, PBoss));
                    break;
                case CombatEventKind.Defensive:
                    if (src != null && src.role == HeroRole.Healer && tgt != null) outCues.Add(new SfxCue("sfx.heal.ward", tgt.id, PSpell));
                    else if (src != null) outCues.Add(new SfxCue("sfx.shield.block", src.id, PSpell));
                    break;
                case CombatEventKind.Taunt:
                    if (src != null) outCues.Add(new SfxCue("sfx.tank.taunt", src.id, PSpell));
                    break;
                case CombatEventKind.Summon:
                    // CP038: the risen or summoned unit (target); the Lord's reinforcements have no source
                    if (tgt != null || src != null) outCues.Add(new SfxCue("sfx.summon.rise", (tgt ?? src).id, PCreature));
                    break;
                case CombatEventKind.Phase:
                    if (src != null) outCues.Add(new SfxCue("sfx.boss.phase", src.id, PBoss));
                    break;
                case CombatEventKind.Enrage:
                    if (src != null) outCues.Add(new SfxCue("sfx.boss.enrage", src.id, PBoss));
                    break;
                case CombatEventKind.Victory:
                    outCues.Add(new SfxCue("sfx.stinger.victory", -1, PBoss));
                    break;
                case CombatEventKind.Wipe:
                    outCues.Add(new SfxCue("sfx.stinger.wipe", -1, PBoss));
                    break;
                case CombatEventKind.Death:
                    if (tgt == null) break;
                    if (tgt.isBoss) outCues.Add(new SfxCue("sfx.death.boss", tgt.id, PBoss));
                    else if (tgt.side == Side.Dungeon) { outCues.Add(new SfxCue("sfx.creature.skeleton.pain", tgt.id, PCreature)); outCues.Add(new SfxCue("sfx.death.fall.light", tgt.id, PCreature)); }
                    else outCues.Add(new SfxCue(tgt.role == HeroRole.Tank ? "sfx.death.fall.heavy" : "sfx.death.fall.light", tgt.id, PSpell));
                    break;
            }
        }

        /// <summary>CP038: what an enemy hit on a hero sounds like - the tank's shield, plate on the melee, flesh on light armour.</summary>
        public static string HitOnHero(Combatant hero) => hero.role switch
        {
            HeroRole.Tank => "sfx.shield.block",
            HeroRole.Melee => "sfx.weapon.impact.metal",
            _ => "sfx.weapon.impact.flesh",
        };

        /// <summary>CP038: footstep key of an actor - heavy (boss, elite, the party's tank), bone (other undead), light (heroes).
        /// Dungeon units carry the default HeroRole (Tank), so the role only counts on the party side: until CP038 every
        /// skeleton walked with the boss's heavy steps.</summary>
        public static string FootFor(Combatant c) =>
            c.isBoss || c.isElite ? "sfx.foot.heavy.stone"
            : c.side == Side.Dungeon ? "sfx.foot.bone.stone"
            : c.role == HeroRole.Tank ? "sfx.foot.heavy.stone" : "sfx.foot.light.stone";

        /// <summary>Budget check at time <paramref name="now"/> for a cue of <paramref name="length"/> seconds; true = play it.</summary>
        public bool Admit(SfxCue c, float now, float length)
        {
            requested++; LastDelay = 0f;
            playing.RemoveAll(p => p.end <= now);
            if (lastPlay.TryGetValue((c.key, c.at), out var last) && now - last < GapFor(c.key)) { droppedGap++; return false; }
            if (mixV2 && coincident.TryGetValue(c.key, out var co) && now - co.t < CoincidenceWindow)
            {
                if (co.n >= CoincidenceMax) { droppedCoincident++; return false; }
                LastDelay = CoincidenceDelay * co.n;
            }
            int sameKey = 0; foreach (var p in playing) if (p.key == c.key) sameKey++;
            if (sameKey >= VoicesFor(c.key)) { droppedVoices++; return false; }
            if (playing.Count >= MaxVoices)
            {
                int low = -1; for (int i = 0; i < playing.Count; i++) if (playing[i].priority < c.priority && (low < 0 || playing[i].priority < playing[low].priority)) low = i;
                if (low < 0) { droppedVoices++; return false; }
                playing.RemoveAt(low);                                   // steal the lowest-priority voice
                stolen++;
            }
            playing.Add((c.key, now + LastDelay + length, c.priority));
            lastPlay[(c.key, c.at)] = now;
            if (mixV2)
            {
                coincident[c.key] = coincident.TryGetValue(c.key, out var k0) && now - k0.t < CoincidenceWindow ? (k0.t, k0.n + 1) : (now, 1);
                if (IsHeadline(c.key)) { var w = (now, now + Math.Min(length, DuckHoldMax), DuckHeadlineDb); ducks.Add(w); duckLog.Add(w); }
            }
            accepted++;
            return true;
        }

        public int Playing(float now) { playing.RemoveAll(p => p.end <= now); return playing.Count; }
    }
}
