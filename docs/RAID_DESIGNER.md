# Raid Designer · fundament danych (U05D, RAID-DESIGN: PLANNED)

Status: **projekt i model danych**. Edytora raidów jeszcze nie ma i nic tu nie jest grywalne. Raid buduje się tymi samymi danymi Architekta co loch: `DungeonLayout` z `instanceType = Raid`. Nie powstaje osobny system.

## Co już istnieje w danych (U05)

| Element | Gdzie | Rola w raidzie |
|---|---|---|
| `InstanceType.Raid` | `DungeonLayout.instanceType` | Rozróżnia raid od lochu w domenie władcy i w zapisie. |
| `partySize` | `DungeonLayout` | 5 dla lochu; raid ustawia 10, 20 albo 25. Walidator i symulacja odczytują tę wartość. |
| `RaidWing` | `DungeonLayout.wings` | Skrzydło raidu: lista pomieszczeń otwieranych jako osobny etap (np. „zachodnie skrzydło”). |
| `ProgressionNode.bossIds` (kilka) | graf progresji | Rada bossów: kilku bossów w jednym starciu z jednym warunkiem ukończenia. |
| `BossDefinition.phases`, `mechanicBudget` | katalog | Fazy (próg HP, czas, zdarzenie) i limit mechanik. W raidzie budżet rośnie z rozmiarem grupy. |
| `DifficultyOffer` (Normal, Heroic, Mythic) | `DungeonLayout.difficulties` | D-010 HYBRID: władca odblokowuje i wystawia poziomy trudności. |
| `LootAssignment` | `DungeonLayout.loot` | Tabela łupów przypisana do węzła (boss, skarb, koniec skrzydła). |
| `PassageLock` + `Condition` | graf progresji | Bramy między skrzydłami, skróty po pokonaniu bossa, mechanizmy. |

## Zasady projektowe raidu

1. **Skrzydła zamiast jednej długiej ścieżki.** Każde skrzydło ma własny węzeł końcowy i może mieć osobny zapis postępu w tygodniu.
2. **Skróty po zwycięstwie.** Blokada `NodeDone(boss)` otwiera powrót do wejścia, żeby wipe nie oznaczał ponownego przejścia całego skrzydła (wzorzec użyty już w nekropolii: k3↔c7).
3. **Rady i starcia wielofazowe.** Kilku bossów w jednym węźle i fazy z progami. Budżet mechanik liczony łącznie dla starcia, a nie per boss.
4. **Role grupy.** Starcie deklaruje wymagania ról: tanki, leczący, przerywanie, rozproszenie. Walidator ostrzega, jeśli starcie wymaga więcej ról niż przewiduje `partySize`.
5. **Czytelność z kamery strategicznej.** Arena raidu ma promień co najmniej 6 pól, galerie posiłków i wyraźne strefy mechanik na podłodze (runy, kanały dusz).
6. **Nagrody wynikają z ryzyka.** Wyższa trudność zwiększa łupy i reputację władcy, ale też zagrożenie (`ThreatStage`) i szansę interwencji postaci legendarnych.

## Kolejne kroki (poza U05)

- Walidator raidu: wymagania ról, budżet mechanik rady, osiągalność skrzydeł niezależnie od siebie, limity czasu zapisu postępu.
- Symulacja grupy 10/20/25 w `PartyRunner` (formacje, rozdzielanie na skrzydła).
- Edytor skrzydeł w trybie przygotowania: kolorowanie pomieszczeń skrzydłami, przypisanie łupów do bossów.
- Pierwszy raid testowy: Domena Popielnego Dzwonu, dwa skrzydła i rada „Pan Kości + Matka Zarazy”.
