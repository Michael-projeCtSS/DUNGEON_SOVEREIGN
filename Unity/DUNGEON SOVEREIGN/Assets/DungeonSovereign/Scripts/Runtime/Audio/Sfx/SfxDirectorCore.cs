using System.Collections.Generic;
using DungeonSovereign.Combat;

namespace DungeonSovereign.Audio.Sfx
{
    /// <summary>One sound to play: contract key, the combatant it sounds at, priority (higher wins when voices run out).</summary>
    public readonly struct SfxCue
    {
        public readonly string key; public readonly int at; public readonly int priority;
        public SfxCue(string key, int at, int priority) { this.key = key; this.at = at; this.priority = priority; }
        public override string ToString() => $"{key}@{at}";
    }

    /// <summary>
    /// AUD-07 (U09 CP032): pure logic of the combat SFX director - maps real <see cref="CombatEvent"/>s to contract keys
    /// (docs/production/contracts/AUDIO_EVENTS_CONTRACT.md v1.1) and enforces the playback budget: voices per key,
    /// 32 voices in total, minimum retrigger gap per key and source, priority on overflow. No Unity objects: tested in
    /// EditMode; <see cref="SfxDirector"/> plays the accepted cues.
    /// </summary>
    public sealed class SfxDirectorCore
    {
        public const int MaxVoices = 32;
        public const int PBoss = 5, PSpell = 4, PWeapon = 3, PCreature = 2, PFoot = 1;

        public static int VoicesFor(string key) =>
            key.StartsWith("sfx.foot.") ? 10 : key.StartsWith("sfx.weapon.swing") ? 6 : key.StartsWith("sfx.weapon.impact") || key == "sfx.shield.block" ? 8
            : key.StartsWith("sfx.spell.") || key.StartsWith("sfx.heal.") ? 6 : 3;

        /// <summary>Minimum seconds between two plays of the same key from the same combatant.</summary>
        public static float GapFor(string key) => key == "sfx.heal.holy" ? 0.8f : key.StartsWith("sfx.foot.") ? 0.12f : 0.06f;

        readonly Dictionary<(string, int), float> lastPlay = new();
        readonly List<(string key, float end, int priority)> playing = new();
        public int accepted, droppedGap, droppedVoices;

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
                        if (tgt != null && e.amount > 0 && src.role != HeroRole.Caster) outCues.Add(new SfxCue("sfx.weapon.impact.bone", tgt.id, PWeapon));
                    }
                    else
                    {
                        if (text.Contains("Kościana włócznia"))
                        {
                            outCues.Add(new SfxCue("sfx.boss.bone_spear", src.id, PBoss));
                            if (tgt != null) outCues.Add(new SfxCue("sfx.boss.bone_spear.hit", tgt.id, PBoss));
                            break;
                        }
                        outCues.Add(new SfxCue(src.isBoss || src.isElite ? "sfx.weapon.swing.heavy" : "sfx.weapon.swing.claw", src.id, src.isBoss ? PBoss : PCreature));
                        if (tgt != null && e.amount > 0)
                            outCues.Add(new SfxCue(tgt.role == HeroRole.Tank ? "sfx.shield.block" : "sfx.weapon.impact.metal", tgt.id, PWeapon));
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
                    // enemy casts (amount = cast time); informational lines (amount 0) are silent
                    if (src != null && src.side == Side.Dungeon && e.amount > 0) outCues.Add(new SfxCue("sfx.spell.cast.shadow", src.id, PBoss));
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
                    if (src != null) outCues.Add(new SfxCue("sfx.creature.skeleton.aggro", src.id, PCreature));
                    break;
                case CombatEventKind.Death:
                    if (tgt == null) break;
                    if (tgt.isBoss) outCues.Add(new SfxCue("sfx.death.boss", tgt.id, PBoss));
                    else if (tgt.side == Side.Dungeon) { outCues.Add(new SfxCue("sfx.creature.skeleton.pain", tgt.id, PCreature)); outCues.Add(new SfxCue("sfx.death.fall.light", tgt.id, PCreature)); }
                    else outCues.Add(new SfxCue(tgt.role == HeroRole.Tank ? "sfx.death.fall.heavy" : "sfx.death.fall.light", tgt.id, PSpell));
                    break;
            }
        }

        /// <summary>Budget check at time <paramref name="now"/> for a cue of <paramref name="length"/> seconds; true = play it.</summary>
        public bool Admit(SfxCue c, float now, float length)
        {
            playing.RemoveAll(p => p.end <= now);
            if (lastPlay.TryGetValue((c.key, c.at), out var last) && now - last < GapFor(c.key)) { droppedGap++; return false; }
            int sameKey = 0; foreach (var p in playing) if (p.key == c.key) sameKey++;
            if (sameKey >= VoicesFor(c.key)) { droppedVoices++; return false; }
            if (playing.Count >= MaxVoices)
            {
                int low = -1; for (int i = 0; i < playing.Count; i++) if (playing[i].priority < c.priority && (low < 0 || playing[i].priority < playing[low].priority)) low = i;
                if (low < 0) { droppedVoices++; return false; }
                playing.RemoveAt(low);                                   // steal the lowest-priority voice
            }
            playing.Add((c.key, now + length, c.priority));
            lastPlay[(c.key, c.at)] = now;
            accepted++;
            return true;
        }

        public int Playing(float now) { playing.RemoveAll(p => p.end <= now); return playing.Count; }
    }
}
