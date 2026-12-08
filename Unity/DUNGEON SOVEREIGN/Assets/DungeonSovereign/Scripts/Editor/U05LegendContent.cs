using System.Collections.Generic;
using System.IO;
using DungeonSovereign.Architect;
using DungeonSovereign.World;
using UnityEditor;
using UnityEngine;

namespace DungeonSovereign.EditorTools
{
    /// <summary>U05E: legendary character identities (working drafts, concepts not approved) and the Death King's domain,
    /// which owns a real Architect layout (the necropolis demo) saved as JSON.</summary>
    public static class U05LegendContent
    {
        public const string Root = "Assets/DungeonSovereign/Data/World/";

        static T Asset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); }
            return a;
        }

        static void L(string id, string archetype, string name, string race, string culture, string faction, string summary,
                      string[] personality, string[] goals, string[] beliefs, string[] gear, string[] abilities, int pol, int mil,
                      string visual, string boss = null, string domain = null)
        {
            var a = Asset<LegendaryCharacterDefinition>(Root + $"Legends/{id}.asset");
            a.id = id; a.archetype = archetype; a.workingName = name; a.raceId = race; a.cultureId = culture; a.factionId = faction;
            a.summary = summary; a.personality = new(personality); a.goals = new(goals); a.beliefs = new(beliefs);
            a.signatureEquipment = new(gear); a.signatureAbilities = new(abilities); a.politicalWeight = pol; a.militaryWeight = mil;
            a.visualIdentity = visual; a.bossDefinitionId = boss; a.domainId = domain; a.conceptApproved = false;
            EditorUtility.SetDirty(a);
        }

        public static string Build()
        {
            Directory.CreateDirectory(Root + "Legends"); Directory.CreateDirectory(Root + "Domains"); Directory.CreateDirectory(Root + "Layouts");
            AssetDatabase.Refresh();
            L("legend_death_king", "Król Śmierci", "Orthan Bezgłośny, Król Popielnego Dzwonu", "undead_human", "crypt", "ash_bell",
              "Dawny władca królestwa pogrzebowego, który wybił własny dzwon żałobny i zamknął w nim dusze poddanych. Rządzi nekropoliami pod ziemią i wysyła do świata żywych procesje umarłych.",
              new[] { "cierpliwy", "ceremonialny", "bezlitosny wobec zdrajców" }, new[] { "przywrócić królestwo pod znakiem dzwonu", "zebrać dusze wszystkich, którzy zginęli w jego lochach" },
              new[] { "śmierć to porządek", "każda dusza ma swoje miejsce w orszaku" },
              new[] { "korona-dzwon z pękniętego brązu", "buzdygan-dzwon na łańcuchu", "całun pogrzebowy" }, new[] { "dzwon żałobny (ogłuszenie)", "orszak umarłych", "przywołanie dusz" },
              9, 9, "Wysoka sylwetka szkieletowego króla w zielonkawym brązie, korona w kształcie pękniętego dzwonu, morski blask dusz, szeroki całun widoczny z góry. Bez mrozu, bez kolczastego hełmu, bez runicznego miecza.",
              "death_king", "domain_ash_bell");
            L("legend_exiled_hunter", "Wygnany Łowca", "Kaela Krucze Pióro", "human", "forest_temple", "outcasts",
              "Łowczyni wygnana przez własny lud po polowaniu na świętą bestię. Tropi potwory lochów na zlecenie gildii i własnej zemsty.",
              new[] { "samotna", "uparta", "lojalna wobec nielicznych" }, new[] { "odzyskać imię", "upolować bestię, która zabiła jej sforę" }, new[] { "każda bestia ma słaby punkt" },
              new[] { "łuk z żuchwy olbrzymiej bestii", "płaszcz z kruczych piór" }, new[] { "strzał w słaby punkt", "znaczenie zwierzyny", "ucieczka w pióra" },
              4, 7, "Smukła, zmęczona sylwetka w warstwach skór i kruczym płaszczu, duży łuk z kości. Bez bliźniaczych ostrzy, bez opaski na oczach, bez skrzydeł i rogów.");
            L("legend_warrior_king", "Król Wojownik", "Haldor z Vessmarku", "human", "abandoned_city", "vessmark",
              "Stary król ludzi, który przeżył upadek własnej stolicy i prowadzi wyprawy, aby odzyskać ziemie zabrane przez władców lochów.",
              new[] { "honorowy", "uparty", "zmęczony wojną" }, new[] { "odbić stolicę", "zjednoczyć rozbite rody" }, new[] { "król walczy w pierwszym szeregu" },
              new[] { "szeroki dwuręczny miecz", "żelazna korona wspawana w hełm", "niebieski tabard ze znakiem dzwonu" }, new[] { "okrzyk króla", "przełamanie szyku" },
              8, 8, "Szeroki, przygarbiony wojownik w poobijanej płycie i futrze, korona zespolona z hełmem. Bez lwich naramienników i bez bliźniaczych mieczy.");
            L("legend_elemental_chief", "Wódz Żywiołów", "Grombrak Skalna Burza", "stone_giant", "volcanic_forge", "elemental_clans",
              "Wódz o skórze z kamienia i magmy, który rozmawia z burzą i ziemią. Prowadzi klany żywiołów przeciw tym, którzy drążą góry.",
              new[] { "gwałtowny", "dumny" }, new[] { "zatrzymać kopanie lochów pod świętymi górami" }, new[] { "góra pamięta" },
              new[] { "kostur z krążącymi głazami", "płaszcz z chmur burzowych" }, new[] { "wstrząs ziemi", "piorunowy płaszcz" },
              6, 8, "Masywna sylwetka z pęknięciami magmy i burzową peleryną. Nie ork, bez młota i wilka.");
            L("legend_archdruid", "Pradawny Arcydruid", "Ylvar Korzeń Świata", "treant_human", "forest_temple", "green_circle",
              "Starzec na wpół drzewo, który pamięta czasy przed królestwami. Rośnie przez korzenie pod lochami i wie, co dzieje się w każdej sali.",
              new[] { "spokojny", "nieprzenikniony" }, new[] { "zachować równowagę między lochami a lasem" }, new[] { "wszystko wraca do korzeni" },
              new[] { "kostur z żywego korzenia z ziarnem światła", "korona z grzybów" }, new[] { "korzenie oplatające", "wiosna (leczenie)" },
              7, 5, "Sylwetka przechodząca w korzenie, broda z mchu, korona grzybów i ptaków. Bez poroża i bez sowy.");
            L("legend_tribal_chief", "Wielki Wódz Plemion", "Ulgar Siwy Szczyt", "highland_giant", "orc_fortress", "highland_tribes",
              "Stary olbrzym z wyżyn, który łączy plemiona przysięgą przy totemie i rozstrzyga ich spory.",
              new[] { "mądry", "powolny w gniewie" }, new[] { "utrzymać pokój plemion", "ukarać władców lochów porywających ludzi z wiosek" }, new[] { "przysięga przy totemie jest święta" },
              new[] { "kostur-totem", "płaszcz z wielu skór", "naszyjnik z rzeźbionych kamieni" }, new[] { "zew plemion", "uderzenie totemem" },
              8, 6, "Siwy olbrzym z niebieskimi malowidłami na twarzy i białą brodą w warkoczach. Bez rogów i bez cech byka.");
            L("legend_forsaken_queen", "Królowa Opuszczonych", "Mirela z Porcelanowej Maski", "undead_human", "abandoned_city", "the_forsaken",
              "Nieumarła królowa miasta umarłych, które odrzuciło zarówno żywych, jak i Króla Śmierci. Gra o własną niezależność.",
              new[] { "wyrafinowana", "nieufna", "pamiętliwa" }, new[] { "wolność swojego ludu od każdego władcy" }, new[] { "zdrada jest walutą" },
              new[] { "berło-kandelabr", "porcelanowa maska", "korona z czarnych cierni i pereł" }, new[] { "dworska klątwa", "świece żałobne" },
              9, 6, "Smukła królowa w podartej dworskiej sukni z wysokim koronkowym kołnierzem i półmaską z porcelany. Bez kaptura, bez łuku, nie elfka.");
            L("legend_archmage", "Wielki Arcymag", "Teodric Gwiezdny Zegar", "human", "elf_palace", "orrery_order",
              "Najstarszy z magów zakonu astronomów. Liczy ruchy gwiazd, by przewidzieć, gdzie powstanie następny loch.",
              new[] { "roztargniony", "genialny", "chłodny" }, new[] { "zamknąć szczeliny magii pod lochami" }, new[] { "gwiazdy nie kłamią" },
              new[] { "kostur z mosiężnym planetarium", "szaty haftowane w mapy nieba" }, new[] { "zatrzymanie czasu", "deszcz gwiazd" },
              7, 7, "Stary mag w granatowych szatach z mapami nieba, wokół krążą małe planety światła.");

            var cat = U05ArchitectContent.Load();
            var necro = ArchitectDemoLayouts.Necropolis(cat);
            necro.ownerLordId = "legend_death_king";
            var layoutPath = Root + "Layouts/demo_necropolis.json";
            File.WriteAllText(layoutPath, DungeonSave.ToJson(necro));
            AssetDatabase.ImportAsset(layoutPath);
            var d = Asset<DomainDefinition>(Root + "Domains/domain_ash_bell.asset");
            d.id = "domain_ash_bell"; d.displayName = "Domena Popielnego Dzwonu"; d.lordCharacterId = "legend_death_king"; d.cultureId = "crypt";
            d.description = "Podziemne nekropolie Króla Śmierci. Lochy i rajdy budowane tymi samymi danymi Architekta co lochy gracza.";
            d.layouts = new List<TextAsset> { AssetDatabase.LoadAssetAtPath<TextAsset>(layoutPath) };
            d.unitFamilies = new() { "undead", "cult" };
            d.uniqueRoomTemplates = new() { "throne_room" };
            d.uniqueSynergies = new() { "necromantic_complex", "soul_channel" };
            d.research = new() { "necromancy_mastery", "soul_channeling" };
            d.subordinateBosses = new() { "bone_lord", "plague_mother" };
            d.resources = new() { "souls", "bone", "gold" };
            EditorUtility.SetDirty(d);
            AssetDatabase.SaveAssets();
            return $"legends=8 domain={d.id} layout={layoutPath}";
        }
    }
}
