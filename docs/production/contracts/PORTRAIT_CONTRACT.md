# PORTRAIT_CONTRACT v1 — animowane portrety 3D (UI-03 ↔ CF/COD)

Status: **v1 · CP030 · obowiązuje od U09-CP030**. Właściciel kontraktu: Claude (renderer, UI). Dostawca modeli: Codex (Character Factory).
Zmiany kontraktu: nowa wersja pliku + wpis w `docs/production/decisions.json`; renderer akceptuje v1 do odwołania.

## 1. Zasada

Portret pokazuje **tę samą postać, która jest w świecie**: renderer klonuje aktora ze sceny (ten sam prefab, materiały, wyposażenie, aktualna poza Animatora) na izolowaną warstwę 31 i renderuje go własną kamerą do RenderTexture z puli (`Scripts/Runtime/UI/Portraits/PortraitStudio.cs`). Nie ma osobnego „modelu portretowego”; nie ma ręcznie malowanych zastępstw, jeśli istnieje model.

Kopia portretowa nie ma skryptów, kolizji, NavMesh, audio ani cząsteczek. Świat nigdy nie jest ruszany przez UI.

## 2. Identyfikacja (dostarcza runtime, nie model)

`PortraitIdentity` dodawany przy spawnie (`PartyRunner`):

| Pole | Źródło | Uwagi |
|---|---|---|
| `heroId` | `HeroProfile.name` (bohater) / `unitId` (wróg, boss) | stabilne między walkami |
| `family` | Hero / Boss / Creature | Boss: większy zapas nad głową |
| `sourcePrefab` | prefab użyty do spawnu | do diagnostyki i przyszłej puli |
| `scale` | `skin.scale` | skala świata |
| `headPath` | **opcjonalne** — ścieżka kości głowy, gdy Avatar jej nie mapuje | np. `Armature/Hips/Spine/Chest/Neck/Head` |
| `blinkShape` | **opcjonalne** — nazwa blendshape mrugania | mruganie tylko gdy istnieje |
| `headroom` | metry nad głową | korona, hełm, rogi |

## 3. Wymagania wobec modelu (Codex)

Model postaci jest **zgodny z portretem**, gdy:

1. **Rig**: Humanoid Avatar z poprawnie zmapowanymi `Head` i `Neck`. Jeśli Generic → wypełnij `headPath` w prefabie (komponent `PortraitIdentity` na korzeniu prefabu jest dozwolony i ma pierwszeństwo przed wartościami spawnu tylko dla pól opcjonalnych).
2. **Szczęka**: opcjonalna kość `Jaw` zmapowana w Avatarze → renderer otwiera ją proporcjonalnie do głośności klipu. Bez szczęki renderer kiwa głową (prototyp, **nie lip-sync**).
3. **Oczy**: opcjonalne kości `LeftEye`/`RightEye` w Avatarze (zarezerwowane na v2: spojrzenie na mówcę).
4. **Mruganie**: opcjonalny blendshape `Blink` lub `eyeBlink_L`/`eyeBlink_R` (ARKit). Nazwy wpisz w `blinkShape`.
5. **Idle**: kontroler Animatora z domyślnym stanem idle (oddech). Portret nie wymaga osobnych klipów; mimika (Hit/Speak) jest proceduralna w v1.
6. **Materiały**: URP Lit/Unlit, bez shaderów zależnych od świateł sceny głównej (portret ma własne trzy światła punktowe na warstwie 31). Tekstury twarzy min. 1024 px dla bohaterów.
7. **Skala i pivot**: metry, Y-up, przód +Z, pivot między stopami (AGENTS.md). Głowa bohatera 1,5–2,0 m nad pivotem; boss może być wyższy (`family = Boss`).
8. **Wyposażenie i fryzura**: osobne siatki (CHARACTER_GEOMETRY_STANDARD); hełm nie może zasłaniać twarzy w kadrze ¾ z przodu bez wariantu „hełm otwarty”.
9. **Rasa / płeć / twarz / włosy / broda / nakrycie głowy**: dane wariantu w prefabie lub ScriptableObject postaci; renderer ich nie interpretuje — pokazuje to, co założył runtime.

## 4. Zachowanie renderera (Claude)

| Stan | Wyzwalacz | Efekt v1 |
|---|---|---|
| Idle | zawsze | idle z Animatora + lekkie kołysanie głowy |
| Hit | spadek HP > 4% maks. w klatce | potrząśnięcie głową 0,4 s |
| Speaking | `VoiceDirector` gra linię tej postaci | szczęka ∝ głośność (jeśli jest) albo kiwanie głową |
| Death | HP = 0 | zamrożona poza, UI wyszarza ramkę |
| Hidden | panel ukryty / brak właściciela | kopia wyłączona, kamera wyłączona (0 renderów) |

Budżet: kamera portretu bez post-processingu, cieni i depth/opaque texture; Normal = co 2. klatkę, High (mówca, zaznaczony) = co klatkę, Low = co 4.; jeden rig na aktora, współdzielony przez wszystkie panele; RenderTexture wraca do puli.

## 5. Fallback

Brak aktora / prefab bez rendererów → ramka z inicjałami (`DsPortrait` fallback). Brak głowy → kadr z bounds (górne 9% wysokości). Brak Animatora → poza spoczynkowa + kołysanie.

## 6. Odbiór (bramka)

Postać od Codexa przechodzi `ds-character-integration-gate` + test portretu: zrzut ramki drużyny i Talking Head z gry (1080p i 1440p), widoczna twarz, brak przenikania hełmu/włosów, idle działa, brak błędów konsoli. TECH_PASS ≠ ACCEPT_ART (tylko właściciel).

## 7. Uzgodnienie z Codexem (CF-02, U09-CF CP004)

Strona modeli: `docs/production/contracts/CF_PORTRAIT_CP004.md` w klonie Codexa (VisualIdentity v1, IdentityBinding, CharacterAppearance v1, BasePerformance, PortraitBlink). Oba dokumenty są zgodne; ustalenia dla integracji w CP031+:

- HeroId pochodzi z symulacji (trwały), nie ze ścieżki ani nazwy obiektu; renderer przepisuje go do `PortraitIdentity.heroId` przed klonowaniem i odtwarza kopię po zmianie wyglądu (VisualIdentity → IdentityBinding na instancji świata).
- Oczy: `Eye_L`/`Eye_R` jako dzieci głowy (obrót względem pozycji spoczynkowej) — renderer v1 ich nie rusza.
- Mruganie: blendshape `Blink` na LOD0 przez `PortraitBlink.Sample(seconds)` przechowywany poza klonem; brak kanału = brak mrugania. Bez BakeMesh w pętli.
- Szczęka, visemy i mimika wyłączone do osobnej walidacji. Renderer w stanie Speaking dla modeli bez zmapowanej szczęki stosuje wyłącznie kiwnięcie głowy (nie lip-sync); na żądanie właściciela może je wyłączyć.
- Kadr zbliżenia (propozycja Codexa, skala 1): środek 0,165 m poniżej ciemienia, wysokość kadru 0,48 m (ork) / 0,53 m (trollka); wysokie nakrycia głowy — osobny margines (`headroom`).
- Modele orka i trollki: NEEDS REPAIR, bez integracji z main do akceptacji właściciela (ART-004).
