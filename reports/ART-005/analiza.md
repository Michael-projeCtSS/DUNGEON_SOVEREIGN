# ART-005 · Kalibracja stylu

## Co zmieniło się względem ART-004

W poprzednim atlasie początkowe obrazy referencyjne sprowadzano głównie do pól RGB 18 × 14. Taki obraz zachowuje podział na jasne i ciemne masy, lecz gubi obrys żuchwy, podziały mięśni i ranty płyt. W ART-005 lokalny graf przyjmuje pełnowymiarowy szkic przez LoadImage i VAEEncode. Szkic zawiera pozycję ciała, położenie przedmiotu lub poszczególnych komnat. Lokalne fragmenty referencji W1–W6 dostarczają wybranym obszarom informacji o kontraście i przejściach światła. Z W7 pobrano proporcje przykładowego orka. Powstały w ten sposób roboczy obraz wejściowy pozostaje prywatny.

Wizerunek Ruka łączy masywną szyję, szeroką żuchwę, duże dłonie i krótki odcinek nogi poniżej kolana. Maska twarzy pozwala rozpoznać go po założeniu pancerza. Własny motyw piasty wraca na pasie, korpusie i młocie. Nieumarłego wyróżniają proporcje od łokcia do dłoni, odkryty mostek i asymetryczne światło oczu. W bossie rozwinięto osobny motyw dzwonu, ciężaru i zawieszonych odważników.

## Kontrolowane porównanie wejść

W każdej z dwóch par zachowano prompt, seed 620511, checkpoint, osiem kroków, Euler, scheduler simple, CFG 1, rozdzielczość i parametr denoise. W obrębie pary zmieniał się wyłącznie obraz wejściowy. Wariant uproszczony ma tę samą barwę uśrednioną w blokach 18 × 14. Druga para wykorzystuje jako podstawę wybrane studium orka z lokalnie dodanym światłocieniem. Pary testują wpływ szczegółu wejściowego osobno dla danej receptury. Między parami zmienia się także baza obrazu.

| Denoise | Obserwacja po dekodowaniu | Wniosek |
|---|---|---|
| 0,915 | Oba obrazy są identyczne piksel w piksel, mimo różnych hashy wejść. | Dla tego seeda i grafu szczegółowy szkic nie miał obserwowalnego wpływu na wynik. Lokalny KSampler oblicza `int(8/0.915) = 8`, co daje pełny harmonogram ośmiu kroków. |
| 0,74 | Na uproszczonym wejściu twarz i mięśnie rozpływają się w plamy. Wersja przestrzenna zachowuje żuchwę, dłonie i obramowanie pasa. Wartości różnic i sumy kontrolne zapisano w kontrola.json. | Przy tym ustawieniu obraz przewodni wyraźnie steruje geometrią rysunku. Słaby szkic również przenosi swoje wady. |

Wniosek dotyczy badanego grafu. Zmienna denoise i liczba kroków wspólnie decydują o efektywnym harmonogramie. Próby z wartością powyżej 0,9 służyły również szukaniu projektu z tekstu. Obecność referencji w grafie nie wystarcza do przypisania jej autorstwa detalu.

## Zgodność stanowiska

| Rozwiązanie | Faktyczny stan w lokalnym ComfyUI 0.47.0 |
|---|---|
| FLUX.1 Schnell FP8, VAE img2img | PASS. Checkpoint z lokalnym VAE, rzeczywiste zakończone zadania i dwie pary kontrolne. |
| SetLatentNoiseMask i kompozycja | PASS. Wykonano przebudowę ubioru i zachowano wybrany obszar twarzy po kompozycji. |
| ControlNet dla FLUX | Loader istnieje. Lista control_net_name jest pusta. Próba generacji NOT RUN. |
| IP-Adapter dla FLUX | Aktywny rejestr nie zawiera węzła IP-Adapter. Nie znaleziono lokalnych wag adaptera. NOT RUN. |
| Redux / StyleModelApply | Węzeł istnieje. Lista modeli stylu jest pusta. Jedyny CLIPVisionLoader wskazuje DINOv3 z projekcją 1024. Lokalny Redux oczekuje cech SigLIP o szerokości 1152. NOT RUN. |
| USO / LoRA | USOStyleReference wymaga MODEL_PATCH oraz cech enkodera. Listy ModelPatchLoader i LoraLoader są puste. NOT RUN. |
| ReferenceLatent | Węzeł opisuje warunkowanie zgodnego modelu edycyjnego. Lokalny spis checkpointów zawiera Schnell. Skuteczność samego węzła jako transferu stylu na tym checkpoincie pozostaje niepotwierdzona. |

## Alternatywy do osobnej decyzji

- **FLUX.1 Redux z obecnym Schnell.** Oficjalny przykład ComfyUI przewiduje zarówno Schnell, jak i Dev. Dodatkowe pliki to adapter 129 MB i SigLIP Vision 384 około 857 MB, łącznie około **986 MB**. RTX 5080 ma 16 GB VRAM, a procesy renderujące mogą wymagać kolejnego ładowania enkodera i modelu. Szczytowej pamięci tej konfiguracji nie zmierzono. Adapter ma warunki FLUX.1-dev-non-commercial, więc zastosowanie produkcyjne wymaga osobnego sprawdzenia warunków. [Przykład ComfyUI](https://comfyanonymous.github.io/ComfyUI_examples/flux/) · [Adapter i warunki](https://huggingface.co/black-forest-labs/FLUX.1-Redux-dev/tree/main) · [Enkoder](https://huggingface.co/Comfy-Org/sigclip_vision_384/tree/main)
- **FLUX.2 [klein] 4B.** Obsługuje edycję z wieloma obrazami, co odpowiada próbie łączenia konkretnej sylwetki i wybranego wyposażenia. Producent podaje około **13 GB VRAM**. Przykładowy zestaw plików ComfyUI obejmuje model 7,75 GB, Qwen3 4B 8,04 GB i VAE 0,336 GB, czyli około **16,13 GB na dysku**. Wariant enkodera FP4 ma 3,85 GB, co zmniejsza sumę do około 11,94 GB. Wersję i zestaw węzłów trzeba zweryfikować przed ewentualną próbą. 16 GB VRAM i około 32 GB RAM stanowiska pozwalają rozważyć test z przenoszeniem części wag do RAM. Brak pomiaru lokalnego. [Karta i wymagania BFL](https://huggingface.co/black-forest-labs/FLUX.2-klein-4B) · [Model](https://huggingface.co/Comfy-Org/Flux-2-Klein-4B/tree/main/split_files/diffusion_models) · [Enkodery](https://huggingface.co/Comfy-Org/Flux-2-Klein-4B/tree/main/split_files/text_encoders) · [VAE](https://huggingface.co/Comfy-Org/Flux-2-Dev/tree/main/split_files/vae) · [Workflow ComfyUI](https://docs.comfy.org/tutorials/flux/flux-2-klein)

Najmniejszym kolejnym eksperymentem po ocenie właściciela byłaby powtórka jednego zaakceptowanego obiektu z niezależnym sterowaniem sylwetką i wykończeniem powierzchni. Jeśli celem okaże się wymiana przedmiotów na rozpoznawalnym bohaterze, spośród tych opcji pierwszeństwo do rozważenia ma wieloreferencyjny Klein. W ART-005 wszystkie generacje wykonano na istniejącym Schnell. Dodatkowy koszt API wyniósł 0 zł.
