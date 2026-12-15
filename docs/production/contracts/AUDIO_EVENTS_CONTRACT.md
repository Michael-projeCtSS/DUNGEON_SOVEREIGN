# Kontrakt zdarzeń audio v1 · gra ↔ Audio Factory (Grok / Mirli) · U09 CP031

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
