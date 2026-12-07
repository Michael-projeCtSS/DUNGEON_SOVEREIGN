# Local Asset Factory — S00 add-on

> **U00/U01 (07.12.2026).** Silnik docelowy to Unity. Dla serii produkcyjnych używaj skryptów z kontrolą zakresu: `python tools/local_ai/u01_factory.py races|concepts [--only ID,...] [--take N]`, plansze zbiorcze `u01_boards.py`, media raportu `u01_report_media.py`. Eksport do Unity: `tools/blender/u01_race_bases.py` (FBX + tekstury). Poniższe wzmianki o Godocie dotyczą archiwalnego prototypu.

## Stan potwierdzony przez właściciela (05.12.2026)
- RTX 5080 (16 GB VRAM), RAM 32 GB, ComfyUI 0.47.0, PyTorch 2.14.1+cu130; lokalne API 127.0.0.1:8188.
- FLUX.1 Schnell FP8: obraz dungeonu 1024×768, log 22,58 s, wynik PNG; kolejny obraz skrzyni.
- Pixal3D: eksport GLB skrzyni; import i kolorowy Material Preview w Blenderze. PASS wizualny, bez pomiaru geometrii, materiałów, skali, wydajności ani testu Godota. Nie jest zatwierdzonym assetem produkcyjnym.
- Godot MCP w Codex 0.174.0: connected (17 tools) po przejściu na bezpośrednie uruchamianie `node.exe` (nie npx/cmd). Blender MCP zarejestrowany (26 tools); wcześniej connected, bieżące wywołanie odłożone, Claude odłożony. Mr. Mak Workspace widzi kartę projektu. FFmpeg działa, Audacity zainstalowane.
- Nie reinstaluj tych narzędzi. Nie uruchamiaj płatnych API. Nie uruchamiaj Claude równocześnie z Codexem. Nie uruchamiaj kolejnych generatorów bez zgody.

## Użycie
W katalogu projektu, przy uruchomionym ComfyUI:

```powershell
python tools/local_ai/asset_factory.py doctor
```

Preflight sprawdza jedynie dostępność API i typów węzłów, nie generuje. Korzysta z plików zapisanych w poprzednich krokach:
`tools/local_ai/workflows/flux_concept_api.json` oraz `pixal3d_chest_api.json` (wersja z parametrami testu skrzyni). Nie nadpisuje tych plików. Wymaga standardowego folderu ComfyUI w C:\AI.

Przykład (dopiero po zatwierdzeniu zakresu pracy):

```powershell
python tools/local_ai/asset_factory.py concept CHEST-V02 --prompt "Single isolated stylized fantasy chest, dark wood, gold fittings, green rune, three-quarter view, plain neutral background, entire object visible" --variants 3
Start-Process .\reports\generated\asset_reviews\CHEST-V02\review.html
```

Warianty to różne seedy tego samego opisu. Dla istotnie różnych kierunków artystycznych użyj osobnych opisów i identyfikatorów oraz przedstaw je razem w raporcie sprintu. Nie wybieraj za właściciela. Po jego rzeczywistej decyzji:

```powershell
python tools/local_ai/asset_factory.py select CHEST-V02 B --notes "Wybór właściciela"
python tools/local_ai/asset_factory.py mesh CHEST-V02
```

Wyniki 3D są surowe i trafiają do `models3d/inbox/<ID>/<run_id>/`. Skrypt zapisuje prompty, seedy, historię zadań, wybór i metadane GLB. Zachowuje źródło, nie importuje automatycznie do gry i nie modyfikuje manifestu produkcyjnego.

## Zasady dla agentów
- Czytaj ten dokument przy pierwszej sesji; uzupełnij HANDOFF i raport S00 o powyższe dowody. Nie oznaczaj całego S00 jako PASS na podstawie samego screenshota.
- Używaj `doctor` przed rozpoczęciem generacji; nie marnuj limitów na instalowanie działającego środowiska. Jedna generacja naraz. Nie uruchamiaj innych obliczeń GPU w trakcie, jeżeli brakuje pamięci. Skrypt nie wykonuje renderingu w Blenderze.
- Po akceptacji wariantu przeprowadź walidację modelu w Blenderze (siatka, UV, tekstury, materiały, skala, osie, punkt obrotu, kolizje/LOD według zastosowania), zapisz źródła i wpis w `art/manifest.json`, po czym testuj w Godocie. Docelowy GLB dopiero po walidacji trafia do `assets/generated`.
- Galerie HTML są lokalne. Aby pokazać je w Mr. Mak, włącz ich pliki i obrazy do raportu `reports/SPRINT-XX/`, zachowaj ścieżki względne i użyj istniejącego `tools/publish-workspace.py`. Automatyczny natywny wybór w aplikacji nie jest częścią tego dodatku.
- Skrypt nie blokuje agentów; obowiązują niezależnie reguły `tools/session.py` i AGENTS.md. Lock asset factory dotyczy jedynie generacji/selekcji. Po przerwaniu sprawdź kolejkę ComfyUI, zanim ponowisz. Nie usuwaj locków, gdy zadanie trwa. W razie błędu nie powtarzaj ślepo: odczytaj plik job i log serwera.
- Koszt dodatkowych kredytów API: zero. Modele mogą mieć własne licencje i ograniczenia; sprawdź je przed dystrybucją. Nie zakładaj, że wszystkie wygenerowane wyniki są gotowe do komercyjnego użycia.

## Testy dodatku
05.12.2026 · Bieżący test na komputerze właściciela: doctor PASS, następnie trzy zakończone zadania FLUX dla ART-001. Dla A/B/C użyto oddzielnych ID, opcji `--variants 1 --size 1024 --seed 42851` oraz wspólnego opisu kamery. Opcja size ustawia oba wymiary, niezależnie od proporcji bazowego workflow. Przy jednym obrazie w danym ID Asset Factory nazywa go A.png. Mapowanie do liter raportu wynika z ID partii. Metadane w `reports/SPRINT-00/ART-001/`; Pixal3D i TRELLIS.2 nie generowały w tej sesji.

Historyczne testy z pakowania:
Sprawdzono składnię Pythona, CLI, lokalne generowanie galerii oraz przebieg concept/select/mesh na mocku API i plików. Nie uruchomiono go na komputerze właściciela; rzeczywiste połączenie, zapis i lokalne workflow wymagają testu `doctor` oraz kolejnej uzasadnionej produkcyjnie generacji.
