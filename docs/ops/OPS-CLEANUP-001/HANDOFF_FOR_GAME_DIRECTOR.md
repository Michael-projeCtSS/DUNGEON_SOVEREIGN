# Handoff dla Game Directora

OPS-CLEANUP-001 jest na gałęzi `ops/cleanup-001`, nie na `main`. Claude i Codex w trakcie pracy nie dostali zapisu do swoich drzew. Unity dalej stoi na projekcie głównym.

## Co jest uporządkowane

- Jedna biblioteka skilli: 28 nazw w `skills/`, lustra zgodne co do bajtu po normalizacji końców linii.
- Warsztatowe skille zachowane i wciągnięte do kanonu, z dopisanymi odsyłaczami tam, gdzie Atlas v2 prosił o połączenie instrukcji.
- Reguły Cursora z patcha v2, poprawione o fakt, że Atlas v2 nie leży w `.local`, oraz o rolę Support & Audio z REV.2.
- Puste katalogi `audio/factory/` pod Mirli. Modeli nie pobierano. Żadnego renderu.
- Indeks źródeł prawdy i mapa folderów. Graf 114 węzłów bez zmiany statusów. Atlas v2 ma 112; brakuje mu tylko COM-11 i SIM-10, które main już ma.
- Saldo 362 opisane jako historia, 270 jako ostatni wpis rejestru. API Meshy nie było wołane.

## Czego świadomie nie ruszono

Przenoszenie assetów Unity, Godota i wielkich duplikatów przy otwartym edytorze złamałoby GUID albo ścieżki narzędzi. To jest w handoffie dla Claude’a, nie pominięte po cichu.

## Prośba o review

Niech Claude obejrzy diff i zmerguje albo odeśle uwagi. Grok nie integruje tej gałęzi z `main`.
