using System;
using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Characters;

namespace DungeonSovereign.Combat
{
    /// <summary>A persistent simulated player of the living world (wraps the combatant that fights and keeps its state).</summary>
    public sealed class WorldHero
    {
        public Combatant c;
        public HeroProfile P => c.profile;
        public string Id => c.profile.id;
        public string Name => c.profile.name;
        public string gender, skillTier;
        /// <summary>Chance to be online on a given day.</summary>
        public float availability;
        public int restUntil, lastDay = -1, failStreak;
        /// <summary>Other hero id → -1 (rival) .. 1 (close friend).</summary>
        public readonly Dictionary<string, float> relations = new();
        /// <summary>Domain id → own experience of that dungeon, -1 .. 1.</summary>
        public readonly Dictionary<string, float> opinion = new();
        /// <summary>"domain|difficulty" cleared this week (weekly lockout).</summary>
        public readonly HashSet<string> lockouts = new();
        public readonly List<int> history = new();
        public int bestKey;
        public float GearLevel => (float)c.gear.Values.Average();
        /// <summary>What the hero compares with a difficulty's recommended item level (gear plus levels above 10).</summary>
        public float Readiness => GearLevel + (c.level - 10) * 0.5f;
        public float Rel(string id) => relations.TryGetValue(id, out var v) ? v : 0f;
        public void AddRel(string id, float d) => relations[id] = Math.Clamp(Rel(id) + d, -1f, 1f);
        public string Goal()
        {
            var missing = P.bis.Where(kv => !(P.equipped.TryGetValue(kv.Key, out var e) && LootCatalog.BaseId(e) == kv.Value)).Select(kv => kv.Key).ToList();
            return missing.Count == 0 ? "komplet BiS – klucze Mythic+" : $"BiS: brakuje {missing.Count} (np. {LootCatalog.Item(P.bis[missing[0]])?.name})";
        }
    }

    public sealed class Guild
    {
        public string id, name, faction;
        /// <summary>0 casual .. 1 progress-driven (how often it organises its own runs and how hard it aims).</summary>
        public float ambition;
        public readonly List<string> members = new();
        public int expeditions, clears;
    }

    /// <summary>The souls and reputation of a dungeon lord, with a readable ledger (UI and reports read it).</summary>
    public sealed class LordEconomy
    {
        public int souls = 300;
        public float reputation = 30f;
        public int income, upkeepPaid, lootPaid;
        public readonly List<(int day, int delta, string why)> ledger = new();
        public void Add(int day, int delta, string why) { souls += delta; if (delta != 0) ledger.Add((day, delta, why)); if (ledger.Count > 400) ledger.RemoveAt(0); }
    }

    /// <summary>A dungeon of a Crypt Lord that heroes can visit (the player's or a rival's).</summary>
    public sealed class LordDomain
    {
        public string id, lord, dungeon;
        public bool player;
        public LordPlan plan;
        public DungeonLayout layout;
        public readonly LordEconomy eco = new();
        public Difficulty unlocked = Difficulty.Normal;
        public int maxKey;
        public readonly int[] visits = new int[3], clears = new int[3];
        public int visitsToday, totalVisits, heroDeaths;
        public readonly List<int> dailyVisits = new();
        public string[] BossKeys => layout.bosses.Select(b => b.bossId).Distinct().ToArray();
        public float ClearRate(Difficulty d) => (clears[(int)d] + 1f) / (visits[(int)d] + 2f);

        /// <summary>D-010 HYBRID gates: Heroic and Mythic unlock through proven clears plus reputation; Mythic+ after Mythic.</summary>
        public string CheckUnlocks()
        {
            var u = Unlock();
            if (u != null && layout != null)
            {
                // the layout's own difficulty offers (Architect data, saved with the dungeon) follow the gates
                var prof = (DungeonSovereign.Architect.DifficultyProfile)(int)unlocked;
                var off = layout.difficulties.Find(o => o.profile == prof);
                if (off == null) layout.difficulties.Add(off = new DifficultyOffer { profile = prof });
                off.unlocked = off.offered = true;
            }
            return u;
        }

        string Unlock()
        {
            if (unlocked == Difficulty.Normal && clears[0] >= 8 && eco.reputation >= 45) { unlocked = Difficulty.Heroic; return "Heroic"; }
            if (unlocked == Difficulty.Heroic && clears[1] >= 8 && eco.reputation >= 60) { unlocked = Difficulty.Mythic; return "Mythic"; }
            if (unlocked == Difficulty.Mythic && maxKey == 0 && clears[2] >= 5) { maxKey = 2; return "Mythic+ (klucze 1–2)"; }
            return null;
        }
    }

    public sealed class ExpeditionRecord
    {
        public int id, day;
        public string domain, guild, why, trail, stoppedAt, affix;
        public Difficulty difficulty;
        public int key, deaths, wipes, drops, upgrades, bis, souls, bossesKilled;
        public float reputation, time, gearBefore, chance;
        public bool cleared, timed;
        public string[] party;
        public readonly List<string> lootLines = new();
    }

    /// <summary>
    /// CP028: the living MMORPG world around the lord's dungeon (GDD: Simulated MMO population). Deterministic for a seed.
    /// Every day heroes come online by their availability; guilds organise their own runs, the rest queue as in a
    /// dungeon finder (1 tank, 1 healer, 3 DPS, same faction, similar gear, friends pulled in, rivals refused). Each
    /// party judges every dungeon it may enter: loot its members can use (upgrades, BiS, the lord's featured class),
    /// its chance (gear against the recommended level, known mechanics, skill, rumours of other parties' results),
    /// prestige, reputation and its own memories – then runs it on the simplified combat level. Results feed back:
    /// experience, gear, encounter knowledge (shared imperfectly inside guilds), relations, weekly lockouts, rest after
    /// a failure, the lords' souls and reputation, difficulty unlocks. The world runs whether or not it is observed.
    /// </summary>
    public sealed class HeroWorld
    {
        public static readonly string[] Factions = { "Związek Wolnych Królestw", "Zjednoczone Plemiona" };
        static readonly string[][] Races = { new[] { "Człowiek", "Krasnolud", "Elf" }, new[] { "Ork", "Troll", "Goblin" } };
        static readonly string[][] NameA =
        {
            new[] { "Al", "Bor", "Ced", "Dar", "El", "Fen", "Gal", "Hal", "Iv", "Jor", "Kel", "Lor", "Mar", "Ned", "Os", "Per", "Ros", "Syl", "Tam", "Ul", "Wen", "Ar", "Bri", "Cor" },
            new[] { "Gro", "Kra", "Mug", "Zul", "Tak", "Rok", "Vor", "Sha", "Gul", "Dra", "Nak", "Ur", "Zan", "Kol", "Ruk", "Tha", "Gar", "Jag", "Mok", "Sez" },
        };
        static readonly string[][] NameB =
        {
            new[] { "an", "in", "da", "wen", "ric", "mir", "ra", "ian", "dor", "ia", "eth", "a", "is", "ok", "ena", "ard" },
            new[] { "gash", "rok", "za", "tha", "mar", "nok", "ga", "jin", "ka", "rash", "uk", "ra", "zug", "ta" },
        };
        static readonly (string name, int faction)[] GuildNames =
        {
            ("Młoty Północy", 0), ("Srebrny Liść", 0), ("Zakon Świtu", 0), ("Kompania Szarego Kruka", 0),
            ("Krwawy Kieł", 1), ("Synowie Burzy", 1), ("Popielne Ostrze", 1), ("Bractwo Totemu", 1),
        };
        static readonly (string tier, float share, float lo, float hi)[] SkillTiers = { ("Nowicjusz", 0.3f, 0.3f, 0.52f), ("Regularny", 0.5f, 0.5f, 0.7f), ("Weteran", 0.2f, 0.68f, 0.9f) };

        public readonly List<WorldHero> heroes = new();
        public readonly Dictionary<string, WorldHero> byId = new();
        public readonly List<Guild> guilds = new();
        public readonly List<LordDomain> domains = new();
        public readonly List<ExpeditionRecord> records = new();
        public readonly List<string> feed = new();
        public int day;
        public int maxPartiesPerDay = 14;
        public string affix = DifficultyRules.Affixes[0];
        readonly ArchitectCatalog cat;
        DeterministicRandom rng;
        readonly ulong seed;

        public HeroWorld(ArchitectCatalog catalog, ulong seed) { cat = catalog; this.seed = seed; rng = new DeterministicRandom(seed * 104729 + 17); }

        public LordDomain Player => domains.FirstOrDefault(d => d.player);

        // ------------------------------------------------------------------ creation
        /// <summary>A representative test population: both factions, all nine classes (tanks and healers scarcer, as in an
        /// MMO), three player-skill tiers, guilds, friendships. Veterans start with some crypt gear.</summary>
        public void Populate(int count)
        {
            var names = new HashSet<string>();
            for (int g = 0; g < GuildNames.Length; g++)
                guilds.Add(new Guild { id = $"g{g}", name = GuildNames[g].name, faction = Factions[GuildNames[g].faction], ambition = 0.3f + 0.6f * rng.Value() });
            for (int i = 0; i < count; i++)
            {
                int f = i % 2;
                string name;
                do name = NameA[f][rng.Range(NameA[f].Length)] + NameB[f][rng.Range(NameB[f].Length)]; while (!names.Add(name));
                float roll = rng.Value();
                var role = roll < 0.15f ? HeroRole.Tank : roll < 0.35f ? HeroRole.Healer : (HeroRole)(2 + rng.Range(3));
                var specs = HeroClasses.ForRole(role).ToList();
                var spec = specs[rng.Range(specs.Count)];
                float t = rng.Value(); var tier = SkillTiers[0];
                foreach (var st in SkillTiers) { if (t < st.share) { tier = st; break; } t -= st.share; }
                float skill = tier.lo + (tier.hi - tier.lo) * rng.Value(), reaction = Math.Clamp(skill + (rng.Value() - 0.5f) * 0.2f, 0.25f, 0.95f);
                var race = Races[f][rng.Range(3)];
                var c = PartyExpedition.MakeHero((name, race, spec.id, null, "", reaction, skill, 0.2f + 0.7f * rng.Value()), seed * 1000 + (ulong)i);
                c.name = $"{name} ({spec.className})";
                var p = c.profile;
                p.id = $"h{i:000}"; p.faction = Factions[f];
                p.patience = 0.3f + 0.6f * rng.Value(); p.risk = 0.2f + 0.7f * rng.Value();
                p.motivation = p.risk > 0.7f ? "Sława i trudne wyzwania" : p.greed > 0.7f ? "Łup – każdy przedmiot ma znaczenie" : p.patience > 0.7f ? "Postęp z gildią, krok po kroku" : "Komplet BiS na swoją specjalizację";
                var h = new WorldHero { c = c, gender = rng.Value() < 0.5f ? "K" : "M", skillTier = tier.tier, availability = 0.35f + 0.45f * rng.Value() };
                if (tier.tier == "Weteran")
                    foreach (var it in LootCatalog.Items.Where(x => x.tier == 0 && LootCatalog.Usable(spec, x)).OrderBy(_ => rng.Value()).Take(2 + rng.Range(3)).ToList())
                        if (!p.equipped.ContainsKey(it.slot)) LootRules.Equip(c, it);
                if (rng.Value() < 0.62f)
                {
                    var gs = guilds.Where(g => g.faction == p.faction).ToList();
                    var gd = gs[rng.Range(gs.Count)];
                    gd.members.Add(p.id); p.guild = gd.name;
                }
                else p.guild = "bez gildii";
                heroes.Add(h); byId[p.id] = h;
            }
            // friendships inside guilds, a few grudges
            foreach (var g in guilds)
                for (int i = 0; i < g.members.Count; i++)
                    for (int j = i + 1; j < g.members.Count; j++)
                        if (rng.Value() < 0.25f) { byId[g.members[i]].AddRel(g.members[j], 0.4f); byId[g.members[j]].AddRel(g.members[i], 0.4f); }
            for (int k = 0; k < count / 10; k++)
            {
                var a = heroes[rng.Range(heroes.Count)]; var b = heroes[rng.Range(heroes.Count)];
                if (a != b) { a.AddRel(b.Id, -0.6f); b.AddRel(a.Id, -0.6f); }
            }
            foreach (var h in heroes) h.P.friends.AddRange(h.relations.Where(kv => kv.Value > 0.3f).Select(kv => byId[kv.Key].Name));
        }

        public LordDomain AddDomain(string id, string lord, string dungeon, bool player, LordPlan plan, DungeonLayout layout, Difficulty unlocked = Difficulty.Normal, float reputation = 30f)
        {
            var d = new LordDomain { id = id, lord = lord, dungeon = dungeon, player = player, plan = plan, layout = layout, unlocked = unlocked };
            d.eco.reputation = reputation;
            domains.Add(d);
            return d;
        }

        // ------------------------------------------------------------------ one day
        public void Day()
        {
            day++;
            if (day % 7 == 1)
            {
                foreach (var h in heroes) h.lockouts.Clear();
                affix = DifficultyRules.Affixes[(day / 7) % DifficultyRules.Affixes.Length];
                if (day > 1) Feed($"Nowy tydzień: blokady zresetowane, modyfikator Mythic+: {DifficultyRules.AffixName(affix)}");
            }
            foreach (var d in domains)
            {
                int up = 8 + d.plan.Upkeep;
                d.eco.Add(day, -up, "utrzymanie lochu"); d.eco.upkeepPaid += up;
                d.visitsToday = 0;
            }
            var online = heroes.Where(h => h.restUntil <= day && rng.Value() < h.availability).OrderBy(h => h.Id, StringComparer.Ordinal).ToList();
            var used = new HashSet<string>();
            var parties = new List<(List<WorldHero> party, Guild guild)>();
            // guild runs first: ambitious guilds organise their own groups
            foreach (var g in guilds.OrderByDescending(g => g.ambition))
            {
                if (rng.Value() > g.ambition * 0.7f) continue;
                var mem = online.Where(h => !used.Contains(h.Id) && g.members.Contains(h.Id)).ToList();
                var party = Form(mem);
                if (party != null) { foreach (var h in party) used.Add(h.Id); parties.Add((party, g)); }
            }
            // dungeon finder: everyone else, per faction, by similar gear
            foreach (var f in Factions)
            {
                var queue = online.Where(h => !used.Contains(h.Id) && h.P.faction == f).OrderByDescending(h => h.Readiness).ToList();
                while (parties.Count < maxPartiesPerDay)
                {
                    var party = Form(queue.Where(h => !used.Contains(h.Id)).ToList());
                    if (party == null) break;
                    foreach (var h in party) used.Add(h.Id);
                    parties.Add((party, null));
                }
            }
            foreach (var (party, guild) in parties.Take(maxPartiesPerDay)) Venture(party, guild);
            foreach (var d in domains)
            {
                d.dailyVisits.Add(d.visitsToday);
                var u = d.CheckUnlocks();
                if (u != null) Feed($"{d.dungeon}: odblokowano poziom {u} (reputacja {d.eco.reputation:0})");
            }
        }

        /// <summary>Queue matching: the most ready tank, then a healer and three DPS close in gear; friends first, rivals never.</summary>
        List<WorldHero> Form(List<WorldHero> pool)
        {
            var tank = pool.FirstOrDefault(h => h.c.role == HeroRole.Tank);
            if (tank == null) return null;
            var party = new List<WorldHero> { tank };
            float Fit(WorldHero h) => party.Sum(m => m.Rel(h.Id) + h.Rel(m.Id)) * 3f - Math.Abs(h.Readiness - tank.Readiness);
            bool Ok(WorldHero h) => !party.Contains(h) && party.All(m => m.Rel(h.Id) > -0.4f && h.Rel(m.Id) > -0.4f);
            var healer = pool.Where(h => h.c.role == HeroRole.Healer && Ok(h)).OrderByDescending(Fit).FirstOrDefault();
            if (healer == null) return null;
            party.Add(healer);
            for (int i = 0; i < 3; i++)
            {
                var dps = pool.Where(h => h.c.role is HeroRole.Melee or HeroRole.Ranged or HeroRole.Caster && Ok(h)).OrderByDescending(Fit).FirstOrDefault();
                if (dps == null) return null;
                party.Add(dps);
            }
            return party;
        }

        // ------------------------------------------------------------------ choosing a dungeon
        public sealed class Option { public LordDomain d; public Difficulty diff; public int key; public float chance, loot, utility; public string why; }

        /// <summary>What a party thinks of every dungeon and difficulty it may enter (the lord's offer seen through its goals).</summary>
        public List<Option> Options(IList<WorldHero> party)
        {
            var list = new List<Option>();
            foreach (var d in domains)
                for (var diff = Difficulty.Normal; diff <= d.unlocked; diff++)
                {
                    if (party.Any(h => h.lockouts.Contains($"{d.id}|{diff}"))) continue;
                    int maxKey = diff == Difficulty.Mythic ? d.maxKey : 0;
                    for (int key = 0; key <= maxKey; key++)
                    {
                        if (key > 0 && party.Max(h => h.bestKey) + 1 < key) continue;
                        list.Add(Judge(party, d, diff, key));
                    }
                }
            return list;
        }

        public Option Judge(IList<WorldHero> party, LordDomain d, Difficulty diff, int key)
        {
            var prof = DifficultyRules.Of(diff, key, affix);
            float ready = party.Average(h => h.Readiness), skill = party.Average(h => h.c.skill);
            float know = party.Average(h => d.BossKeys.Select(k => h.c.knowledge.TryGetValue(k, out var v) ? v : 0f).DefaultIfEmpty(0).Average());
            float x = (ready - prof.recommendedIlvl) / 2.5f + 1.6f * know + 5f * (skill - 0.6f);
            float own = 1f / (1f + (float)Math.Exp(-x));
            float chance = 0.6f * own + 0.4f * d.ClearRate(diff);
            // loot: the best upgrade each member could get from this table, weighted by greed; BiS counts more
            var pool = LootCatalog.Items.Where(i => i.tier <= 2).ToList();
            float loot = 0;
            foreach (var h in party)
            {
                float best = 0;
                foreach (var it in pool)
                {
                    if (!LootCatalog.Usable(h.P.spec, it)) continue;
                    var up = LootCatalog.Upgraded(it, prof.lootBonus, prof.tag);
                    float gain = LootCatalog.Score(h.P.spec, up) - LootCatalog.Equipped(h.P, it.slot);
                    if (gain <= 0) continue;
                    if (h.P.bis.TryGetValue(it.slot, out var b) && b == it.id) gain *= 1.5f;
                    if (d.plan.featuredClass == h.P.spec.classId) gain *= 1.4f;
                    best = Math.Max(best, gain);
                }
                loot += best * (0.6f + 0.6f * h.P.greed);
            }
            loot = loot / party.Count * d.plan.lootGenerosity;
            float risk = party.Average(h => h.P.risk), opinion = party.Average(h => h.opinion.TryGetValue(d.id, out var o) ? o : 0f);
            float u = loot * (float)Math.Pow(chance, 1.6f - risk) + prof.prestige * risk * 2.5f + (d.eco.reputation - 30f) * 0.12f + opinion * 6f;
            if (chance < 0.15f) u -= 20f;                                          // nobody signs up for a hopeless run
            string why = $"szansa {chance:P0}, łup +{loot:0}, prestiż {prof.prestige}, reputacja {d.eco.reputation:0}";
            return new Option { d = d, diff = diff, key = key, chance = chance, loot = loot, utility = u, why = why };
        }

        // ------------------------------------------------------------------ an expedition and its consequences
        void Venture(List<WorldHero> party, Guild guild)
        {
            var opts = Options(party);
            if (opts.Count == 0) return;
            var pick = opts.OrderByDescending(o => o.utility + rng.Value() * 2f).First();
            if (pick.utility < 1f)
            {
                Feed($"Drużyna {party[0].Name} rozchodzi się – żaden loch nie jest wart wyprawy ({pick.d.dungeon}: {pick.why})");
                return;
            }
            var d = pick.d;
            var plan = d.plan.Clone(); plan.difficulty = pick.diff; plan.keyLevel = pick.key; plan.affix = pick.key > 0 ? affix : null;
            var ex = new PartyExpedition(cat, party.Select(h => h.c), seed * 7 + (ulong)(records.Count * 977 + day), plan)
            {
                xpScale = 0.3f, levelCap = 20, dropScale = 0.6f,
                maxAttempts = Math.Clamp((int)Math.Round(1.5f + 2.5f * party.Average(h => h.P.patience)), 1, 4),
            };
            float gearBefore = party.Average(h => h.GearLevel);
            var res = ExpeditionRunner.Run(ex, d.layout, keyTimer: pick.key > 0 ? 1500f : 0f);
            var rep = LordReport.From(ex, res.cleared, res.time, res.bossesKilled, d.BossKeys.Length);

            var rec = new ExpeditionRecord
            {
                id = records.Count, day = day, domain = d.id, guild = guild?.name, difficulty = pick.diff, key = pick.key, affix = plan.affix, why = pick.why, chance = pick.chance,
                trail = res.trail, stoppedAt = res.stoppedAt, cleared = res.cleared, timed = res.timed, deaths = ex.heroDeaths, wipes = ex.wipes,
                drops = ex.loot.Count, upgrades = rep.upgrades, bis = rep.bisDrops, souls = rep.soulsGained, reputation = rep.reputation, time = res.time,
                gearBefore = gearBefore, bossesKilled = res.bossesKilled, party = party.Select(h => h.Name).ToArray(),
            };
            rec.lootLines.AddRange(ex.loot.Where(l => l.equipped).Select(l => $"{l.hero.Split(' ')[0]}: {l.item} [{l.itemLevel}]{(l.bis ? " BiS" : "")}"));
            records.Add(rec);

            // the lord's books
            d.visits[(int)pick.diff]++; d.totalVisits++; d.visitsToday++; d.heroDeaths += ex.heroDeaths;
            if (res.cleared) d.clears[(int)pick.diff]++;
            d.eco.Add(day, rep.essence, "esencja odwiedzających"); d.eco.income += rep.essence;
            d.eco.Add(day, ex.heroDeaths * 3 + ex.wipes * 4, "dusze poległych");
            d.eco.Add(day, -ex.lootSouls, "wybity łup"); d.eco.lootPaid += ex.lootSouls;
            // reputation = what recent visitors say: a moving average of their satisfaction (-1 hopeless/slaughter .. 1 earned win with loot)
            float sat = Math.Clamp(rep.reputation / 10f, -1f, 1f);
            d.eco.reputation = Math.Clamp(d.eco.reputation * 0.9f + (50f + 50f * sat) * 0.1f, 0f, 100f);

            // the heroes' world
            string diffName = pick.diff + (pick.key > 0 ? $" +{pick.key}" : "");
            foreach (var h in party)
            {
                h.history.Add(rec.id); h.lastDay = day; h.P.expeditions++;
                h.restUntil = day + (res.cleared ? 1 : 2);
                // demand decay: a run with nothing to gain and no challenge bores; a hopeless one discourages
                float o = res.cleared ? (rec.wipes == 0 && rec.upgrades == 0 ? -0.05f : 0.1f + 0.05f * rec.upgrades) : (rec.wipes >= ex.maxAttempts ? -0.3f : -0.1f);
                h.opinion[d.id] = Math.Clamp((h.opinion.TryGetValue(d.id, out var ov) ? ov : 0f) + o, -1f, 1f);
                if (res.cleared) { h.lockouts.Add($"{d.id}|{pick.diff}"); h.failStreak = 0; if (pick.key > 0 && res.timed) h.bestKey = Math.Max(h.bestKey, pick.key); }
                else h.failStreak++;
                foreach (var m in party) if (m != h) h.AddRel(m.Id, res.cleared ? 0.06f : -0.02f);
            }
            // loot disputes: a greedy winner against someone who also needed it
            foreach (var l in ex.loot.Where(l => l.equipped && l.rolls != null && l.rolls.Contains(',')))
            {
                var winner = party.FirstOrDefault(h => h.c.name == l.hero);
                if (winner == null || winner.P.greed < 0.7f) continue;
                foreach (var m in party) if (m != winner && l.rolls.Contains(m.Name)) { m.AddRel(winner.Id, -0.12f); }
                Feed($"Spór o łup: {winner.Name} zabiera {l.item} mimo potrzeb innych");
            }
            // guilds share what they learnt, imperfectly
            if (guild != null)
            {
                guild.expeditions++; if (res.cleared) guild.clears++;
                foreach (var k in d.BossKeys)
                {
                    float best = party.Max(h => h.c.knowledge.TryGetValue(k, out var v) ? v : 0f);
                    foreach (var id in guild.members)
                    {
                        var m = byId[id]; if (party.Contains(m)) continue;
                        float own = m.c.knowledge.TryGetValue(k, out var v) ? v : 0f;
                        if (best * 0.5f > own) m.c.knowledge[k] = best * 0.5f;
                    }
                }
            }
            string who = guild != null ? $"Gildia {guild.name}" : $"Drużyna z kolejki ({party[0].P.faction})";
            Feed($"Dzień {day}: {who} → {d.dungeon} [{diffName}] – " + (res.cleared ? $"ukończono ({rec.wipes} porażek, {rec.upgrades} ulepszeń)" : $"wycofanie przy „{res.stoppedAt}” po {rec.wipes} porażkach"));
        }

        void Feed(string s) { feed.Add(s); if (feed.Count > 600) feed.RemoveAt(0); }

        // ------------------------------------------------------------------ the standard test world
        /// <summary>The player's necropolis and two rival Crypt Lords with different philosophies, all on the slice layout
        /// (separate layouts per rival are a later step), plus a population of the given size.</summary>
        public static HeroWorld Standard(ArchitectCatalog cat, LordPlan playerPlan, int population = 120, ulong seed = 28)
        {
            var w = new HeroWorld(cat, seed);
            w.Populate(population);
            w.AddDomain("player", "Ty – Władca Krypty", "Nekropolia Wiecznej Śmierci", true, playerPlan, ArchitectDemoLayouts.VerticalSlice(cat));
            var r1 = LordPlan.Preset("generous"); r1.name = "Hojna, łatwa"; r1.featuredClass = "priest";
            w.AddDomain("frost", "Ysolde, Wiedźma Szronu", "Mroźna Cytadela", false, r1, ArchitectDemoLayouts.VerticalSlice(cat), Difficulty.Normal, 35f);
            var r2 = LordPlan.Preset("traps"); r2.name = "Pułapki, prestiż";
            w.AddDomain("ash", "Grothmar, Kowal Popiołu", "Kuźnia Popiołu", false, r2, ArchitectDemoLayouts.VerticalSlice(cat), Difficulty.Heroic, 45f);
            return w;
        }
    }
}
