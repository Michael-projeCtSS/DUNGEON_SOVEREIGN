---
name: ds-local-assets
description: Create or import local free 3D assets, materials and animation through Blender.
---
# ds-local-assets

Use Blender MCP for inspecting scenes; prefer deterministic headless bpy scripts for batch. Generate GLB, save source, inspect imported orientation and scale in Unity (metres, Y-up, forward +Z), record asset manifest and license. No paid endpoints, no private keys, no copyrighted game assets. Verify rigs and animations separately. Consult imported Stefan skills where appropriate but reject paid routes. Godot is the archived prototype, not the import target.

## Asset Factory U08 (Unity)
- Kategoria postaci decyduje o pipeline:
  - UNIQUE_FIXED (legendy, bossowie): kompletny model, broń osobno przy animacji.
  - CREATURE_VARIANTS: warianty stworów.
  - MODULAR_HERO: pełna modularność, stałe ID części, rajdy do 40 osób.
- Strona konfliktu (`ConflictSide`) jest niezależna od roli. Legendy nie tworzą czwartej frakcji.
- Image-to-3D: `tools/local_ai/u08_mesh.py` (TRELLIS.2, upsample 1536, bez agresywnego remeshu, zapisany master, atlas 4096) przez `gpu_guard.heavy_job`. Jedno ciężkie zadanie GPU naraz; po zadaniu zwolnij modele ComfyUI.
- Obróbka: `tools/blender/u08_ds_process.py` (skala, pivot, FBX Z-forward/Y-up), `tools/art/u08_tex_urp.py` (mapy URP), `tools/blender/u08_review.py` (widoki orto, clay, wire, statystyki), prefab: `U08UniqueCharacterBuilder`.
- Referencja zawsze indywidualna dla obiektu, nigdy zbiorczy atlas niskiej rozdzielczości. Bohaterów generuj na sylwetce bazowego ciała rasy.
- Raportuj osobno: koncept, źródło, obróbkę, Unity. Nie przedstawiaj renderu Blendera jako gameplayu, a placeholdera jako gotowego assetu.

