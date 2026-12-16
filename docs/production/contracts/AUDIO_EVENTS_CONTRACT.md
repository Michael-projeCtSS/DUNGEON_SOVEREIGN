# Kontrakt zdarzeń audio v1.1 · gra ↔ Audio Factory (Grok / Mirli) · U09 CP031 → CP032

Dla: Grok (produkcja dźwięku w Mirli), Claude (odtwarzanie w grze). Węzły: COM-01 (kontrakty zdarzeń walki), AUD-04 (mikser i budżet), nowe AUD-07 (SFX Event Director, Claude) i AUD-08 (pierwsza partia SFX, Grok).

## 1. Architektura (bez drugiego systemu audio)
- Istnieje: `Audio/AudioBuses.cs` (szyny **Music, Dialogue, Sfx, Ambient** w dB + headroom), `MusicDirector` (muzyka eksploracji/walki, ducking), `Voice/VoiceDirector` (kwestie mówione, Talking Head). Nie zmieniamy ich ról.
- Dochodzi jeden element: **SfxDirector** (Claude, AUD-07) – most zdarzeń `CombatSim` → klucz efektu, ten sam wzorzec co `VoiceDirector` (zdarzenie z symulacji, nie z animacji ani z UI), plus **SfxBank** (ScriptableObject: klucz → warianty klipów). Kroki (Footstep) i strefy ambientu zgłasza warstwa widoku (ruch aktora, wejście do pomieszczenia).
- Grok dostarcza wyłącznie pliki + metadane. Nie edytuje kodu, scen, prefabów ani banków Unity.

## 2. Zdarzenia → klucze efektów
Nazwy GD dopasowane do `CombatEventKind` (`Combat/CombatSim.cs`). `<x>` = wariant wynikający z danych gry.

| Zdarzenie GD | Źródło w grze | Klucz | Wartości `<x>` |
|---|---|---|---|
| WeaponSwing | `Attack` (źródło w zwarciu, przed trafieniem) | `sfx.weapon.swing.<w>` | sword, axe, mace, dagger, greatsword, polearm, staff, fist, claw (stwory) |
| WeaponImpact | `Attack` z obrażeniami | `sfx.weapon.impact.<m>` | metal (płyta/kolczuga), leather, flesh, bone (nieumarli) |
| ShieldBlock | `Blocked` | `sfx.shield.block` | — |
| Strzał | `Attack` łowcy | `sfx.bow.release`, `sfx.arrow.impact` | — |
| SpellCast | `Cast` (początek rzucania) | `sfx.spell.cast.<s>` | frost, fire, arcane, shadow, holy, nature |
| SpellImpact | `Ability` / `MechanicHit` | `sfx.spell.impact.<s>` | jak wyżej |
| Przerwanie | `Interrupt` | `sfx.spell.interrupt` | — |
| Heal | `Heal` | `sfx.heal.<s>` | holy, nature |
| Telegraf | `Telegraph` | `sfx.telegraph.warn` | — (czytelność > estetyka) |
| Footstep | widok: cykl chodu aktora | `sfx.foot.<b>.stone` | heavy (płyta, troll, boss), light (skóra/tkanina), bone (szkielety) |
| CreatureVocal | widok + `Attack`/`Death` wroga | `sfx.creature.<f>.<a>` | f: skeleton, ghoul, wraith, beast; a: aggro, pain, death |
| Death | `Death` | `sfx.death.fall.<b>` (+ vocal stwora) | heavy, light |
| BossEncounterStart | start walki z bossem | `sfx.stinger.boss_start` | — |
| BossEncounterEnd | `Victory` / `Wipe` | `sfx.stinger.victory`, `sfx.stinger.wipe` | — |
| Faza / szał / przywołanie | `Phase`, `Enrage`, `Summon` | `sfx.boss.phase`, `sfx.boss.enrage`, `sfx.summon.rise` | — |
| AmbientZone | widok: aktywne pomieszczenie | `amb.necropolis.<z>` (pętla) + `amb.oneshot.<o>` | z: gate, throne, bridge, rotunda, crypt; o: drip, chain, wind, bones |
| UI | DsHud | `ui.click`, `ui.confirm`, `ui.error`, `ui.lord_intervene` | — |

Szkoła zaklęć ze specjalizacji (`Combat/HeroClasses.cs`): mage_frost→frost, mage_fire→fire, mage_arcane→arcane, warlock_*/priest_shade→shadow, priest_devotion/paladin_*→holy, shaman_*/druid_*→nature; boss nekropolii→shadow.

## 3. Pierwsza partia (AUD-08, priorytet od góry)
1. `sfx.weapon.swing.{sword,axe,mace,dagger,staff,claw}` · 2. `sfx.weapon.impact.{metal,flesh,bone}` · 3. `sfx.shield.block` · 4. `sfx.spell.cast.{frost,fire,shadow,holy,nature}` · 5. `sfx.spell.impact.{frost,fire,shadow,holy,nature}` · 6. `sfx.heal.{holy,nature}` · 7. `sfx.spell.interrupt`, `sfx.telegraph.warn` · 8. `sfx.bow.release`, `sfx.arrow.impact` · 9. `sfx.creature.skeleton.{aggro,pain,death}` · 10. `sfx.death.fall.{heavy,light}` · 11. `sfx.stinger.{boss_start,victory,wipe}`, `sfx.boss.{phase,enrage}`, `sfx.summon.rise` · 12. `sfx.foot.{heavy,light,bone}.stone` · 13. `amb.necropolis.throne` (pętla) + `amb.oneshot.{drip,chain}`.
Warianty: ≥ 4 dla kroków, ≥ 3 dla zamachów, trafień i bloków, ≥ 2 dla pozostałych.

## 4. Format i ograniczenia
- WAV PCM 48 kHz, 16 lub 24 bit. **Mono** dla efektów pozycjonowanych (broń, zaklęcia, kroki, stwory, śmierć); **stereo** dla pętli ambientu, stingerów i UI.
- Szczyt ≤ −1 dBFS (true peak). Głośność krótkoterminowa: efekty walki ok. −18 LUFS, UI ok. −22 LUFS, pętle ambientu ok. −28 LUFS.
- Cisza przed atakiem ≤ 5 ms (efekt startuje w klatce zdarzenia); wybrzmienie kończy się fade-outem, bez obcięcia.
- Długości: zamach 0,15–0,4 s · trafienie 0,1–0,5 s · blok 0,2–0,5 s · rzucanie 0,4–1,2 s · trafienie zaklęcia 0,3–1,0 s · leczenie 0,5–1,5 s · krok 0,08–0,25 s · głos stwora 0,3–1,5 s · upadek 0,5–2 s · stinger 2–6 s · UI ≤ 0,3 s · pętla ambientu 30–90 s, bezszwowa (pętla sprawdzona na styku).
- Bez muzyki, mowy i rozpoznawalnych cudzych motywów w efektach; brak sampli z serwisów zewnętrznych.

## 5. Budżet odtwarzania (SfxDirector)
Jednoczesne głosy na klucz: kroki 10, zamach 6, trafienie 8, zaklęcia 6, pozostałe 3; łącznie 32 na szynie Sfx. Minimalny odstęp ponownego wyzwolenia tego samego klucza z tego samego źródła 60 ms. Priorytet przy przepełnieniu: telegraf/boss > zaklęcia i leczenie > broń > stwory > kroki. Warianty losowane bez powtórzenia ostatniego (ShuffleBag), ±2 półtony i ±1,5 dB jitter dla kroków i broni. Efekty 3D: min. 2 m, maks. 35 m (kamera strategiczna 12–60 m).

## 6. Dostawa i weryfikacja
- Pliki: `audio/factory/SOURCE/<klucz>/<klucz>__v<NN>.wav` (gitignorowane, poza publicznym repo). Arkusz odsłuchu: `audio/factory/REVIEW/`.
- Metadane: jedna linia na plik w `audio/factory/metadata/assets.jsonl` wg `asset.schema.json` + pola `variant`, `duration_s`, `channels`, `sample_rate`, `peak_dbfs`, `lufs`, `prompt`, `seed`, `model`, `gpu_job` (tag z `gpu_guard hold`), `audition` (notatka Groka z odsłuchu; odsłuch właściciela osobno).
- GPU: każdy render Mirli w czasie `python tools/local_ai/gpu_guard.py hold mirli <partia> <min>`.
- Integracja (Claude): bramka techniczna (format, kanały, długość, szczyt, cisza na starcie, sha256) → kopia do `Assets/DungeonSovereign/Audio/Sfx/Local/` (gitignorowane jak `Voice/Local`) → SfxBank → test w grze (nagranie 1× z dźwiękiem). Do gry wchodzi tylko materiał z PASS bramki i notatką odsłuchu Groka; status w grze ART_REVIEW do odsłuchu właściciela. ACCEPT_ART nadaje wyłącznie właściciel.
- Licencja: render lokalny Mirli; w metadanych model i jego licencja. Publikacja plików poza repo gry (Release/raport) dopiero po decyzji właściciela.

## 7. Wersja 1.1 (U09 CP032, Claude) · co obowiązuje od teraz
SfxDirector (AUD-07) działa w grze: `Scripts/Runtime/Audio/Sfx/` (SfxDirectorCore = mapowanie zdarzeń i budżet, testowane w EditMode; SfxDirector = pula 32 źródeł; SfxBank `Resources/Audio/SFX_Necropolis`). Bramka techniczna: `tools/audio/sfx_gate.py` → `reports/U09/data/sfx_gate_cp032.json`; mapa plik → klucz: `tools/audio/sfx_bank_map.json`.

### 7.1 Okno preferowane i limit bezwzględny
Okno z §4 to **okno preferowane** (cel produkcji). Plik dłuższy, który jest jednym zdarzeniem z naturalnym wybrzmieniem (przerwa w obwiedni ≤ 50 ms, fade-out), przechodzi bramkę do **limitu bezwzględnego**; powyżej limitu FAIL bez względu na uzasadnienie.

| Rodzina | Preferowane (s) | Limit bezwzględny (s) |
|---|---|---|
| zamach (swing) | 0,15–0,4 | 0,6 |
| trafienie (impact) | 0,1–0,5 | 0,8 |
| blok | 0,2–0,5 | 0,7 |
| rzucanie (cast) | 0,4–1,2 | 1,6 |
| trafienie zaklęcia | 0,3–1,0 | 1,4 |
| leczenie / osłona / skupienie | 0,5–1,5 | 2,0 |
| krok | 0,08–0,25 | 0,35 |
| głos stwora | 0,3–1,5 | 2,0 |
| śmierć / upadek | 0,5–2,0 | 2,5 |
| stinger | 2–6 | 8 |
| UI | 0,03–0,3 | 0,5 |
| krótkie (taunt, przerwanie, telegraf) | 0,1–0,6 | 1,0 |

Pętle ambientu: 30–90 s preferowane; 15–20 s dopuszczalne **tylko** z potwierdzoną bezszwową pętlą (styk sprawdzony, zapis w metadanych `loop_verified: true`).

### 7.2 Decyzje dla `DURATION_EXCEPTIONS.md` (DS_AUDIO_FACTORY, LISTENING_QA: NOT_RUN)
- PRZYJĘTE w limicie bezwzględnym (jedno zdarzenie, naturalny ogon): zamach sztyletu 0,13 s, pazur 0,42–0,45 s, ciężkie trafienia 0,51–0,6 s, łuk 0,75 s, rzucanie cienia 0,40 s, leczenie świętym światłem 1,6 s, modlitwa skupienia 0,35–0,38 s, okrzyk szkieleta 0,29 s.
- ODRZUCONE (powyżej limitu): krok po ziemi 0,65 s (krok ≤ 0,35 s), atak stwora do 1,2 s jako `sfx.weapon.swing.claw` (≤ 0,6 s; dłuższe warianty mogą trafić do `sfx.creature.<f>.aggro`), rzucanie arkany 1,4 s jako cast (≤ 1,6 s mieści się, ale preferowane 0,4–1,2 s – prośba o wariant ≤ 1,2 s), `SFX_BOSS_BONE_SPEAR_HIT_R02` 0,86 s (trafienie ≤ 0,8 s, jedyny FAIL partii CP032).
- Ambient korytarza / krypty 15,9–19 s: wstrzymane do weryfikacji pętli (§7.1).

### 7.3 Klucze używane przez grę (CP032) · liczba plików PASS w banku
Nowe klucze względem v1: `sfx.weapon.swing.heavy`, `sfx.weapon.impact.bone`, `sfx.heal.ward` (Pancerz wiary), `sfx.heal.focus` (Modlitwa skupienia), `sfx.tank.taunt`, `sfx.boss.bone_spear` + `sfx.boss.bone_spear.hit` (Kościana włócznia), `sfx.creature.skeleton.pain`, `sfx.creature.skeleton.aggro`, `sfx.death.boss`, `sfx.encounter.start`, `sfx.encounter.ready`.

| Klucz | Plików |
|---|---|
| `sfx.boss.bone_spear` | 2 |
| `sfx.boss.bone_spear.hit` | 2 |
| `sfx.bow.release` | 2 |
| `sfx.creature.skeleton.aggro` | 1 |
| `sfx.creature.skeleton.pain` | 1 |
| `sfx.death.boss` | 2 |
| `sfx.death.fall.heavy` | 3 |
| `sfx.death.fall.light` | 3 |
| `sfx.encounter.ready` | 1 |
| `sfx.encounter.start` | 1 |
| `sfx.foot.heavy.stone` | 2 |
| `sfx.foot.light.stone` | 1 |
| `sfx.heal.focus` | 2 |
| `sfx.heal.holy` | 2 |
| `sfx.heal.ward` | 2 |
| `sfx.shield.block` | 3 |
| `sfx.spell.cast.fire` | 1 |
| `sfx.spell.cast.frost` | 1 |
| `sfx.spell.cast.shadow` | 2 |
| `sfx.spell.impact.fire` | 2 |
| `sfx.spell.interrupt` | 2 |
| `sfx.tank.taunt` | 2 |
| `sfx.weapon.impact.bone` | 3 |
| `sfx.weapon.impact.metal` | 5 |
| `sfx.weapon.swing.claw` | 3 |
| `sfx.weapon.swing.dagger` | 1 |
| `sfx.weapon.swing.heavy` | 3 |
| `sfx.weapon.swing.sword` | 3 |

Mapowanie zdarzeń (źródło prawdy: `SfxDirectorCore.Map`): Attack drużyny → zamach wg roli + trafienie na celu (kość dla nieumarłych); Attack bossa „Kościana włócznia” → `sfx.boss.bone_spear` + `.hit`; trafienie w tanka → `sfx.shield.block`; Cast → shadow (loch) / focus / holy (leczący) / fire; Telegraph wroga z obrażeniami → `sfx.telegraph.warn` (od CP034; dopóki partia 2 go nie dostarczy, `SfxDirectorCore.Fallback` gra `sfx.spell.cast.shadow`, a brak liczy audyt); Heal → `sfx.heal.holy`; udane przerwanie („przerywa:”) → `sfx.spell.interrupt`; Defensive leczącego → `sfx.heal.ward`, pozostałe → `sfx.shield.block`; Taunt → `sfx.tank.taunt`; Summon → `sfx.creature.skeleton.aggro`; Death → `sfx.death.boss` / ból szkieleta + upadek lekki / upadek ciężki (tank) lub lekki. Kroki z dystansu aktora (krok co 1,5 m ciężki, 1,2 m lekki).

Brakujące klucze (prośba do Groka, AUD-08 partia 2 – dostarczone w AUDIO-CP035, w grze od CP038, zob. 7.3c): `sfx.telegraph.warn`, `sfx.stinger.{boss_start,victory,wipe}`, `sfx.boss.{phase,enrage}`, `sfx.summon.rise`, `sfx.foot.bone.stone`, `sfx.weapon.impact.flesh`, `sfx.arrow.impact`, wariant `sfx.boss.bone_spear.hit` ≤ 0,8 s, pętla `amb.necropolis.throne` 30–90 s.

### 7.3a Miks walki V2 (CP034)
Pomiar CP032 (`reports/U09/data/sfx_mix_audit_cp032.json`): 17 z 19 sygnałów kluczowych zamaskowanych (mediana −5,7 dB względem reszty miksu), zamachy + trafienia 64% energii, szczyt +5 dBFS przed limiterem przez identyczne pliki startujące w tym samym ticku symulacji. Priorytety miksu (źródło prawdy: `SfxDirectorCore`):

| Poziom | Kategoria (priorytet) | Poziom V2 | Duck |
|---|---|---|---|
| 1 | ostrzeżenia bossa, przerwania, śmierć bossa, stingery, `sfx.boss.*` (PBoss) | +3 dB | – (wyzwalają duck) |
| 1 | głos (szyna Dialogue) | – | wyzwala duck −6 dB |
| 2 | zaklęcia i leczenie (PSpell) | czary drużyny −2 dB | nie |
| 3 | zamachy i trafienia (PWeapon), zamach bossa (PBoss) | −4 dB (blok −2 dB, zamach bossa 0 dB) | −8 dB pod ostrzeżeniem, −6 dB pod głosem |
| 4 | stwory i upadki (PCreature) | 0 dB | jak wyżej |
| 5 | kroki (PFoot) | −6 dB | jak wyżej |

Duck: atak 30 ms, trzymanie = długość ostrzeżenia (maks. 1 s), puszczenie 250 ms; działa też na dźwiękach już grających. Ten sam klucz w oknie 30 ms: najwyżej 2 starty, drugi 25 ms później. `SfxDirector.mixV2 = false` przywraca miks CP032. Przy nagraniu rdzeń‑cień z drugim miksem widzi te same zdarzenia, pliki i jitter (A/B z jednej walki). Wymagania wobec fabryki: pliki ostrzegawcze z wyraźnym atakiem w pierwszych 100 ms i krótkim ogonem; warianty ≥ 3 dla kluczy granych > 1/s.

### 7.3b Ambient sal (CP037, AUD-07)
- Warstwy pętli z Audio Factory (AUDIO-CP035): `amb.necropolis.throne` oraz `amb.necropolis.hall.{wind,drip,stone}` i `amb.necropolis.bridge.{wind,chain,water}` – rozszerzenie strefy `amb.necropolis.<z>` z tabeli 1.
- Format: WAV 48 kHz stereo, 15–90 s, szczyt ≤ −1 dBFS, RMS −45…−24 dBFS. Bramka: `tools/audio/amb_gate.py` → lokalnie `Audio/Ambience/Local/<key>.wav` (gitignore), bank `Resources/Audio/AMB_Necropolis.asset` (`tools/unity/u09/U09AmbienceBank.cs`, Streaming, Vorbis q0,6).
- Gra: `AmbienceDirector` gra profil aktywnej sali (`AmbienceProfiles`, nazwa sali z `NecropolisWorld`), przejście 2,5 s, −5 dB w trakcie walki, magistrala Ambient. Każda pętla gra na dwóch źródłach z nakładką 1,5 s o stałej mocy – szew pętli nie musi być idealny (bramka zgłasza go jako WARN).
- Odsłuch właściciela: NOT RUN.

### 7.3c Partia 2 SFX w grze (CP038)
- Dostarczone (AUDIO-CP035) i zmapowane na zdarzenia symulacji: `sfx.telegraph.warn` (Telegraph), `sfx.boss.phase` (Phase), `sfx.boss.enrage` (Enrage), `sfx.summon.rise` (Summon, na przyzwanej jednostce), `sfx.stinger.victory` / `sfx.stinger.wipe` (Victory / Wipe), `sfx.stinger.boss_start` (start walki z bossem), `sfx.arrow.impact` (trafienie łucznika), `sfx.weapon.impact.flesh` (trafienie w uzdrowiciela, maga, łucznika), `sfx.foot.bone.stone` (kroki nieumarłych poza bossem i elitą). `sfx.boss.bone_spear.hit`: S01 + R03 (R02 wycofany).
- Zamienniki przy braku pliku: summon.rise → skeleton.aggro, foot.bone → foot.light, impact.flesh → impact.metal, arrow.impact → impact.bone; stingery, faza i szał bez zamiennika (cisza).
- Bramka `sfx_gate.py --tag cp038`: 17/17 PASS. Sonda w grze (Król Śmierci 1×): każdy klucz poza `stinger.boss_start` (gra przed startem pomiaru – NOT MEASURED) i `stinger.victory` (walka zakończona Wipe) zagrany; brak w banku: 0. Odsłuch: NOT RUN.

### 7.4 Licencja i dystrybucja (decyzja CP032)
Metadane fabryki: `INTERNAL_PROTOTYPE_ONLY` (Stable Audio / ACE-Step przez Mirli; UI proceduralne – oryginalna synteza). Dlatego: pliki tylko lokalnie w `Audio/Sfx/Local/` (gitignorowane), wyłącznie do testów wewnętrznych; **publiczne nagrania i Release bez SFX** (wersja z głosem albo bez dźwięku). Wersja z SFX zostaje lokalnie do odsłuchu właściciela. Zmiana tego wymaga decyzji właściciela o licencji modeli. Odsłuch właściciela: NOT RUN.
