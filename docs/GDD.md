# Dungeon Sovereign — GDD 0.2 | 2026-12-05
Status: owner-approved direction plus explicitly marked proposals. Not a complete specification. Use original world/names/art; Warcraft is the inspiration, not a licence. Polish player-facing text by default; code identifiers English. Scope: PC, 3D isometric strategic fantasy, offline single-player first. Engine since U00 (07.12.2026): Unity 6 URP (D-012); Godot S00–S01A remains an archived technical prototype. Later multiplayer (not in MVP).

## Pillars
1. Reverse MMORPG: build the dungeon, not the hero. Persistent simulated players are customers, enemies and future risks. Readable tactics, high difficulty through interlocking systems, not inflated HP or hidden rules. Strategic depth inspired by EU IV, not a clone.
2. Influence is more important than simply killing. Rival lords compete for visits, prestige, resources and power; a dungeon that never rewards anybody loses demand. A generous dungeon strengthens enemies. Scout, predict and counter, never receive perfect information for free.
3. Living political fantasy: two hero factions, several villain lords; alliance, rivalry, intrigue, succession and branching campaign; readable stylized slightly dark fantasy, expressive silhouettes and humour in party chat.
4. Owner decides creative direction; no feature creep before a small playable vertical slice.

## Player and factions (confirmed)
Start as a new lord who has already gained a little notoriety. Choose motivations, initial roster of races/unit families (werewolves, orcs, undead, convicts/outcasts and others). Exact roster sizes, origin benefits and names are OPEN. Pursue dominance or a protective/ambiguous path, with decisions throughout the campaign rather than predetermined alignment. Rival lords can ally, betray, fall or be replaced by newcomers; temporary pacts grant access to specific other lords' units only during the agreement (what happens to already recruited units on expiry is OPEN). Two competing hero factions with distinct races, politics and cities inspired by Alliance/Horde without copying IP. Their tensions may be manipulated in the fictional world. Named world leaders distinct from ordinary simulated adventurers intervene when our threat/influence rises; equivalents in narrative function to Warcraft's iconic leaders, but original names/designs. An original history and mythos of a returning ancient death sovereign can echo the atmosphere of a Lich King storyline, not reproduce it.

## Core loop
World phase: inspect factions, demand, rival actions, rumours, scouts, resources, political events. Planning: choose difficulty, loot tables, room layout, traps, minion compositions, patrols, upgrades, boss skills/phases/conditional tactics. Attack: autonomous party enters, observe and optionally intervene; selected encounters allow temporary boss control. Costs/cooldowns and eligibility for intervention are OPEN, avoiding trivial micromanagement exploits. After action: analyse combat log, wipe causes, loot claims, new enemy gear and knowledge, influence and resources; repair, adapt, revisit political layer. Campaign narrative decisions and council meetings periodically change objectives, factions and future missions. Skirmish: configurable independent scenario with same core rules.

## Simulated MMO population
Persistent stable hero ID; race, faction, class, specialization, talent loadout, role, equipment by slot, stats derived from gear/talents, goals (BiS, achievements, keys, guild obligations), experience/skill, risk tolerance, patience, social relations, guild membership, encounter knowledge/version, availability, visit history. Not LLM calls per NPC: deterministic local simulation, role-aware utility/behavior rules, readable state transitions and seeded reproducibility. Dungeon queue forms 1 tank, 1 healer, 3 DPS, role eligibility depends on class/spec, not race alone. Raids later with variable size and role ratios. Population demand models loot relevance and expected clear/effort, travel, affiliation, reputation, lockouts and social preferences (exact formulas OPEN). No guarantee of mage in every group just because mage BiS drops; competition, eligibility and role composition still matter. Scout reveals partial evidence at costs; enemy memory and tactics evolve after attempts and can be shared imperfectly by guilds.
Combat: threat/aggro, taunts, mana/resources, healing priorities, interrupts, dispel, line of sight, AoE avoidance, positioning, cooldowns, phases, adds, CC, enrage; knowledge and skill determine reaction, not omniscience. Simulate errors and player chat triggered by real events (wipe, bad pull, loot dispute, repeated attempts, changed boss tactics); no expensive runtime AI. Dead adventurers respawn until they voluntarily abandon or are captured alive. Capture/imprison/corrupt is a difficult, optional fantasy mechanic, with rare eligibility and counterplay, not an automatic consequence of death. Successful corruption can add a former hero to our side; detailed costs/risks/escape and persistence OPEN.

## Loot economy
Lord manages legal loot pools, item rarity, slots, class/spec eligibility, drop probabilities and cost/budget. Items must have actual effects. A BiS target is derived from build and slot evaluation, not global item ranking. A hero who receives a better item may equip it between fights or at valid safe points, recomputing stats (no unrestricted swapping mid-attack); repeats can return stronger. Demand for a boss/dungeon depends on expected upgrades, drop odds and expected time to clear. Better loot raises expected interest and influence but gives persistent advantages to successful heroes. Prevent exploit: track minted/distributed items, avoid duplicating rewards on save/reload; rewards and costs tied to outcome and demand; limits subject to playtests. World rivals have their own loot tables and NPC progression. Influence earned through actual visits and outcomes, not simply arbitrary loot toggles. Exact formulas, currency names and influence flow OPEN.

## Difficulty (D-010 HYBRID approved by owner on 2026-12-05; detailed gates open)
Separate structural development (rooms, unit roster, capacity), lord influence/reputation, unlocked difficulty permissions, and chosen instance profile. Normal available first; Heroic and Mythic unlock via milestone + capability + reputation checks (precise gates TBD). Keep earlier profiles available; choose offered profiles and allocate resources/capacity among them. Harder modes introduce mechanics/AI preparedness and budgeted stats, better reward budgets and greater prestige; not just health. Mythic+ is a dungeon overlay on Mythic qualification with key levels, timer and rotating modifiers; heroes seek appropriate keys, runs can alter key progression, lord chooses supported key range subject to capacity. Avoid farming one unbeatable profile through demand decay and opportunity costs. Raid is an instance type, not a difficulty tier; raid difficulty levels later. Prototype one Normal scenario before adding Heroic or keys. No exact tier unlock values committed yet.

## Branching campaign (confirmed)
Linear authored missions with branching paths and different endings; chapter council scenes with dialogue choices, strategic consequences and rivals rising/falling. Campaign flags track motives/actions, relationship and power separately; moral path not a single good/evil bar. Dominance path: keep dungeons, seize influence, challenge all lords and major world defenders, end with rule over rivals/world. Protective path: allies among hero factions, transform eligible holdings into fortresses guarded by aligned hero-faction troops; defend from minions and corrupted heroes of rival lords, defeat dangerous lords. Reuse tactical systems with faction hostility/ownership and a distinct visual kit; do not build a second engine. Final bosses depend on decisions. Specific chapters/endings/dialogue OPEN. No copied Warcraft plot, assets, names or music; private noncommercial use does not automatically grant IP rights.

## Scope and backlog
First slice: one small dungeon, one roster, five persistent heroes, one boss, one repeat visit, two loot choices, measurable counterstrategy. Then UI, visual polish, economy, politics, more factions and campaign chapters. Multiplayer postponed; keep stable IDs, commands and deterministic simulation interfaces so later adaptation is possible, but no network stack now. A fun, readable, stable prototype is the gate.

## S01 · zakres zrealizowany
Pierwsza komnata demonstruje budowanie i kamerę. Boss, tank, healer oraz trzy DPS pełnią funkcję figur do oceny skali. Wybór C + A określa kierunek grafiki. System trudności HYBRID pozostaje zadaniem późniejszych iteracji.

## Prezentacja strategiczna po uwagach do S01
Pełne środowisko 3D oglądamy w strategicznej perspektywie 2.5D. Jedna płynna kamera obsługuje planowanie, widok taktyczny i bliską obserwację. Właściciel wymaga swobodnego obrotu. Ostateczna projekcja oraz parametry nachylenia oczekują na ocenę S01A.

## U01 · kierunek wizualny do odbioru
Styl: inspirowany Warcraftem, ale oryginalne uniwersum; ręcznie malowane heroic fantasy, mocne proporcje ras, duże czytelne kształty, bez generycznego low poly jako kierunku finalnego. Pierwsze rasy produkcyjne: ludzie, orkowie, nieumarli (wariant mroczny) i wilkołaki (robocza nazwa). Propozycje regionów: Złote Wyżyny (ludzie), Wyjąca Puszcza (wilkołaki), Popielna Zaraza (nieumarli), pasmo bazaltowych gór i kuźni (orkowie). Nazwy są robocze. Koncepcje w reports/U01/index.html czekają na wybór właściciela.

Prezentacja: pełne 3D, dynamiczna kamera strategiczna 2.5D z obrotem (ustalenia S01A obowiązują jako wymaganie, implementacja do odtworzenia w Unity po bramkach art).

## U08 · struktura świata i kategorie postaci (decyzja właściciela, 09.12.2026)
**Trzy strony konfliktu:** odpowiednik Przymierza, odpowiednik Hordy oraz **Crypt Lords** — niezależni władcy lochów i domen (gracz jest jednym z nich). Crypt Lords nie tworzą jednolitej organizacji: zawierają pakty, walczą ze sobą, mogą sprzymierzać się z Hordą lub Przymierzem i mają różne filozofie.
- Legendarni bohaterowie, królowie i antagoniści **nie** są czwartą frakcją. Każda legendarna postać ma indywidualną przynależność, motywacje i relacje (archetypy: król Przymierza, wódz Hordy, Król Lisz jako Crypt Lord, czarnoksiężnik-uzurpator jako potencjalny Crypt Lord, wygnany łowca jako niezależny władca na pograniczu Crypt Lords z własną domeną i jednostkami).
- **Przynależność polityczna jest oddzielona od roli.** Ta sama postać może być królem, dowódcą, bossem, sojusznikiem lub przeciwnikiem bez tworzenia nowej tożsamości.
- Warcraft to odniesienie projektowe; postacie, nazwy, historia i świat są oryginalne.

**Kategorie produkcji postaci:**
- **UNIQUE_FIXED** — legendarni liderzy, unikalni bossowie, postacie fabularne (np. Death Sovereign). Kompletny, stały model z autorskim wyposażeniem; broń osobno, gdy wymaga tego animacja; dopuszczalne warianty fabularne / fazy bossa. Bez wymogu modularnego pancerza.
- **CREATURE_VARIANTS** — moby, elity, bestie, demony, nieumarli, konstrukty. Kompletne modele lub kilka zaprojektowanych wariantów, bez systemu wymiennego wyposażenia.
- **MODULAR_HERO** — symulowani bohaterowie MMORPG (drużyny 5-osobowe, raidy konfigurowalne do 40). Rasy i płcie, twarze, włosy, zarost, klasy i specjalizacje, wymienne wyposażenie i pełne zestawy, zmiana wyglądu wraz z rozwojem, dopasowanie do rodzin anatomii. Trwałe ID, historia, gildia, przynależność, poziom, talenty, ekwipunek, osobowość; ten sam bohater wraca silniejszy, tożsamość nie jest tworzona na nowo.

## U08 · skala i Vertical Slice
Lochy mają skalę instancji MMORPG: korytarze 6–12 m, komnaty walki 15–30 m, hale 30–60 m, areny bossów 35–80 m, sklepienia 15–40 m (wartości robocze do testów w Unity). Siatka 2 m pozostaje jednostką konstrukcyjną. Pierwszy reprezentatywny loch: **Nekropolia Wiecznej Śmierci** (wejście, hala pierwszego starcia, most nad przepaścią, komnata rytualna, królewska krypta, sala tronowa Death Sovereigna, przestrzenie boczne).

## U09 · ramy klas i specjalizacji bohaterów MMORPG (decyzja właściciela, 09.12.2026; DESIGN ONLY)
Symulowani bohaterowie (MODULAR_HERO) mają pełnoprawne klasy i specjalizacje. Mechanicznie wzorujemy się na klasycznym MMORPG; nazwy zdolności, talentów, przedmiotów i wygląd są oryginalne.

**Klasy podstawowe:** Warrior, Paladin, Hunter, Rogue, Priest, Shaman, Mage, Warlock, Druid.

**Propozycje rozszerzenia (niezatwierdzone):** Death Knight, Demon Hunter, Monk.

Każda klasa docelowo ma te same składniki, jako dane (ScriptableObject), niezależne od UI:
- **Specjalizacje.** 2–4 na klasę, rola: tank, healer lub DPS (melee albo ranged).
- **Zasób.** Np. furia, mana, energia, skupienie; tempo generacji i zużycia.
- **Zdolności.** Rdzeń rotacji, cooldowny, kontrola tłumu, ochrona, ruch.
- **Talenty.** Wybory w drzewie lub wierszach; wpływ na rotację i ryzyko.
- **Rotacja AI.** Priorytety deterministyczne dla symulacji. Poziom umiejętności gracza-NPC zmienia błędy, opóźnienia i reakcję na mechaniki.
- **Preferowane wyposażenie.** Typ pancerza, typ broni, priorytety statystyk, listy BiS na poziom lochu.

Wymagania dla produkcji assetów (już teraz):
- **Pancerz.** Zestawy według typu pancerza (cloth, leather, mail, plate) dla każdej rasy i płci MODULAR_HERO.
- **Broń.** Każda broń ma pivot w chwycie, socket i ewentualny drugi punkt chwytu (broń dwuręczna, kostury, łuki). Lista typów: miecz 1H/2H, topór 1H/2H, buzdygan 1H/2H, sztylet, włócznia lub drzewce, kostur, różdżka, łuk, kusza, broń palna (opcjonalnie), tarcza, przedmiot do drugiej ręki.
- **Animacje.** Zestawy według stylu broni (1H + tarcza, 2H, dual wield, łuk, kostur lub caster, pięści) i stany wspólne. Klasy dzielą zestawy według stylu.
- **Efekty.** Szkoła magii zdolności (ogień, mróz, arkana, cień, natura, światło, żywioły, fel) określa paletę VFX i dźwięku.

Systemu walki i talentów nie implementujemy w U09. Implementacja zacznie się po vertical slice, decyzją właściciela.
