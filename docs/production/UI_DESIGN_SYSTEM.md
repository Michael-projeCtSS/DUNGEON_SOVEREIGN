# UI Design System v1 (CP030 · UI-01 / UI-02 / UI-03 / AUD-02, podstawa UI-06)

## 1. Wybór technologii (UI-01)

**UI Toolkit runtime** (UIDocument + USS) dla HUD gry. Uzasadnienie:

| Kryterium | UI Toolkit | uGUI | IMGUI (stan CP028) |
|---|---|---|---|
| Wymiana motywu bez zmiany logiki | arkusz USS + tekstury, ta sama struktura | prefaby/warianty per motyw | kod rysujący na sztywno |
| Skalowanie 1080p/1440p/4K | PanelSettings ScaleWithScreenSize (1920×1080, match height) | CanvasScaler | ręczne przeliczenia |
| 9-slice ramek | `-unity-slice-*` w USS | Sprite border | brak |
| Koszt na klatkę | retained mode, tekst zmieniany tylko przy różnicy | retained | alokacje i layout co klatkę |
| Blokada kliknięć w świat | `panel.Pick` (`DsHud.PointerOverUi`) | EventSystem raycast | brak |

Kompromis: domyślna czcionka UI Toolkit. Czcionka fantasy wymaga wyboru właściciela i źródła z licencją (bez pobierania kodu/zasobów bez zgody).

**Jeden aktywny HUD**: `DsHud` przy starcie i w każdej klatce wyłącza `FantasyHud` (IMGUI), `EncounterView.showHud` i `DungeonDemoHud` (`DsHud.ExclusiveHud`). `NecropolisDirector` dodaje `DsHud` zamiast `FantasyHud`. Zweryfikowane w grze: 0 IMGUI / 1 UIDocument.

## 2. Warstwy

```
HudModel (dane)         ← CombatSim / PartyRunner / LordPlan / WorldSimDriver.Latest / VoiceDirector
   │  tylko odczyt; komendy wyłącznie istniejące (CombatSim.Intervene, encounter.lordAuto)
DsElements (komponenty) ← DsBar, DsCooldown, DsStatusRow, DsPortrait, DsHeroCard, DsBossFrame, DsTalkingHead
   │  wygląd wyłącznie z klas USS
DsHud (układ + wejście)  ← jedno drzewo elementów dla wszystkich motywów
   │
Resources/UI/DsHud_Common.uss      struktura, semantyczne kolory (HP, zasoby, statusy), stany
Resources/UI/Themes/DsHud_Theme<X>.uss   zmienne kolorów, ramki 9-slice, pozycje/rozmiary paneli
Resources/UI/Themes/<X>/*.png      panel, console, portrait, bar (9-slice)
```

## 3. Motyw = arkusz + tekstury

Motyw ustawia: zmienne (`--text`, `--title`, `--muted`, `--accent`, `--portrait-radius`), obrazy ramek z `-unity-slice-*`, położenie i rozmiar paneli (`.ds-party`, `.ds-lord`, `.ds-chronicle`, `.ds-world`, `.ds-talk`, `.ds-console`/`.ds-rail`) i to, które linie są ukryte w wąskich wariantach. Nie zmienia kodu.

Dodanie motywu D: `DsHud_ThemeD.uss` + `Themes/D/{panel,console,portrait,bar}.png` + wpis w `DsHud.Themes`. Przełączanie w grze: **F3**.

Kolory semantyczne są wspólne i nie zależą od motywu: HP drużyny zielone, wróg czerwono-pomarańczowy, boss karmin; mana niebieska, gniew czerwony, energia żółta, skupienie pomarańczowe; rzucanie złote, nieprzerywalne szaro-fioletowe; statusy: ogłuszenie żółte, unik turkus, klątwa fiolet, mur tarcz stal, moc pomarańcz, cel bossa czerwień z tekstem.

## 4. Kierunki do przeglądu artystycznego (PD-003)

| ID | Nazwa | Źródło inspiracji w Atlasie | Charakter |
|---|---|---|---|
| A | Konsola | 01_expedition V01/V06 | pełna kamienna konsola z brązem na dole; kronika, drużyna, Władca w jednym pasie; najwięcej informacji, ~20% wysokości ekranu |
| B | Złocone karty | 01_expedition V03/V04 | pływające złocone karty bohaterów po lewej, Władca po prawej; najwięcej wolnego pola walki |
| C | Żelazna szyna | 01_expedition V02/V05 | cienka nitowana szyna, kompaktowe portrety, smukły pasek bossa; najmniejszy HUD |

Ramki są proceduralne (`tools/ui/gen_hud_frames.py`), status **TECHNICAL PLACEHOLDER**. Nie kopiujemy tekstów, nazw, liczb ani heraldyki z koncepcji. Po wyborze kierunku: ręcznie malowane ramki, ikony i ornamenty rasowe/frakcyjne (UI-06 + ART-004).

## 5. Portrety (UI-03) i Talking Head (AUD-02)

Kontrakt: `docs/production/contracts/PORTRAIT_CONTRACT.md`. Talking Head pokazuje mówcę z `VoiceDirector` (portret 3D 512 px, imię, napis PL/EN, pasek postępu, wskaźnik głośności), zanika 0,25 s po końcu klipu, nie pauzuje gry i nie blokuje kliknięć.

## 6. Klawisze

Tab HUD · F2 świat · C kronika (Walka/Świat/Wyprawy) · F3 motyw · L napisy PL/EN · spacja pauza.

## 7. Otwarte

- PD-003 wybór kierunku A/B/C (lub MIX: zapisz składniki).
- Czcionka fantasy (licencja, PL znaki).
- Ikony umiejętności i statusów (UI-06), minimapa (UI-04).
