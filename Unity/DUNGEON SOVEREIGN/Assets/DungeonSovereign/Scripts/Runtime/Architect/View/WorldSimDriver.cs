using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DungeonSovereign.Combat;
using UnityEngine;

namespace DungeonSovereign.Architect.View
{
    /// <summary>
    /// CP028: the living hero world (<see cref="HeroWorld"/>) running off-screen while the player watches one expedition:
    /// a world day every <see cref="secondsPerDay"/> real seconds, computed on a worker thread (the world is pure C#:
    /// deterministic random, combat on the simplified level) so the frame never waits for it. After each day the HUD gets
    /// an immutable <see cref="Snapshot"/> – never the live lists, which the worker mutates.
    /// </summary>
    public sealed class WorldSimDriver : MonoBehaviour
    {
        public ArchitectCatalog catalog;
        public string playerPlan = "balanced";
        public int population = 120;
        public ulong seed = 28;
        [Tooltip("Real seconds per world day (0 = paused).")]
        public float secondsPerDay = 20f;

        public sealed class Snapshot
        {
            public int day, heroes, online, guildCount;
            public string affix, planName;
            public DomainRow player;
            public DomainRow[] domains = Array.Empty<DomainRow>();
            public GuildRow[] guilds = Array.Empty<GuildRow>();
            public RecordRow[] recent = Array.Empty<RecordRow>();
            public string[] feed = Array.Empty<string>();
            public (int day, int delta, string why)[] ledger = Array.Empty<(int, int, string)>();
            public int[] visitsByDay = Array.Empty<int>();
            public (string label, int count)[] classes = Array.Empty<(string, int)>();
            public float avgGear, avgLevel;
        }
        public sealed class DomainRow { public string lord, dungeon, unlocked; public int souls, income, upkeep, lootPaid, visits, clears, deaths, maxKey, today; public float rep; public bool player; }
        public sealed class GuildRow { public string name, faction; public int members, expeditions, clears; }
        public sealed class RecordRow { public int day; public string domain, guild, diff, party, result; public bool cleared; public int deaths, upgrades; }

        public Snapshot Latest { get; private set; }
        public bool Busy => job != null && !job.IsCompleted;
        public string Error { get; private set; }
        HeroWorld world;
        Task<Snapshot> job;
        float next;

        void Start()
        {
            if (!catalog) { var r = FindAnyObjectByType<PartyRunner>(); if (r) catalog = r.catalog; }
            if (!catalog) { enabled = false; return; }
            var plan = LordPlan.Preset(playerPlan);
            job = Task.Run(() => { world = HeroWorld.Standard(catalog, plan, population, seed); return Snap(world); });
            next = Time.unscaledTime + secondsPerDay;
        }

        void Update()
        {
            if (job != null && job.IsCompleted)
            {
                if (job.IsFaulted) { Error = job.Exception?.GetBaseException().Message; Debug.LogWarning($"WorldSimDriver: {Error}"); }
                else Latest = job.Result;
                job = null;
            }
            if (job == null && world != null && secondsPerDay > 0 && Time.unscaledTime >= next)
            {
                next = Time.unscaledTime + secondsPerDay;
                var w = world;
                job = Task.Run(() => { w.Day(); return Snap(w); });
            }
        }

        /// <summary>Advance one day now (HUD button); ignored while a day is being computed.</summary>
        public void Advance() { if (!Busy) next = 0; }

        static Snapshot Snap(HeroWorld w)
        {
            var names = w.domains.ToDictionary(d => d.id, d => d.dungeon);
            var s = new Snapshot
            {
                day = w.day, heroes = w.heroes.Count, online = w.heroes.Count(h => h.restUntil <= w.day), guildCount = w.guilds.Count,
                affix = DifficultyRules.AffixName(w.affix), planName = w.Player?.plan?.name,
                domains = w.domains.Select(Row).ToArray(),
                guilds = w.guilds.OrderByDescending(g => g.clears).ThenByDescending(g => g.expeditions)
                         .Select(g => new GuildRow { name = g.name, faction = g.faction, members = g.members.Count, expeditions = g.expeditions, clears = g.clears }).ToArray(),
                recent = w.records.Skip(Math.Max(0, w.records.Count - 12)).Reverse().Select(r => new RecordRow
                {
                    day = r.day, domain = names.TryGetValue(r.domain ?? "", out var dn) ? dn : r.domain, guild = r.guild, cleared = r.cleared, deaths = r.deaths, upgrades = r.upgrades,
                    diff = r.key > 0 ? $"M+{r.key}" : r.difficulty.ToString(),
                    party = r.party != null ? string.Join(", ", r.party) : "",
                    result = r.cleared ? (r.key > 0 ? (r.timed ? "w czasie" : "po czasie") : "pokonany") : $"porażka · {r.stoppedAt}",
                }).ToArray(),
                feed = w.feed.Skip(Math.Max(0, w.feed.Count - 14)).ToArray(),
                avgGear = w.heroes.Count > 0 ? w.heroes.Average(h => h.GearLevel) : 0,
                avgLevel = w.heroes.Count > 0 ? (float)w.heroes.Average(h => h.c.level) : 0,
                classes = w.heroes.GroupBy(h => h.P.ClassName ?? "?").Select(g => (g.Key, g.Count())).OrderByDescending(x => x.Item2).ToArray(),
            };
            s.player = s.domains.FirstOrDefault(d => d.player);
            var p = w.Player;
            if (p != null)
            {
                s.ledger = p.eco.ledger.Skip(Math.Max(0, p.eco.ledger.Count - 8)).Reverse().ToArray();
                s.visitsByDay = p.dailyVisits.Skip(Math.Max(0, p.dailyVisits.Count - 14)).ToArray();
            }
            return s;
        }

        static DomainRow Row(LordDomain d) => new()
        {
            lord = d.lord, dungeon = d.dungeon, player = d.player, souls = d.eco.souls, rep = d.eco.reputation, income = d.eco.income,
            upkeep = d.eco.upkeepPaid, lootPaid = d.eco.lootPaid, visits = d.totalVisits, clears = d.clears.Sum(), deaths = d.heroDeaths,
            maxKey = d.maxKey, today = d.visitsToday,
            unlocked = d.maxKey > 0 ? $"Mythic+ {d.maxKey}" : d.unlocked.ToString(),
        };
    }
}
