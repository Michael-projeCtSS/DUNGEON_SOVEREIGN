# Symulacja seryjna CP058

Z katalogu DS_CF_U09 uruchom polecenie

```powershell
python tools/simulation/run_batch.py 100 1000 --out tools/simulation/results
```

Skrypt korzysta z lokalnych Roslyn, Mono i UnityEngine.CoreModule dostarczonych z Unity 6000.6.12f1. Zmienna DS_EDITOR_DATA może wskazywać inny katalog Editor/Data. Kompilacja w katalogu tymczasowym obejmuje bez zmian źródła CombatSim, PartyExpedition, ExpeditionRunner, Architect i generator katalogu U05ArchitectContent. MemoryCatalog.cs zastępuje obiekty edytora i ScriptableObject w pamięci, a do kopiowania danych układu stosuje DataContractJsonSerializer. Katalog pochodzi z Build(), więc ręczne poprawki w zapisanym pliku .asset są poza zakresem. Zgodność z Play Mode pozostaje do sprawdzenia.

Każda seria działa w osobnym procesie i używa ziaren od 1 do N. Serie nakładają się. Scenariusz to ArchitectDemoLayouts.VerticalSlice, pięcioosobowa drużyna domyślna, Normal, plan balanced, uproszczona walka bez areny, do trzech prób na spotkanie. AutoLord zużywa wspólną wolę na posiłki, pułapkę i wzmocnienie przy spadku zdrowia bossa poniżej 80%, 50% i 25%. Licznik interwencji pochodzi z różnicy stanu woli.

- runs_N.csv zawiera wynik każdego przejścia, czas z przerwami, łup, średni poziom sprzętu i kolejne próby. W oznacza zwycięstwo, x oznacza nieudaną próbę.
- heroes_N.csv podaje role, parametry wykonania i reakcji oraz statystyki końcowe bohaterów.
- fights_N.csv zawiera każdą walkę, wynik, czas bez przerwy, zdarzenia i wydaną wolę.
- trace_N.txt pokazuje zdarzenia pierwszej walki ziarna 1.

Dla ziaren 1–100 wszystkie trzy pliki CSV były identyczne bajtowo z początkiem większej serii, a oba ślady pierwszej walki były identyczne. Na 1000 wypraw ukończono 985, w tym 704 bez porażki w walce. Wszystkie 15 nieukończonych wypraw zakończyło się na Królu Śmierci. To pomiar jednego scenariusza. Zmiana balansu wymaga osobnej decyzji.

## Próba porównawcza

```powershell
python tools/simulation/run_batch.py 100 1000 --no-auto-will
```

Przełącznik ustawia wyłącznie LordPlan.autoWill na false. Pliki trafiają do podkatalogu no_auto_will w katalogu wyników. Obie grupy zachowują ten sam plan balanced i budżet początkowy.

W 1000 parach włączenie automatycznych interwencji zwiększyło średni czas wyprawy z 402,36 s do 404,13 s. Różnica liczona z czasów zaokrąglonych do 0,1 s wyniosła średnio 1,76 s. Dla 990 ziaren wyprawa trwała dłużej, dla 5 krócej, a dla 5 tyle samo. Wszystkie 3000 interwencji przypadło na Pana Kości. Tylko jego walki różniły się w danych CSV. Liczba zdarzeń leczenia różniła się dla 934 ziaren, uników dla 898, przerwań dla 589. Wyniki 4367 walk i wszystkie pola 5000 rekordów bohaterów były jednakowe w obu grupach.

## CP061 · Rezerwa Woli

`python tools/simulation/run_batch.py 100 1000 --reserve-final` wykonuje trzeci wariant. Po uruchomieniu wszystkich trzech serii użyj `python tools/simulation/compare.py`. W tabeli par WW oznacza dwa ukończenia, WL ukończenie tylko w domyślnym Auto, LW tylko przy rezerwie, LL dwie porażki. Czas wyprawy dolicza 20 s na podejście i odpoczynek za każdą walkę.

W HUD Sovereign skrót Shift+V przełącza między Auto a Finałem. Klawisz V przełącza zwykłe Auto. Finał dopuszcza automat u bossa wymaganego bezpośrednio przez zakończenie. W układach bez takiego bossa automat zachowa Wolę do ręcznego użycia. Interwencje ręczne pozostają dostępne.
