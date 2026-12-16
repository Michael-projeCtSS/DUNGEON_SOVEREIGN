# VIS-01 · Analiza 10 koncepcji UI właściciela (U09, 16.12.2026, Claude)

Źródło: `Grafiki.zip` od właściciela (10 obrazów 1672×941, wygenerowane koncepcje). Kopia robocza wyłącznie lokalnie (`.local/vis01/owner_ui_concepts/`), nie jest assetem ani zatwierdzoną mechaniką. Na obrazach występują zasoby (złoto/kamień/kryształy), funkcje (Dig, Slap, Torture Room, rajd 24 os., loot ticker) i postacie, których gra nie ma – **nie implementujemy ich**. Koncepcje 1, 6, 7 zawierają heraldykę/sylwetki zbliżone do Warcrafta (lew, gargulce, „Warlord”) – zgodnie z PD-008 w grze tylko oryginalna heraldyka.

## Model rozgrywki, któremu musi służyć UI (stan U09)
Gracz jest **Władcą Krypty** (reverse MMORPG). Autonomiczna drużyna 5 bohaterów (symulowani gracze MMO) wchodzi do nekropolii; gracz obserwuje i interweniuje: Wola (pule), akcje Posiłki / Wzmocnienie / Pułapka, tryb automatyczny, plan i trudność, dusze, reputacja, wizyty. Walka: HP/zasoby (mana, furia, energia, skupienie), role, cast, cooldowny, statusy (ogłuszenie, unik, klątwa, mur tarcz, moc), cel bossa, śmierć bohatera, boss (HP, fazy z progami, cast + przerywalność, enrage), przeciwnicy, kronika walki/świata/wypraw, Talking Head, kamera (kółko = zoom, Q/E = obrót), pauza. Minimapa: **nie istnieje** – w prototypach będzie zbudowana z rzeczywistego układu sal (`NecropolisWorld.rooms`) i pozycji drużyny, bez nowych mechanik.

## Ocena koncepcji – co bierzemy, czego unikamy

| # | Nazwa | Najlepsze elementy | Unikać |
|---|---|---|---|
| 0 | Bone & Blight | konsola dolna RTS: minimapa + duży portret + statystyki + siatka poleceń 2×5 + kronika; lewa kolumna portretów z poziomem i paskami; herb bossa nad paskiem HP; kość/róg jako materiał ramek | zieleń neonowa, centralna czaszka nad konsolą zasłania pole walki |
| 1 | Crypt Lich (klasyczny RTS) | najczytelniejsza hierarchia: portret 1:1 z poziomem, statystyki, rząd QWER, siatka 3×4 poleceń, okrągła minimapa z przyciskami zoom; kamień + ciemne żelazo + jeden akcent kamienia szlachetnego | gargulce i lew (zbyt blisko WC3/Przymierza), ozdobne „uszy” po bokach zabierają kadr |
| 2 | Infernal Keeper | **najbliższy naszej grze**: panel zarządzania Władcy z zakładkami, lista intruzów (bohaterów) z portretami, moce Władcy jako duże okrągłe przyciski, alerty kontekstowe („bohaterowie wtargnęli”), maskotka/humor | lawa i czerwień wszędzie, mechaniki DK (Slap, Dig, Torture) – nie mamy ich |
| 3 | Fallen Archon (pergamin) | karty bohaterów z imieniem, rolą, HP i 3 ikonami zdolności; „Command Deck” jako karty poleceń; panel wywiadu („Intelligence”) – pasuje do filaru „scout, predict, counter” | pergamin na całym ekranie, kompas jako ozdobnik |
| 4 | Crystal Necromancer | rdzeń zasobu w centrum konsoli (licznik Woli/dusz), ikony z literą klawisza | fiolet + neon kryształów, ramki ostre jak szkło |
| 5 | Black Iron War Council | **czytelność walki**: śledzenie faz P1–P4, „bieżące mechaniki” z licznikami czasu, timer starcia, roster pogrupowany wg ról, polecenia taktyczne; ciemne żelazo + czerwone sztandary | gęstość MMO-rajdu (24 os.), zbyt wiele liczb |
| 6 | King Aldric (złoto) | koło poleceń (radial) Władcy; portrety w pionowych kartach z ikoną roli | złoto na każdym elemencie, gargulce, heraldyka lwa |
| 7 | Void Sovereign | timer starcia + licznik enrage obok paska bossa, ikony debuffów pod paskiem | generyczny HUD MMORPG (raid frames, DPS meter, loot ticker) |
| 8 | Relic Apparatus | minimapa jako przedmiot świata (orrery), centralny licznik zasobu, kronika jako obiekt | ornamentyka zasłania ~30% kadru, steampunk |
| 9 | Shattered Mitre | portrety z imieniem, rolą, HP + zasób, rząd zdolności; minimapa z przyciskami | iluminowany manuskrypt – zbyt dekoracyjny i jasny |

## Wnioski dla trzech kierunków
- **A · CLASSIC STRATEGY** (z 0, 1, 9): dolna konsola dowodzenia przez całą szerokość: minimapa sal (lewo) · duży żywy portret wybranej postaci (bohater lub boss) z paskami i statystykami · rząd zdolności wybranej postaci z cooldownami · siatka poleceń Władcy 3×3 (Posiłki, Wzmocnienie, Pułapka, auto, pauza, kamera, kronika). Kolumna portretów drużyny po lewej. Pasek bossa u góry z herbem. Materiał: kamień + ciemne żelazo, akcent: zimny błękit duszy.
- **B · DUNGEON OVERLORD** (z 2, 3, 6): asymetria. Lewy filar Władcy (portret Władcy, Wola, dusze, reputacja, plan, zakładki Walka/Świat/Wyprawy) zbudowany jak element architektury krypty (kość, czarny kamień). Intruzi (drużyna) jako „karty intruzów” u góry po prawej. Moce Władcy jako duże okrągłe pieczęcie w prawym dolnym rogu. Alerty kontekstowe z humorem Władcy. Pasek bossa jako „własny” boss gracza.
- **C · SOVEREIGN TACTICAL** (z 5, 7, 3): minimum ramek, maksimum pola walki. Kompaktowe moduły drużyny wg ról (tank/healer/dps) przy lewej krawędzi, pasek bossa z timerem starcia, enrage i śledzeniem faz (progi), panel „bieżące mechaniki” (cast bossa, przerywalność, cooldowny) po prawej, polecenia Władcy jako cienki pasek na dole, kronika zwijana.

Wspólna biblioteka komponentów (VIS-04) obsługuje wszystkie trzy układy i trzy motywy frakcji (Wolne Królestwa / Zjednoczone Plemiona / Władcy Krypty). Bazowy motyw prototypów: **Władcy Krypty** (gracz jest Władcą).
