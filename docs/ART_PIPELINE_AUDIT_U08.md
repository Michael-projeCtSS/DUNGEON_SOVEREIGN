# U08A · audyt pipeline'u grafiki (09.12.2026)

Cel: znaleźć miejsca, w których dobry concept art traci jakość po drodze do Unity. Oceny opierają się na kodzie narzędzi, zapisanych grafach ComfyUI, raportach U02–U07 i zrzutach z Unity. Wyniki prób U08 dopisuję w sekcji „Próby”.

## Gdzie tracimy jakość

| Etap | Stan U02–U07 | Strata | Zmiana w U08 |
|---|---|---|---|
| Referencje 2D | FLUX.1 Schnell FP8, 4–8 kroków; widoki z txt2img niezależne od siebie | Niespójne widoki (hełm DS3), pseudo-podpisy, img2img nie zmienia kolorów | Jedna zaakceptowana referencja na obiekt; widoki ortograficzne renderowane z rzeczywistej geometrii zamiast generowane od nowa |
| Atlas referencji | U02: wspólne plansze wielu obiektów w niskiej rozdzielczości | Za mało pikseli na obiekt, mieszanie stylów | Osobna referencja ≥1024 px na każdy kluczowy asset (zakaz zbiorczego atlasu) |
| Image-to-3D | `pixal3d_chest_api.json`: upsample 1024, voxel remesh 768 z 20 iteracjami wygładzania, decymacja do 30 tys. ścianek, atlas 1024 | **Największa strata:** wygładzanie zaciera krawędzie pancerza i ornamenty, 30 tys. ścianek niszczy sylwetkę, 1024 px rozmywa detal; surowa siatka wysokiej rozdzielczości nie była nigdzie zapisywana | `u08_mesh.py`: zapis surowej siatki MASTER, upsample 1536, remesh 1024 z 2 iteracjami, budżet per asset (bohater ~200 tys.), atlas 4096, normal/AO pieczone z MASTER |
| Wyposażenie U07 i dekoracje U04/U07 | Proceduralne bryły w Blenderze (box, cyl, lathe, hull) z bake'iem kolorów | Geometria nie odwzorowuje konceptu; „kamienne bloki i cylindry” | Kluczowe obiekty z image-to-3D z indywidualnych referencji + obróbka w Blenderze; proceduralne tylko powtarzalne elementy architektury o wysokiej gęstości detalu |
| Teksturowanie | Kolor z pola wokseli TRELLIS (PaintMesh/BakeTextureFromVoxel) | Oświetlenie i cienie z konceptu wpieczone w albedo, brak roughness/metal per materiał | Rozdział materiałów w Blenderze (maski metal/tkanina/skóra), roughness i metallic ustawiane per strefa |
| UV | UnwrapMesh (PEC) na zdecymowanej siatce | Poszarpane wyspy; po decymacji przekłamania | Unwrap na siatce gameplayowej po decymacji z zachowaniem krawędzi |
| Retopologia | Brak; decymacja | Topologia bez pętli przy stawach, złe deformacje | Dla UNIQUE_FIXED i bohaterów: decymacja z ochroną krawędzi + ręczne poprawki stawów; dla dekoracji wystarczy decymacja |
| Rigging / skinning | Rigify / automatyczne wagi; postacie w pozie T z szeroko rozstawionymi nogami (U03) | Wykręcone, szeroko rozstawione nogi w animacji; bind pose ≠ poza referencji | Rig dopasowany do pozy A, korekta kości nóg w bind pose zamiast maskowania w kamerze (U08E) |
| Retargeting | Humanoid Unity | Brak profesjonalnej biblioteki ruchu (U07C BLOCKED) | Biblioteka CC0 / Mixamo po pobraniu przez właściciela |
| Materiały URP | URP Lit z jednym atlasem, metallic/smoothness globalnie (np. 0,35 / 0,45 dla całego wyposażenia U07) | Metal wygląda jak plastik, kamień jak tapeta | Materiały per strefa, biblioteki materiałów per kultura i biom |
| Oświetlenie | Jednolite zimne światło + mgła (U07) | Monochromatyczna scena, brak kontrastu ciepło/zimno | Trójpunktowy setup, lokalne źródła, kontrolowana ekspozycja (U08H) |
| Skala | Siatka 2 m, pokoje 5×6 komórek | Ciasne pokoje, brak monumentalności | Hale 30–60 m, areny 35–80 m, sklepienia 15–40 m (U08F) |
| Optymalizacja | Brak LOD w modułach U07 (~2 mln trójkątów w sali tronowej) | Ryzyko wydajności przy większej skali | LOD i occlusion culling dla nowych modułów |

## Wnioski
1. Jakość tracimy głównie w **image-to-3D** (wygładzanie i decymacja) oraz w **proceduralnym zastępowaniu konceptów prostymi bryłami**. Generatory nie są ograniczeniem w takim stopniu jak ustawienia grafu.
2. Drugim źródłem jest **materiał i światło**: jedna para metallic/smoothness na cały obiekt oraz jednolite niebieskie światło.
3. Trzecim jest **brak mastera**: żadna wersja wysokiej rozdzielczości nie przetrwała, więc nie było z czego piec normali ani poprawiać.

## Dostępne narzędzia (lokalnie, 0 PLN)
- ComfyUI 0.47.0: FLUX.1 Schnell FP8, TRELLIS.2 (int8), Pixal3D (int8), MoGe-2, BiRefNet, DINOv3. Węzły natywne: Remesh, Decimate, Unwrap, Bake Normal/AO, PaintMesh.
- Blender 5.3 (Cycles OPTIX), Unity 6000.6.12f1 URP.
- Qwen3-TTS (Apache-2.0), Chatterbox Multilingual (MIT).
- Kandydaci do sprawdzenia (bez instalacji przed weryfikacją licencji i kodu): Hunyuan3D 2.1 (licencja Tencent Community, wyklucza UE — **nie nadaje się**, właściciel jest w Polsce), Step1X-3D, PartCrafter / PartPacker (segmentacja części), FLUX.1 Kontext dev (licencja niekomercyjna — wymaga decyzji właściciela przed użyciem).

## Próby
(uzupełniane w trakcie U08)

### P1 · Death Sovereign, TRELLIS.2, DS3-MASTER, upsample 1536 (09.12.2026)
- Wejście: `DS3-FINAL_s2_RC.png` (bez zmian). Czas 203 s, szczyt VRAM ok. 7 GB.
- MASTER (surowy kształt z wokselami koloru): 593 MB GLB. Wersja gameplayowa: 199 986 trójkątów, atlas 4096 (base color, metal-roughness, normal), jeden materiał.
- Ocena wykonawcy: geometria odwzorowuje koncept znacznie lepiej niż wszystkie modele U02–U07: hełm-korona z kolcami, naramienniki z koncentrycznymi reliefami i kolcami, łańcuch, pas z dyskami, karwasze, szpony, poszarpany płaszcz i ażurowy miecz są czytelne w samej geometrii (render clay).
- Problemy: miecz zlany z ciałem i nogami (remesh „solid” tworzy jedną bryłę), z konceptu przeszła dziwna druga rękojeść ze sznurem, nogi krępe i krótkie (proporcje z konceptu), poza z ugiętymi rękami zamiast pozy A, oświetlenie konceptu częściowo wpieczone w albedo.
- Wniosek: image-to-3D przy poprawionych ustawieniach daje jakość produkcyjną dla UNIQUE_FIXED; stratę jakości w poprzednich sprintach powodowały ustawienia grafu, nie sam generator. Dalej: osobny miecz (wycięty z mastera), ciało bez miecza (inpainting obszaru miecza), korekta proporcji nóg w Blenderze.

### P2 · Death Sovereign, Pixal3D (to samo wejście, upsample 1536)
- Czas 127 s. 199 992 trójkątów, atlas 4096.
- Kolor bliższy konceptowi (srebrne krawędzie, widoczna poświata oczu), ale geometria gorsza: pionowe artefakty-płyty na nogach i płaszczu, cieńszy, poszarpany miecz, płaszcz bordowy zamiast granatowego.
- Decyzja wykonawcy (odwracalna): **TRELLIS.2 jako generator geometrii** dla postaci UNIQUE_FIXED; Pixal3D zostaje do porównań.

### P3 · materiał z generatora
- Mapa ORM z generatora: R = AO, G = **stała roughness 0,61 na całym modelu**, B = metaliczność. Jedna wartość chropowatości to główny powód „plastikowego” metalu w U02–U07.
- Poprawka: `tools/art/u08_tex_urp.py` odtwarza smoothness per strefa (metal 0,62 ± rysy i krawędzie z high-passu albedo, tkanina/skóra 0,18–0,30) i rozdziela mapy URP (BaseColor, MetallicSmoothness, Normal, Occlusion).
