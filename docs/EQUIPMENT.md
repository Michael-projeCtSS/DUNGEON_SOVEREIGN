# Wyposażenie (U07F)

Bazowa anatomia, wyposażenie i tożsamość postaci są rozdzielone. Elementy sztywne montuje `AttachmentSockets` (socket = dziecko kości Humanoid z offsetem, obrotem i skalą per ciało); elementy skinned (napierśniki, spodnie, buty, peleryny) pozostają osobnymi siatkami (PLANNED).

## Konwencje modeli (`tools/blender/u07_arms_kit.py`)
- broń i różdżki: środek chwytu w początku układu, ostrze/drzewce wzdłuż +Y w Unity;
- tarcze: środek pasów w początku, lico na +Z (od przedramienia), socket `ForearmLeft`;
- hełmy: początek w kości Head, przód +Z, socket `Head`;
- naramienniki: prawy modelowany, lewy jako lustrzany prefab `_L`, sockety `ShoulderRight/ShoulderLeft`.

## Dane
`EquipmentDefinition`: slot, `weaponKind`, `handedness`, `equipPoint`/`stowPoint`, `rarity`, `itemLevel`, `stats`, `setId`, `archetypes`. Zestawy `EquipmentSetDefinition` (9) mają listę `planned` i modele w `pieces`; wagi statystyk `StatWeightsDefinition` + `ItemScoring.BestInSlot` dla przyszłego loot/BiS.

## Znane problemy
Kalibracja chwytu w dłoni wymaga animacji; hełm i naramienniki dużych sylwetek (ogr) wymagają nadpisań socketów per rodzina anatomii.
