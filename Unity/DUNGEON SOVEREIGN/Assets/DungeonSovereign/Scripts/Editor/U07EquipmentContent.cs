using System.Collections.Generic;
using System.IO;
using DungeonSovereign.Characters;
using UnityEditor;
using UnityEngine;
using P = DungeonSovereign.Characters.AttachmentPoint;
using S = DungeonSovereign.Characters.EquipmentSlot;
using W = DungeonSovereign.Characters.WeaponKind;
using H = DungeonSovereign.Characters.Handedness;

namespace DungeonSovereign.EditorTools
{
    /// <summary>U07F: the nine modular equipment sets (planned pieces with sockets) and stat weights per specialization.
    /// Pieces get EquipmentDefinitions when their meshes pass ART-004; until then the set status is PLANNED.</summary>
    public static class U07EquipmentContent
    {
        const string Root = "Assets/DungeonSovereign/Data/Characters/";
        static readonly S[] ArmorSlots = { S.Head, S.Shoulders, S.Chest, S.Hands, S.Wrists, S.Waist, S.Legs, S.Feet, S.Back };

        static T Asset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); }
            return a;
        }

        static EquipmentSetDefinition.PieceSpec Wpn(string set, string name, S slot, W kind, H hand, P equip, P stow, string note)
            => new() { itemId = $"item.{set}.{name}", slot = slot, weaponKind = kind, handedness = hand, equipPoint = equip, stowPoint = stow, designNote = note };

        static void Set(string id, string namePl, ClassArchetype arch, CombatRole[] roles, ArmorWeight armor, string brief,
                        params EquipmentSetDefinition.PieceSpec[] weapons)
        {
            var a = Asset<EquipmentSetDefinition>(Root + $"Equipment/Sets/Set_{id}.asset");
            a.setId = "set." + id; a.displayNamePl = namePl; a.archetype = arch; a.roles = new(roles); a.armorWeight = armor; a.visualBrief = brief;
            a.planned = new();
            foreach (var s in ArmorSlots)
                a.planned.Add(new() { itemId = $"item.{id}.{s.ToString().ToLowerInvariant()}", slot = s, weaponKind = W.None, handedness = H.None,
                                      equipPoint = P.None, stowPoint = P.None, designNote = s == S.Back ? "cloak: skinned, separate mesh" : "" });
            a.planned.AddRange(weapons);
            a.bonuses = new()
            {
                new() { piecesRequired = 2, stats = new() { new StatValue(StatId.Stamina, 10) }, descriptionPl = "Robocza premia za 2 elementy (balans OPEN)." },
                new() { piecesRequired = 4, stats = new(), descriptionPl = "Robocza premia za 4 elementy: efekt wizualny zestawu (OPEN)." },
            };
            a.status = "PLANNED";
            EditorUtility.SetDirty(a);
        }

        static void Weights(string spec, ClassArchetype arch, CombatRole role, ArmorWeight armor, params (StatId, float)[] w)
        {
            var a = Asset<StatWeightsDefinition>(Root + $"Equipment/Weights/Weights_{spec}.asset");
            a.specId = "spec." + spec; a.archetype = arch; a.role = role; a.preferredArmor = armor;
            a.weights = new();
            foreach (var (s, v) in w) a.weights.Add(new StatValue(s, v));
            EditorUtility.SetDirty(a);
        }

        public static string Build()
        {
            Directory.CreateDirectory(Root + "Equipment/Sets"); Directory.CreateDirectory(Root + "Equipment/Weights");
            AssetDatabase.Refresh();
            Set("warrior_bastion", "Bastion Wojownika", ClassArchetype.Warrior, new[] { CombatRole.Tank, CombatRole.MeleeDps }, ArmorWeight.Plate,
                "Ciężka płyta z grubymi krawędziami, nity, wgniecenia, czerwone płótno pod płytą. Czytelna sylwetka z szerokimi naramiennikami.",
                Wpn("warrior_bastion", "sword", S.MainHand, W.Sword, H.OneHand, P.HandRight, P.HipLeft, "szeroki miecz jednoręczny"),
                Wpn("warrior_bastion", "shield", S.OffHand, W.Shield, H.OffHandOnly, P.ForearmLeft, P.BackTwoHand, "tarcza heater z umbo"),
                Wpn("warrior_bastion", "greataxe", S.MainHand, W.Axe, H.TwoHand, P.HandRight, P.BackTwoHand, "alternatywa DPS: topór dwuręczny"));
            Set("paladin_dawnward", "Straż Świtu", ClassArchetype.Paladin, new[] { CombatRole.Tank, CombatRole.Healer }, ArmorWeight.Plate,
                "Jasna płyta, złocone krawędzie, tabard, motyw wschodzącego słońca bez symboli istniejących marek.",
                Wpn("paladin_dawnward", "mace", S.MainHand, W.Mace, H.OneHand, P.HandRight, P.HipRight, "buzdygan z koroną kołnierzy"),
                Wpn("paladin_dawnward", "shield", S.OffHand, W.Shield, H.OffHandOnly, P.ForearmLeft, P.BackTwoHand, "okrągła tarcza ze słońcem"),
                Wpn("paladin_dawnward", "warhammer", S.MainHand, W.Mace, H.TwoHand, P.HandRight, P.BackTwoHand, "alternatywa: młot dwuręczny"));
            Set("mage_orrery", "Szaty Orrery", ClassArchetype.Mage, new[] { CombatRole.CasterDps }, ArmorWeight.Cloth,
                "Warstwowe szaty, mosiężne pierścienie orbit, wysoki kołnierz, kryształ w pasie.",
                Wpn("mage_orrery", "staff", S.MainHand, W.Staff, H.TwoHand, P.HandRight, P.BackDiagonal, "kostur z obracającymi się pierścieniami"),
                Wpn("mage_orrery", "focus", S.OffHand, W.OffhandFocus, H.OffHandOnly, P.HandLeft, P.HipLeft, "alternatywa: księga na łańcuchu"));
            Set("priest_vigil", "Czuwanie Kapłana", ClassArchetype.Priest, new[] { CombatRole.Healer, CombatRole.CasterDps }, ArmorWeight.Cloth,
                "Białe i popielate szaty, stuła, kadzielnica przy pasie, delikatne światło w ornamentach.",
                Wpn("priest_vigil", "staff", S.MainHand, W.Staff, H.TwoHand, P.HandRight, P.BackDiagonal, "laska z latarnią"),
                Wpn("priest_vigil", "censer", S.OffHand, W.OffhandFocus, H.OffHandOnly, P.HandLeft, P.HipLeft, "kadzielnica"));
            Set("hunter_tracker", "Tropiciel", ClassArchetype.Hunter, new[] { CombatRole.RangedDps }, ArmorWeight.Mail,
                "Kolczuga pod skórzanym kaftanem, futro na naramiennikach, pióra, praktyczne pasy.",
                Wpn("hunter_tracker", "bow", S.MainHand, W.Bow, H.TwoHand, P.HandLeft, P.BackDiagonal, "łuk refleksyjny"),
                Wpn("hunter_tracker", "crossbow", S.MainHand, W.Crossbow, H.TwoHand, P.HandRight, P.BackDiagonal, "alternatywa: kusza"),
                Wpn("hunter_tracker", "quiver", S.Ammunition, W.None, H.None, P.Quiver, P.Quiver, "kołczan, osobny obiekt"));
            Set("rogue_nightglass", "Nocne Szkło", ClassArchetype.Rogue, new[] { CombatRole.MeleeDps }, ArmorWeight.Leather,
                "Ciemna, dopasowana skóra, kaptur, maska na dolną część twarzy, wiele małych sakiewek.",
                Wpn("rogue_nightglass", "dagger_main", S.MainHand, W.Dagger, H.OneHand, P.HandRight, P.HipRight, "sztylet"),
                Wpn("rogue_nightglass", "dagger_off", S.OffHand, W.Dagger, H.OneHand, P.HandLeft, P.HipLeft, "drugi sztylet"),
                Wpn("rogue_nightglass", "hand_crossbow", S.Ammunition, W.Crossbow, H.OneHand, P.HandRight, P.HipRight, "alternatywa: ręczna kusza"));
            Set("undead_warrior_gravesteel", "Grobowa Stal", ClassArchetype.UndeadWarrior, new[] { CombatRole.MeleeDps, CombatRole.Tank }, ArmorWeight.Mail,
                "Rdzawa kolczuga i blachy, podarte płótno, szczeliny z zimnym błękitnym światłem, kości widoczne tylko w szczelinach.",
                Wpn("undead_warrior_gravesteel", "axe", S.MainHand, W.Axe, H.OneHand, P.HandRight, P.HipLeft, "wyszczerbiony topór"),
                Wpn("undead_warrior_gravesteel", "shield", S.OffHand, W.Shield, H.OffHandOnly, P.ForearmLeft, P.BackTwoHand, "pęknięta tarcza grobowa"),
                Wpn("undead_warrior_gravesteel", "greatsword", S.MainHand, W.Greatsword, H.TwoHand, P.HandRight, P.BackTwoHand, "alternatywa: zardzewiały dwuręczny"));
            Set("undead_mage_ashveil", "Popielny Welon", ClassArchetype.UndeadMage, new[] { CombatRole.CasterDps }, ArmorWeight.Cloth,
                "Postrzępione szaty grobowe, popiół, łańcuszki z małymi dzwoneczkami pogrzebowymi (motyw Popielnego Dzwonu).",
                Wpn("undead_mage_ashveil", "staff", S.MainHand, W.Staff, H.TwoHand, P.HandRight, P.BackDiagonal, "kostur z kości i żelaza"),
                Wpn("undead_mage_ashveil", "wand", S.OffHand, W.Wand, H.OffHandOnly, P.HandLeft, P.HipLeft, "różdżka z kręgu"));
            Set("sovereign_elite_guard", "Gwardia Popielnego Dzwonu", ClassArchetype.SovereignEliteGuard, new[] { CombatRole.Tank, CombatRole.MeleeDps }, ArmorWeight.Plate,
                "Ta sama mowa wizualna co Władca: niemal czarna stal, srebrne krawędzie, lodowobłękitne runy o niskiej jasności, zamknięte hełmy. Skromniejsze od Władcy, bez korony.",
                Wpn("sovereign_elite_guard", "longsword", S.MainHand, W.Sword, H.OneHand, P.HandRight, P.HipLeft, "długi miecz z runą"),
                Wpn("sovereign_elite_guard", "tower_shield", S.OffHand, W.Shield, H.OffHandOnly, P.ForearmLeft, P.BackTwoHand, "tarcza wieżowa z herbem pękniętego dzwonu"));

            Weights("warrior_protection", ClassArchetype.Warrior, CombatRole.Tank, ArmorWeight.Plate, (StatId.Stamina, 1.0f), (StatId.Armor, 0.6f), (StatId.Block, 0.8f), (StatId.Dodge, 0.7f), (StatId.Strength, 0.5f));
            Weights("paladin_protection", ClassArchetype.Paladin, CombatRole.Tank, ArmorWeight.Plate, (StatId.Stamina, 1.0f), (StatId.Armor, 0.6f), (StatId.Block, 0.8f), (StatId.Strength, 0.5f));
            Weights("paladin_holy", ClassArchetype.Paladin, CombatRole.Healer, ArmorWeight.Plate, (StatId.Intellect, 1.0f), (StatId.SpellPower, 0.9f), (StatId.CriticalStrike, 0.5f), (StatId.Spirit, 0.4f));
            Weights("mage_frost", ClassArchetype.Mage, CombatRole.CasterDps, ArmorWeight.Cloth, (StatId.Intellect, 1.0f), (StatId.SpellPower, 0.9f), (StatId.Haste, 0.7f), (StatId.CriticalStrike, 0.6f));
            Weights("priest_holy", ClassArchetype.Priest, CombatRole.Healer, ArmorWeight.Cloth, (StatId.Intellect, 1.0f), (StatId.Spirit, 0.8f), (StatId.SpellPower, 0.9f), (StatId.Haste, 0.4f));
            Weights("hunter_marksman", ClassArchetype.Hunter, CombatRole.RangedDps, ArmorWeight.Mail, (StatId.Agility, 1.0f), (StatId.AttackPower, 0.5f), (StatId.CriticalStrike, 0.7f), (StatId.Haste, 0.5f));
            Weights("rogue_assassin", ClassArchetype.Rogue, CombatRole.MeleeDps, ArmorWeight.Leather, (StatId.Agility, 1.0f), (StatId.AttackPower, 0.5f), (StatId.CriticalStrike, 0.6f), (StatId.Mastery, 0.6f));
            Weights("undead_warrior_ravager", ClassArchetype.UndeadWarrior, CombatRole.MeleeDps, ArmorWeight.Mail, (StatId.Strength, 1.0f), (StatId.AttackPower, 0.5f), (StatId.CriticalStrike, 0.6f), (StatId.Stamina, 0.3f));
            Weights("undead_mage_necromancer", ClassArchetype.UndeadMage, CombatRole.CasterDps, ArmorWeight.Cloth, (StatId.Intellect, 1.0f), (StatId.SpellPower, 0.9f), (StatId.Mastery, 0.6f));
            Weights("elite_guard_sentinel", ClassArchetype.SovereignEliteGuard, CombatRole.Tank, ArmorWeight.Plate, (StatId.Stamina, 1.0f), (StatId.Armor, 0.7f), (StatId.Block, 0.8f), (StatId.Strength, 0.4f));
            AssetDatabase.SaveAssets();
            return "sets 9, weights 10";
        }
    }
}
