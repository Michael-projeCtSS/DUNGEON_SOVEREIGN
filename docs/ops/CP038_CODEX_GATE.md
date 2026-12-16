# U09-CP038 · Bramka integracji Fabryki Postaci (Codex) — suchy przebieg

Data: 16.12.2026 · wykonał: Claude (integracja `main`) · drzewo Codexa (`DS_CF_U09`) tylko czytane, niczego w nim nie zmieniono.

## Stan wejścia
| | |
|---|---|
| Ostatni checkpoint Codexa w Git | `codex/u09-cf-cp004` @ **dae190f** (U09-CF CP004, 15.12.2026; kolejka integracji miała nieaktualny hash d1483b9 – poprawione) |
| Praca bieżąca Codexa | gałąź `codex/u09-cf-cp005` = `main` z CP032 + niezacommitowane pliki (CFTravel, Prefabs/Characters/Travel, AtlasReview/BaseReview) – **nie jest pakietem**, nie oceniano |
| Bramka właściciela (ART-004) | brak: CF-01 NEEDS REPAIR (ubiór zespolony z ciałem), Codex CP004: „bez ACCEPT_ART” |
| Węzeł grafu | INT-01 zależy od CF-04 (PLANNED) → **BLOCKED** |

## Wyniki bramki technicznej (na kopii referencji `refs/gate/codex-cf-cp004`, bez merge do `main`)
| Kontrola | Wynik |
|---|---|
| Zakres plików i prywatność (`tools/ops/check_branch_scope.py CODEX … --base main`) | **29 plików, 0 FAIL, 0 WARN** |
| Kolizje nazw klas (BasePerformance, BaseTrial, IdentityBinding, VisualIdentity, AtlasReview, BaseReview, IdentityTests) | 0 – żadna nie istnieje na `main` |
| Dryf API, od którego zależy kod Codexa (`CharacterAppearance.CurrentVersion`, `BodySex`, `EquipmentSlot`, `faceVariant`, `bodyVariantId`) | bez zmian: `Scripts/Runtime/Characters` identyczne w bazie (4657bdd, CP027) i na `main` (CP037) |
| Konflikty scalenia (`git merge-tree main refs/gate/codex-cf-cp004`) | **4**: `tools/local_ai/gpu_guard.py` oraz 3 lustra `ds-visual-review/SKILL.md` |
| Kompilacja / testy Unity kodu Codexa na `main` | **NOT RUN** – wymaga scalenia (jedna instancja Unity; integracja dopiero po bramce właściciela) |
| Weryfikacja w grze (skala, sylwetka, chwyt, stopy, root motion 1×, NavMesh, zdarzenia walki, portret, LOD, 5/20/40) | **NOT RUN** – gałąź CP004 nie zawiera prefabów postaci gotowych do sceny (modele Meshy lokalne u Codexa) |

## Plan rozwiązania konfliktów (przy właściwej integracji)
- `gpu_guard.py`: wziąć wersję `main` – jest nadzbiorem (blokada wspólna + lokalne blokady `DUNGEON_SOVEREIGN`, `DS_CF_U09`, `DS_OPS_CLEANUP`, `DS_INTEGRATION`); wersja Codexa obejmuje tylko dwa klony.
- `ds-visual-review/SKILL.md`: połączyć obie sekcje (main: „Checkpoint evidence” + „Related”; Codex: „Character Factory regression”), edycja w `skills/`, potem `python tools/sync-skills.py`.

## Co odblokowuje integrację
1. Checkpoint Codexa CP005 w Git ze scaleniem `origin/main` w jego gałęzi (rozwiązuje też powyższe konflikty po jego stronie).
2. Pakiet CF-04 wg skilla `ds-character-integration-gate` (kategoria, skala/osie, Avatar, LOD, sloty, materiały, GUID, mapa klipów, licencja, znane wady, pola portretu).
3. Jawna akceptacja właściciela modelu (ART-004, druga bramka) – TECH_PASS ≠ ACCEPT_ART.
