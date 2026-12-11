using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Architect
{
    /// <summary>
    /// Two example dungeons built only through the player operations (ArchitectOps), exactly as the in-game editor does.
    /// They are data, not hand-placed scenes: the view is generated from them. Values are working numbers.
    /// </summary>
    public static class ArchitectDemoLayouts
    {
        static string Must(OpResult r, string what)
        {
            if (!r.ok) throw new InvalidOperationException($"{what}: {r}");
            return r.id;
        }

        static List<Vector2Int> Cells(params int[] xz)
        {
            var l = new List<Vector2Int>();
            for (int i = 0; i + 1 < xz.Length; i += 2) l.Add(new Vector2Int(xz[i], xz[i + 1]));
            return l;
        }

        /// <summary>Small linear tomb: entrance → corridor → guard hall → gated corridor → boss arena.</summary>
        public static DungeonLayout Linear(ArchitectCatalog cat)
        {
            var l = new DungeonLayout { id = "demo_linear", displayName = "Grobowiec strażnika", threatBudget = 40 };
            var entrance = Must(ArchitectOps.PlaceRoom(l, cat, "entrance", new Vector2Int(0, 0), 0, "Wejście do grobowca"), "entrance");
            var c1 = Must(ArchitectOps.PlaceRoom(l, cat, "corridor", Vector2Int.zero, 0, "Korytarz", Cells(0, 3, 0, 4, 0, 5)), "c1");
            var hall = Must(ArchitectOps.PlaceRoom(l, cat, "guard_hall", new Vector2Int(0, 6), 0, "Hala strażników"), "hall");
            var c2 = Must(ArchitectOps.PlaceRoom(l, cat, "corridor", Vector2Int.zero, 0, "Korytarz bramny", Cells(1, 9, 1, 10)), "c2");
            var arena = Must(ArchitectOps.PlaceRoom(l, cat, "boss_arena", new Vector2Int(1, 11), 0, "Arena grobowca"), "arena");

            Must(ArchitectOps.Place(l, cat, c1, "spike_trap", new Vector2(0, 8)), "trap");
            Must(ArchitectOps.Place(l, cat, hall, "brazier", new Vector2(-1.4f, 3.6f)), "brazier");
            Must(ArchitectOps.Place(l, cat, hall, "banner", new Vector2(3.2f, 4.4f)), "banner");
            Must(ArchitectOps.Place(l, cat, arena, "brazier", new Vector2(-3.2f, 7.6f)), "brazier");
            Must(ArchitectOps.Place(l, cat, arena, "brazier", new Vector2(3.2f, 7.6f)), "brazier");
            Must(ArchitectOps.Place(l, cat, arena, "treasure_chest", new Vector2(0, 7.8f), 180), "chest");

            var guards = Must(ArchitectOps.AddGroup(l, cat, hall, new Vector2(1, 2.4f), Formation.Line, "Straż grobowca", "skeleton_warrior", "skeleton_warrior", "skeleton_warrior"), "group");
            var boss = Must(ArchitectOps.AddBoss(l, cat, arena, "ogre_warlord", new Vector2(0, 5.5f), "cleave", "ground_slam", "enrage"), "boss");

            ArchitectOps.AddNode(l, NodeKind.Entrance, entrance, "Wejście", required: false);
            var n1 = ArchitectOps.AddNode(l, NodeKind.MobGroups, hall, "Straż grobowca"); n1.groupIds.Add(guards);
            var n2 = ArchitectOps.AddNode(l, NodeKind.Boss, arena, "Ogr wódz"); n2.bossIds.Add(boss);
            ArchitectOps.AddNode(l, NodeKind.End, arena, "Skarb grobowca", unlock: new Condition(ConditionKind.NodeDone, n2.id));
            ArchitectOps.Lock(l, c2, arena, new Condition(ConditionKind.NodeDone, n1.id));
            return l;
        }

        /// <summary>
        /// CP026 vertical slice (GD CP024/CP025): one connected necropolis walked by the autonomous party, with real
        /// fights: Plac → Brama → Wielka Hala → Most → Ossuarium → Krypta → Sala Tronowa. The gate opens from a lever on
        /// the square, the bridge onward opens after the ossuary's necromancer circle, the crypt after its seal, the
        /// throne after the crypt's boss. Room positions reuse the necropolis spine (validated doorways).
        /// </summary>
        public static DungeonLayout VerticalSlice(ArchitectCatalog cat)
        {
            var l = new DungeonLayout { id = "demo_vertical_slice", displayName = "Nekropolia – vertical slice", threatBudget = 140, synergyLimit = 8 };
            var plac = Must(ArchitectOps.PlaceRoom(l, cat, "entrance", new Vector2Int(0, 0), 0, "Plac nekropolii"), "plac");
            var brama = Must(ArchitectOps.PlaceRoom(l, cat, "corridor", Vector2Int.zero, 0, "Brama nekropolii", Cells(0, 3, 0, 4)), "brama");
            var hala = Must(ArchitectOps.PlaceRoom(l, cat, "guard_hall", new Vector2Int(0, 5), 0, "Wielka Hala"), "hala");
            var schody = Must(ArchitectOps.PlaceRoom(l, cat, "corridor", Vector2Int.zero, 0, "Schody w głąb", Cells(1, 8, 1, 9)), "schody");
            var most = Must(ArchitectOps.PlaceRoom(l, cat, "bridge_hall", new Vector2Int(1, 10), 0, "Most nad otchłanią"), "most");
            var oss = Must(ArchitectOps.PlaceRoom(l, cat, "crypt", new Vector2Int(-5, 9), 0, "Ossuarium"), "ossuarium");
            var przed = Must(ArchitectOps.PlaceRoom(l, cat, "corridor", Vector2Int.zero, 0, "Przedsionek krypty", Cells(1, 14, 1, 15)), "przedsionek");
            var piecz = Must(ArchitectOps.PlaceRoom(l, cat, "sanctuary", new Vector2Int(1, 16), 0, "Sanktuarium pieczęci"), "sanktuarium");
            var krypta = Must(ArchitectOps.PlaceRoom(l, cat, "boss_arena", new Vector2Int(1, 19), 0, "Krypta Pana Kości"), "krypta");
            var tron = Must(ArchitectOps.PlaceRoom(l, cat, "throne_room", new Vector2Int(1, 24), 0, "Sala Tronowa"), "tron");

            Must(ArchitectOps.UpgradeRoom(l, cat, hala), "hala up");
            Must(ArchitectOps.UpgradeRoom(l, cat, oss), "oss up"); Must(ArchitectOps.Specialize(l, cat, oss, "necromancy"), "oss spec");
            Must(ArchitectOps.UpgradeRoom(l, cat, krypta), "krypta up");

            Must(ArchitectOps.Place(l, cat, plac, "lever_altar", new Vector2(-2.4f, 2.6f), 90, "gate_open"), "dźwignia");
            Must(ArchitectOps.Place(l, cat, brama, "spike_trap", new Vector2(0, 6)), "pułapka");
            Must(ArchitectOps.Place(l, cat, hala, "brazier", new Vector2(3.6f, 0.6f)), "koksownik");
            Must(ArchitectOps.Place(l, cat, hala, "banner", new Vector2(3.2f, 4.4f)), "sztandar");
            Must(ArchitectOps.Place(l, cat, oss, "sarcophagus", new Vector2(-2f, 3.6f), 90), "sarkofag");
            Must(ArchitectOps.Place(l, cat, oss, "sarcophagus", new Vector2(2f, 3.6f), 90), "sarkofag");
            Must(ArchitectOps.Place(l, cat, oss, "ritual_circle", new Vector2(0, 0.8f)), "krąg");
            Must(ArchitectOps.Place(l, cat, piecz, "ritual_circle", new Vector2(0, 2)), "krąg");
            Must(ArchitectOps.Place(l, cat, krypta, "rune_trap", new Vector2(-2.4f, 2.4f)), "runa");
            Must(ArchitectOps.Place(l, cat, krypta, "brazier", new Vector2(-3.4f, 7.4f)), "koksownik");
            Must(ArchitectOps.Place(l, cat, krypta, "brazier", new Vector2(3.4f, 7.4f)), "koksownik");
            Must(ArchitectOps.Place(l, cat, tron, "brazier", new Vector2(-3.4f, 4.2f)), "koksownik");
            Must(ArchitectOps.Place(l, cat, tron, "brazier", new Vector2(3.4f, 4.2f)), "koksownik");
            Must(ArchitectOps.Place(l, cat, tron, "banner", new Vector2(-1.6f, 6.4f)), "sztandar");
            Must(ArchitectOps.Place(l, cat, tron, "banner", new Vector2(1.6f, 6.4f)), "sztandar");

            var gHala = Must(ArchitectOps.AddGroup(l, cat, hala, new Vector2(1, 2.2f), Formation.Line, "Straż Wielkiej Hali", "skeleton_warrior", "skeleton_warrior", "skeleton_warrior", "shade_assassin"), "straż");
            var gOss = Must(ArchitectOps.AddGroup(l, cat, oss, new Vector2(0, 2), Formation.Wedge, "Krąg nekromanty", "necromancer", "skeleton_warrior", "skeleton_warrior"), "krąg");
            var bBone = Must(ArchitectOps.AddBoss(l, cat, krypta, "bone_lord", new Vector2(0, 5), "bone_cone", "curse_frailty", "shadow_volley", "death_nova"), "pan kości");
            var bKing = Must(ArchitectOps.AddBoss(l, cat, tron, "death_king", new Vector2(0, 6.2f)), "król");

            ArchitectOps.AddNode(l, NodeKind.Entrance, plac, "Plac", required: false);
            var nLever = ArchitectOps.AddNode(l, NodeKind.Mechanism, plac, "Dźwignia bramy"); nLever.activates.Add("gate_open");
            var nHala = ArchitectOps.AddNode(l, NodeKind.MobGroups, hala, "Straż Wielkiej Hali"); nHala.groupIds.Add(gHala);
            var nOss = ArchitectOps.AddNode(l, NodeKind.Elite, oss, "Krąg nekromanty"); nOss.groupIds.Add(gOss);
            var nSeal = ArchitectOps.AddNode(l, NodeKind.Event, piecz, "Złamanie pieczęci krypty", unlock: new Condition(ConditionKind.NodeDone, nOss.id));
            var nBone = ArchitectOps.AddNode(l, NodeKind.Boss, krypta, "Pan Kości"); nBone.bossIds.Add(bBone);
            var nKing = ArchitectOps.AddNode(l, NodeKind.Boss, tron, "Król Śmierci"); nKing.bossIds.Add(bKing);
            ArchitectOps.AddNode(l, NodeKind.End, tron, "Upadek nekropolii", unlock: new Condition(ConditionKind.NodeDone, nKing.id));

            ArchitectOps.Lock(l, brama, hala, new Condition(ConditionKind.MechanismActive, "gate_open"), DoorwayKind.Door);
            ArchitectOps.Lock(l, most, przed, new Condition(ConditionKind.NodeDone, nOss.id));
            ArchitectOps.Lock(l, piecz, krypta, new Condition(ConditionKind.NodeDone, nSeal.id), DoorwayKind.Door);
            ArchitectOps.Lock(l, krypta, tron, new Condition(ConditionKind.NodeDone, nBone.id));
            _ = schody; _ = nHala;
            return l;
        }

        /// <summary>
        /// Necropolis of a death lord: branches, a secret passage opened by a puzzle, an optional hidden vault with a
        /// mimic ambush, an optional laboratory miniboss, a bridge over a chasm, three connected crypts (necropolis
        /// complex), a sanctuary, a boss arena with reinforcements from the crypts, a throne room final boss and
        /// back-of-house barracks, forge and prison that heroes never enter.
        /// </summary>
        public static DungeonLayout Necropolis(ArchitectCatalog cat)
        {
            var l = new DungeonLayout { id = "demo_necropolis", displayName = "Nekropolia Popielnego Dzwonu", threatBudget = 140, synergyLimit = 8 };
            var e = Must(ArchitectOps.PlaceRoom(l, cat, "entrance", new Vector2Int(0, 0), 0, "Brama nekropolii"), "entrance");
            var c1 = Must(ArchitectOps.PlaceRoom(l, cat, "corridor", Vector2Int.zero, 0, "Aleja posągów", Cells(0, 3, 0, 4)), "c1");
            var g = Must(ArchitectOps.PlaceRoom(l, cat, "guard_hall", new Vector2Int(0, 5), 0, "Hala strażników"), "guard");
            // west hidden branch
            var c2 = Must(ArchitectOps.PlaceRoom(l, cat, "corridor", Vector2Int.zero, 0, "Ukryte przejście", Cells(-2, 6, -3, 6)), "c2");
            var v = Must(ArchitectOps.PlaceRoom(l, cat, "vault", new Vector2Int(-5, 5), 0, "Ukryty skarbiec"), "vault");
            var m = Must(ArchitectOps.PlaceRoom(l, cat, "mimic_chamber", new Vector2Int(-4, 4), 2, "Komnata mimików"), "mimic");
            Must(ArchitectOps.SetDoorway(l, cat, v, new Vector2Int(1, 0), Dir.S, true), "vault door");
            // east optional branch and back of house
            var c3 = Must(ArchitectOps.PlaceRoom(l, cat, "corridor", Vector2Int.zero, 0, "Korytarz laboratorium", Cells(3, 6, 4, 6)), "c3");
            var lab = Must(ArchitectOps.PlaceRoom(l, cat, "laboratory", new Vector2Int(6, 6), 0, "Laboratorium zarazy"), "lab");
            var prison = Must(ArchitectOps.PlaceRoom(l, cat, "prison", new Vector2Int(6, 8), 0, "Lochy więzienne"), "prison");
            // north spine
            var c4 = Must(ArchitectOps.PlaceRoom(l, cat, "corridor", Vector2Int.zero, 0, "Schody w głąb", Cells(1, 8, 1, 9)), "c4");
            var b = Must(ArchitectOps.PlaceRoom(l, cat, "bridge_hall", new Vector2Int(1, 10), 0, "Most nad otchłanią"), "bridge");
            var k1 = Must(ArchitectOps.PlaceRoom(l, cat, "crypt", new Vector2Int(5, 12), 0, "Krypta wschodnia"), "k1");
            var k2 = Must(ArchitectOps.PlaceRoom(l, cat, "crypt", new Vector2Int(-5, 9), 0, "Krypta zachodnia"), "k2");
            var c5 = Must(ArchitectOps.PlaceRoom(l, cat, "corridor", Vector2Int.zero, 0, "Przedsionek sanktuarium", Cells(1, 14, 1, 15)), "c5");
            var s = Must(ArchitectOps.PlaceRoom(l, cat, "sanctuary", new Vector2Int(1, 16), 0, "Sanktuarium dusz"), "sanct");
            var k3 = Must(ArchitectOps.PlaceRoom(l, cat, "crypt", new Vector2Int(-4, 16), 0, "Krypta królów"), "k3");
            var c6 = Must(ArchitectOps.PlaceRoom(l, cat, "corridor", Vector2Int.zero, 0, "Korytarz kości", Cells(-5, 12, -5, 13, -5, 14, -4, 14, -4, 15)), "c6");
            var a = Must(ArchitectOps.PlaceRoom(l, cat, "boss_arena", new Vector2Int(1, 19), 0, "Arena Pana Kości"), "arena");
            var c7 = Must(ArchitectOps.PlaceRoom(l, cat, "corridor", Vector2Int.zero, 0, "Galeria posiłków", Cells(-4, 19, -4, 20, -4, 21, -3, 21, -2, 21)), "c7");
            var t = Must(ArchitectOps.PlaceRoom(l, cat, "throne_room", new Vector2Int(1, 24), 0, "Sala Popielnego Tronu"), "throne");
            var forge = Must(ArchitectOps.PlaceRoom(l, cat, "forge", new Vector2Int(6, 20), 0, "Kuźnia kości"), "forge");
            var barracks = Must(ArchitectOps.PlaceRoom(l, cat, "barracks", new Vector2Int(6, 22), 0, "Koszary nieumarłych"), "barracks");

            // upgrades and specializations
            Must(ArchitectOps.UpgradeRoom(l, cat, k2), "k2 up"); Must(ArchitectOps.Specialize(l, cat, k2, "necromancy"), "k2 spec");
            Must(ArchitectOps.UpgradeRoom(l, cat, k3), "k3 up"); Must(ArchitectOps.Specialize(l, cat, k3, "soul_magic"), "k3 spec");
            Must(ArchitectOps.UpgradeRoom(l, cat, a), "arena up");

            // content
            Must(ArchitectOps.Place(l, cat, g, "plaque", new Vector2(-1.9f, 2.4f), 90, "secret_west"), "plaque");
            Must(ArchitectOps.Place(l, cat, g, "brazier", new Vector2(3.6f, 0.6f)), "brazier");
            Must(ArchitectOps.Place(l, cat, c1, "spike_trap", new Vector2(0, 6)), "trap");
            Must(ArchitectOps.Place(l, cat, v, "treasure_chest", new Vector2(0.4f, 1.2f), 180), "chest");
            Must(ArchitectOps.Place(l, cat, lab, "barrel", new Vector2(2.6f, 1.2f)), "barrel");
            foreach (var k in new[] { k1, k2, k3 })
            {
                Must(ArchitectOps.Place(l, cat, k, "sarcophagus", new Vector2(-2f, 3.6f), 90), "sarc");
                Must(ArchitectOps.Place(l, cat, k, "sarcophagus", new Vector2(2f, 3.6f), 90), "sarc");
            }
            Must(ArchitectOps.Place(l, cat, k3, "soul_crystal", new Vector2(5.2f, 3.2f), 0, "soul_crystal_k3"), "soul crystal");
            Must(ArchitectOps.Place(l, cat, k2, "ritual_circle", new Vector2(0, 0.8f)), "circle");
            Must(ArchitectOps.Place(l, cat, s, "ritual_circle", new Vector2(0, 2)), "circle");
            Must(ArchitectOps.Place(l, cat, a, "rune_trap", new Vector2(-2.4f, 2.4f)), "rune");
            Must(ArchitectOps.Place(l, cat, a, "brazier", new Vector2(-3.4f, 7.4f)), "brazier");
            Must(ArchitectOps.Place(l, cat, a, "brazier", new Vector2(3.4f, 7.4f)), "brazier");
            Must(ArchitectOps.Place(l, cat, t, "brazier", new Vector2(-3.4f, 4.2f)), "brazier");
            Must(ArchitectOps.Place(l, cat, t, "brazier", new Vector2(3.4f, 4.2f)), "brazier");
            Must(ArchitectOps.Place(l, cat, t, "banner", new Vector2(-1.6f, 6.4f)), "banner");
            Must(ArchitectOps.Place(l, cat, t, "banner", new Vector2(1.6f, 6.4f)), "banner");
            l.channels.Add(new ChannelLink { roomA = s, roomB = k3 });

            // encounters
            var gGuard = Must(ArchitectOps.AddGroup(l, cat, g, new Vector2(1, 2.2f), Formation.Line, "Straż bramy", "skeleton_warrior", "skeleton_warrior", "skeleton_warrior", "shade_assassin"), "grp");
            var gMimic = Must(ArchitectOps.AddGroup(l, cat, m, new Vector2(1, 1), Formation.Cluster, "Mimiki", "orc_brute", "orc_brute"), "grp");
            var gK2 = Must(ArchitectOps.AddGroup(l, cat, k2, new Vector2(0, 2), Formation.Wedge, "Krąg nekromanty", "necromancer", "skeleton_warrior", "skeleton_warrior"), "grp");
            var gK1 = Must(ArchitectOps.AddGroup(l, cat, k1, new Vector2(2, 2.4f), Formation.Cluster, "Śpiący strażnicy", "skeleton_warrior", "skeleton_warrior", "skeleton_warrior"), "grp");
            var gK3 = Must(ArchitectOps.AddGroup(l, cat, k3, new Vector2(1, 2.4f), Formation.Guard, "Gwardia królów", "skeleton_guard", "skeleton_guard"), "grp");
            var bPlague = Must(ArchitectOps.AddBoss(l, cat, lab, "plague_mother", new Vector2(0.4f, 1.2f)), "boss");
            var bBone = Must(ArchitectOps.AddBoss(l, cat, a, "bone_lord", new Vector2(0, 5), "bone_cone", "summon_dead", "necromantic_ritual"), "boss");
            var bKing = Must(ArchitectOps.AddBoss(l, cat, t, "death_king", new Vector2(0, 6.2f)), "boss");

            ArchitectOps.AddNode(l, NodeKind.Entrance, e, "Brama", required: false);
            var nGuard = ArchitectOps.AddNode(l, NodeKind.MobGroups, g, "Straż bramy"); nGuard.groupIds.Add(gGuard);
            var nPuzzle = ArchitectOps.AddNode(l, NodeKind.Puzzle, g, "Zagadka tablicy", required: false, unlock: new Condition(ConditionKind.NodeDone, nGuard.id)); nPuzzle.activates.Add("secret_west");
            var nVault = ArchitectOps.AddNode(l, NodeKind.Treasure, v, "Ukryty skarbiec", required: false); nVault.hidden = true;
            var nMimic = ArchitectOps.AddNode(l, NodeKind.MobGroups, m, "Zasadzka mimików", required: false); nMimic.groupIds.Add(gMimic);
            var nPlague = ArchitectOps.AddNode(l, NodeKind.MiniBoss, lab, "Matka zarazy", required: false); nPlague.bossIds.Add(bPlague);
            var nK2 = ArchitectOps.AddNode(l, NodeKind.Elite, k2, "Krąg nekromanty"); nK2.groupIds.Add(gK2);
            var nK1 = ArchitectOps.AddNode(l, NodeKind.MobGroups, k1, "Śpiący strażnicy", required: false); nK1.groupIds.Add(gK1);
            var nK3 = ArchitectOps.AddNode(l, NodeKind.Elite, k3, "Gwardia królów"); nK3.groupIds.Add(gK3);
            var nRite = ArchitectOps.AddNode(l, NodeKind.Event, s, "Przebudzenie sanktuarium", unlock: new Condition(ConditionKind.NodeDone, nK3.id));
            var nBone = ArchitectOps.AddNode(l, NodeKind.Boss, a, "Pan Kości"); nBone.bossIds.Add(bBone);
            var nKing = ArchitectOps.AddNode(l, NodeKind.Boss, t, "Król Śmierci"); nKing.bossIds.Add(bKing);
            ArchitectOps.AddNode(l, NodeKind.End, t, "Upadek Popielnego Dzwonu", unlock: new Condition(ConditionKind.NodeDone, nKing.id));

            ArchitectOps.Lock(l, c2, v, new Condition(ConditionKind.MechanismActive, "secret_west"), DoorwayKind.Secret);
            ArchitectOps.Lock(l, b, c5, new Condition(ConditionKind.NodeDone, nK2.id));
            ArchitectOps.Lock(l, s, a, new Condition(ConditionKind.NodeDone, nRite.id), DoorwayKind.Door);
            ArchitectOps.Lock(l, a, t, new Condition(ConditionKind.NodeDone, nBone.id));
            ArchitectOps.Lock(l, k3, c7, new Condition(ConditionKind.NodeDone, nBone.id), DoorwayKind.Door);   // reinforcement gallery: a shortcut after the boss
            l.wings.Add(new RaidWing { id = "wing_west", label = "Skrzydło zachodnie", roomIds = new List<string> { k2, c6, k3 } });
            _ = c4; _ = c7; _ = forge; _ = barracks; _ = prison; _ = nVault; _ = nPlague; _ = nK1; _ = nPuzzle; _ = nMimic;
            return l;
        }
    }
}
