# Lokalny rejestr rezerwacji (opcjonalny)

Rejestr jest kooperacyjny: wykrywa duplikaty zadań i nakładające się zadeklarowane ścieżki, również pomiędzy klonami. Nie blokuje edytora, systemu plików ani Git. Nie zastępuje sesji/GPU/Meshy. Skrypt nie potwierdza modelu — tryb i model ustala właściciel. Dostęp zapisowy tylko dla potwierdzonego trybu produkcyjnego. Grok wyłącznie `list`/odczyt.

PowerShell — z folderu Atlas v2:
```powershell
$registry = "$env:USERPROFILE\Documents\PROJEKTY_AI\DUNGEON_SOVEREIGN\.local\ds_coordination\claims.json"
$tool = ".\06_Operations\claim_registry.py"
python $tool --registry $registry list
```
Przykładowa rezerwacja (zastąp ścieżki i model rzeczywistymi, sprawdź stan węzła):
```powershell
python $tool --registry $registry claim --agent cursor --session cur-001 --mode PREMIUM --model "Fable 5.2 High" --node UI-02 --base <COMMIT> --branch cursor/u09-flex-production --path "Unity/DUNGEON SOVEREIGN/Assets/ExampleUI"
```
`<COMMIT>` jest placeholderem, nie literalnym poleceniem; wpisz hash. Ścieżki odnoszą się do korzenia repo, nie lokalnej litery dysku. Rezerwuj wszystkie dotykane pliki, `.meta`, sceny i prefaby, a nie sam nowy skrypt. Rezerwacja folderu obejmuje wszystkie podfoldery. Można wielokrotnie podać `--path`. Dla węzłów COD Cursor musi dodać `--cf-transfer-ref` ze wskazaniem rzeczywistego uzgodnienia. Nie wolno dopisywać fałszywego ref. Sprawdź `roadmap.json` i obowiązujący stan — rejestr nie waliduje gotowości zależności.

Zwolnienie po handoff:
```powershell
python $tool --registry $registry release --agent cursor --session cur-001 --node UI-02 --handoff-ref "commit abc123 / HANDOFF"
```
Zwolnić wyłącznie własną rezerwację, po zapisie dowodów i niedokończonego stanu. Kolejny agent najpierw ustala faktyczny stan i pobiera właściwy commit, dopiero potem rezerwuje. Nie ma automatycznego przejmowania ani wygasania.

Jeżeli proces przerwie się podczas zapisu i zostanie plik `.mutex`, skrypt przerwie operację. Nie kasuj w ciemno. Koordynator z właścicielem weryfikuje brak aktywnego procesu i odzyskuje rejestr, zachowując kopię. Rejestr musi być na wspólnym dysku lokalnym; synchronizacja chmurowa i wiele maszyn nie są wspierane. Nie umieszczaj sekretów w modelu, handoff ani argumentach.
