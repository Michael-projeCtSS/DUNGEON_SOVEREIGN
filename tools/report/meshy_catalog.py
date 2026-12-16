"""Meshy catalog (MCP list_tasks, read only) joined with the project ledger -> docs/production/MESHY_CATALOG.md and a
contact sheet of project tasks. Input: .local/meshy/catalog_keep.json + thumbs (fetched by the agent through Meshy MCP;
thumbnails are free, no model downloads, no credits). Tasks older than the project (2026-07) are personal, not
published. python tools/report/meshy_catalog.py <sheet.jpg>"""
import json, sys, collections
from PIL import Image, ImageDraw, ImageFont
rows = [r for r in json.load(open('.local/meshy/catalog_keep.json')) if r['date'] >= '2026-12-01']
USE = {  # where the asset is used today (CHARACTER_SOURCE_AUDIT + Unity prefabs)
    'HERO-TANK-C-BODY': 'Borin w grze (TANK-C-MOD)', 'HERO-TANK-C-HAIR': 'Borin w grze (włosy C)', 'HERO-TANK-C-PAULDRON': 'Borin w grze',
    'HERO-TANK-B': 'twarz Borina RECON (CP046)', 'HERO-HEALER': 'Alda w grze', 'HERO-ROGUE': 'Kesh w grze', 'HERO-HUNTER': 'Sylwen w grze',
    'HERO-MAGE': 'Ilmar w grze', 'CRE-FROST-KNIGHT': 'Pan Kości w grze', 'CRE-ARMORED-ELITE': 'przeciwnik w grze; kandydat Pana Kości',
    'CRE-SKEL-SWORD': 'przeciwnik w grze', 'CRE-NECROMANCER': 'przeciwnik w grze', 'DS_BODY': 'DSM (Król Śmierci)', 'LDR-DWARF': 'Gold Standard: twarz krasnoluda'}
F = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 13)
cell, cols = 150, 12; n = len(rows)
b = Image.new('RGB', (cols * cell, ((n + cols - 1) // cols) * (cell + 22)), (20, 20, 24)); d = ImageDraw.Draw(b)
for i, r in enumerate(rows):
    x, y = (i % cols) * cell, (i // cols) * (cell + 22)
    try: b.paste(Image.open(f".local/meshy/thumbs/{r['task']}.png").convert('RGB').resize((cell - 4, cell - 4)), (x + 2, y + 2))
    except OSError: pass
    d.text((x + 3, y + cell - 1), f"{i:02d} {(r['asset'] or '? ' + r['type'])[:19]}", font=F, fill=(230, 220, 190) if r['asset'] else (255, 150, 120))
b.save(sys.argv[1], quality=85)
by = collections.defaultdict(list)
for i, r in enumerate(rows): by[r['asset'] or '(bez wpisu w dzienniku)'].append((i, r))
L = ['# MESHY CATALOG · zadania projektu (U09-CP047, 16.12.2026, Claude)', '',
     'Źródło: Meshy MCP `list_tasks` (tylko odczyt) + `reports/U09/data/meshy/meshy_ledger.jsonl`. Saldo w chwili przeglądu: **270 kredytów** (premium, pobieranie bez limitu). Nic nie pobrano ani nie wygenerowano; miniatury lokalnie w `.local/meshy/thumbs`. Plansza: `reports/U09/review/cp047/MESHY_CATALOG.jpg` (numery = kolumna #).',
     f'Zadania projektu: **{n}** (bez 7 prywatnych zadań z 07.2026 spoza projektu – nie publikujemy ich). Zadania rig/animacji z wpisem w dzienniku pominięto na planszy (te same modele).', '',
     '| Asset | # na planszy | Typ zadań | Task ID (prefiks) | Data | Użycie dziś |', '|---|---|---|---|---|---|']
for a in sorted(by):
    it = by[a]
    L.append(f"| {a} | {', '.join(str(i) for i, _ in it)} | {', '.join(sorted({r['type'] for _, r in it}))} | {', '.join(r['task'][:13] for _, r in it)} | {it[0][1]['date'][:10]} | {USE.get(a, '')} |")
L += ['', '## Wnioski do produkcji', '',
      '- **Opłacone, a nieużywane jako docelowe:** LDR-DWARF i pozostali przywódcy (Gold Standard twarzy), CRE-ARMORED-ELITE (czaszka + ciemny metal – najlepszy istniejący kandydat na Pana Kości), CRYPT-002…007 (Crypt Lords), DS v4 / DS_BODY, wyposażenie ARM-* (hełmy A/B, tarcze, laski, łuk, sztylet).',
      '- **Osobne części Meshy dla Borina:** HERO-TANK-C-HAIR (fryzura z warkoczem), broda C (zadanie 01a26281, bez wpisu w dzienniku – identyfikacja po miniaturze), HELM-TANK, HERO-TANK-C-PAULDRON. W CP048 pobrano (0 kredytów) surowy GLB HERO-TANK-C-HAIR do `.local/meshy/heroes/tank_c/hair` – wersja w Unity była przetworzoną skorupą; użyty jako włosy A Borina v3. Broda C nie była potrzebna (v3 zachowuje brodę TANK-B).',
      '- **Dwa zadania rig bez wpisu (01a25d8c-aae1, -a5b9):** rig konstruktu kamiennego i ciemnego rycerza – kopie istniejących CRE.',
      '- **Ryzyko IP (do oceny właściciela, AGENTS.md: bez cudzego IP):** DS_FROSTBLADE i DS_BODY (modele właściciela z 09.12; dziś DSM – Król Śmierci) są bardzo bliskie rozpoznawalnemu wzorowi z innej gry (lodowy runiczny miecz, hełm-korona, ciemna płytowa zbroja); LDR-TROLL (niebieska skóra, kły, irokez) podobnie. Przed finalnym ACCEPT_ART potrzebna decyzja o zwiększeniu dystansu (kształt ostrza, hełm, kolorystyka) – CHR-B1.',
      '- **Nowe generacje: nie zamówiono.** Zamówienie wymaga celu, referencji, wymagań, użycia, kosztu i powodu (CHARACTER_GEOMETRY_STANDARD § ONE GAME).']
open('docs/production/MESHY_CATALOG.md', 'w', encoding='utf-8').write('\n'.join(L) + '\n'); print(n, 'tasks;', len(by), 'assets')
