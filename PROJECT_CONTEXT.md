# To The Stars — kontekst projektu i plan działania

> Status: **Rewizja wizji v2** — plan zaktualizowany po pierwszych testach gry (szerszy tor, nieregularne wydmy 2D,
> statek kosmiczny, prędkość rosnąca z postępem). Etapy 0–9 ukończone (pełna pętla, ekran startowy, HUD, noc → wschód słońca, efekty). Następny: **Etap 8b/8c — Złom i sklep** albo **10 — balans i build**.
> Nowe pomysły (menu w grze, złom, sklep, wschód słońca): sekcja 4.4 i Etapy 8–9.
> Uwagi z testu gry: sekcja 4.3.
> Bazowy projekt: `GrafikaRunner` (Unity 6000.2.14f1, URP, Test Framework 1.6.0).

---

## 1. Wizja gry (v2)

**To The Stars** — sci-fi. Żyjemy na pustynnej planecie i chcemy z niej uciec do gwiazd.

- Styl graficzny: **low poly sci-fi** (płaskie cieniowanie, piaski + chłodne akcenty statku, obce niebo).
- Gracz steruje **ścigaczem / statkiem kosmicznym** unoszącym się tuż nad piaskiem (hover).
- Teren: **szeroki tor** (~3× szerszy niż w v1) pełen **nieregularnych wydm**:
  - **pojedyncze wydmy** — można je **ominąć** albo **wjechać i z nich wyskoczyć**,
  - **wydmy grzbietowe** przecinające cały tor — **nie da się ich ominąć**, trzeba je pokonać.
- **Boost na podjazdach** — wjazd pod górę *przyspiesza* statek (nierealistyczne, ale pasuje do sci-fi
  i daje dynamiczną grę: wydmy są źródłem prędkości, a nie przeszkodą).
- Cel: dotrzeć do **wielkiej góry na końcu trasy** i wybić się z niej z prędkością
  wystarczającą do **opuszczenia atmosfery**.
- Przeszkody: na start **zwykłe skały** — uderzenie = koniec gry.

### Główna pętla rozgrywki
1. Start na pustyni → statek rusza w przód.
2. Gracz **wybiera linię jazdy**: szuka podjazdów (boost), omija lub wykorzystuje pojedyncze wydmy, pokonuje grzbiety.
3. Na grzbietach wyskakuje w powietrze; dobre lądowanie (na zjeździe) zachowuje pęd, złe go zabiera.
4. Omija skały. **Uderzenie w skałę = koniec gry.**
5. Wielka góra:
   - dojechanie do góry = **zawsze wygrana**: statek odlatuje w gwiazdy, potem napisy końcowe „Thanks for playing”.

### Zasady ruchu
- **Tylko do przodu** — prędkość postępowa ma dolny próg > 0, nie da się zawrócić.
- **Ruch na boki** w szerokim pasie (±36 m), z lekką bezwładnością (statek, nie wagonik na szynach).
- **Boost**: podjazd → przyspieszenie; zjazd → również przyspieszenie (grawitacja), ale słabsze; lot → brak boostu.
- **Docisk** (Spacja/LPM): przykleja statek do terenu (nie wyskakuje na grzbiecie → dłużej zbiera boost) i przyspiesza opadanie w powietrzu.

---

## 2. Ocena zmian v2 — czy da się to zrobić?

**Tak.** Architektura z etapów 0–2 (logika w czystym C#, Humble Object, analityczny teren zamiast fizyki Unity)
przenosi się na nową wizję. Największa zmiana to przejście terenu z **1D `h(z)`** na **2D `h(x, z)`** — od tego
zależy możliwość omijania wydm i wszystko, co z tego wynika.

| Uwaga | Wykonalność | Co się zmienia |
|---|---|---|
| 3× szerszy tor | Łatwe | Parametry: `trackHalfWidth` 12 → 36 m, szybszy i bezwładny ruch boczny, kamera mocniej podąża w bok (i oddala się z prędkością), siatka szersza (więcej wierzchołków). |
| Nieregularne wydmy (omijalne i nieomijalne) | Średnie — **największa praca** | Nowy generator terenu 2D: osobne „obiekty-wydmy” rozmieszczane z seeda + łagodny szum. Fizyka musi uwzględniać nachylenie **w bok** (zbocze wydmy). |
| Statek kosmiczny zamiast sanek | Łatwe–średnie | Nowy model low poly, unoszenie nad terenem, przechył przy skręcie. Logika ruchu bez zmian. |
| Boost na podjazdach | Łatwe w kodzie, **trudne w balansie** | Zmiana znaku jednego członu w modelu ruchu + opór kwadratowy (prędkość graniczna), żeby prędkość nie rosła w nieskończoność. |

### Fajna synergia (warto wykorzystać)
Prawdziwe wydmy są **asymetryczne**: od strony wiatru mają **łagodny, długi stok**, a od zawietrznej — **stromy uskok**.
Jeśli wiatr „wieje” wzdłuż trasy, to gracz **wjeżdża łagodnym stokiem (boost)** i **wylatuje ze stromej krawędzi** —
naturalne skocznie bez żadnej dodatkowej logiki. Pasuje idealnie do „wyskoczyć z wydmy”.

---

## 3. Potencjalne problemy i jak je rozwiązać

| # | Problem | Ryzyko | Rozwiązanie |
|---|---|---|---|
| 1 | Fizyka Rigidbody na MeshColliderze (drgania, zależność od FPS) | Wysokie | ✅ Rozwiązane w v1: własny model ruchu na analitycznej funkcji terenu. W v2 to samo, tylko `h(x, z)` + gradient. |
| 2 | **Fizyka 2D na zboczach bocznych** — statek zsuwa się z boku wydmy, sterowanie może być „pływające” | Średnie | Parametr `lateralSlopeInfluence` (jak mocno boczne nachylenie spycha statek) + `lateralGrip` (stabilizatory hover). Testy jednostkowe na sztucznych polach terenu. |
| 3 | **Ucieczka prędkości przy boost** — każdy podjazd i zjazd przyspiesza → prędkość rośnie bez końca | Wysokie | **Opór kwadratowy** `drag·v²` → naturalna prędkość graniczna zależna od tego, ile czasu spędzasz na stokach. Do tego `maxSpeed`. Testy: zbieżność do prędkości granicznej. |
| 4 | **Balans losowej trasy** — różne seedy = różna liczba podjazdów = różna trudność ucieczki | Średnie | Generator pilnuje „budżetu wydm” na odcinek (podobna suma podjazdów dla każdego seeda). Testy z **botami**: bot „dobry” (szuka podjazdów) osiąga prędkość ucieczki na N seedach, bot „bierny” — nie. |
| 5 | **Gwarancja przejezdności** — losowe wydmy + skały nie mogą zablokować trasy | Średnie | Wydmy nigdy nie zabijają (tylko skały). Generator skał gwarantuje lukę ≥ k × szerokość statku w każdym pasie z. Test na wielu seedach. |
| 6 | **Wydajność `h(x, z)`** — wiele wydm, każde zapytanie sumuje wszystkie | Niskie | Indeks przestrzenny po z (kubełki co np. 20 m) — zapytanie liczy tylko wydmy, które mogą tam sięgać. |
| 7 | **Większa siatka** — szerszy tor i drobniejsze wydmy wymagają gęstszej siatki | Średnie | Segment ~2 m; **streaming chunków** (generuj przed graczem, usuwaj za nim) — wraca z planu v1. |
| 8 | Model statku low poly | Niskie | Proceduralna siatka w kodzie (testowalna jak teren) albo ProBuilder przez MCP. |
| 9 | TDD w Unity | ✅ | Humble Object + asmdefy (zrobione w Etapie 0). |
| 10 | Kolejność scen wpisana na sztywno (`LoadScene(4)`) | Średnie | `SceneLoader` po nazwach scen (Etap UI). |
| 11 | Frame-rate dependence | ✅ | Stałe podkroki 5 ms (zrobione w Etapie 2). |
| 12 | **Domain reload wyłączony** w Enter Play Mode Options | Niskie | Unikać pól `static` ze stanem albo resetować je przez `[RuntimeInitializeOnLoadMethod]`. |

---

## 4. Decyzje

### 4.1 Podjęte
| Temat | Decyzja |
|---|---|
| Kamera | **3D zza pleców gracza**; trasa w osi Z. |
| Kierunek ruchu | **Tylko do przodu**, bez cofania; ruch na boki w pasie. |
| Uderzenie w skałę | **Koniec gry** (`EndGame`). |
| Dodatkowy warunek porażki | **Brak** (na razie). Przegrana = skała albo za mała prędkość na szczycie góry. |
| Trasa | **Losowa** przy każdej grze (seed losowany; w testach stały). |
| Szerokość toru (v2) | **~3× szersza** niż v1: pas jazdy ±36 m. |
| Teren (v2) | **2D, nieregularny**: wydmy omijalne + grzbiety nieomijalne. |
| Pojazd (v2) | **Statek kosmiczny / ścigacz hover**, klimat sci-fi. |
| Ruch (v2) | **Boost na podjazdach**. |
| Model boostu (v2) | **Ciągły**: podjazd od razu przyspiesza. Zaimplementowany jako **wymienna strategia** (`IBoostModel`), żeby w przyszłości dało się podmienić np. na boost ładowany (pasek energii + przycisk) bez przebudowy modelu ruchu. |
| Zjazdy (v2) | **Też przyspieszają** (grawitacja), ale słabiej niż boost na podjeździe. |
| Zsuwanie ze zbocza (v2) | **Słabe** — stabilizatory hover; boczne nachylenie lekko spycha statek. |
| Ruch boczny (v2) | **Lekka bezwładność** (przyspieszenie boczne + maks. prędkość boczna + wygaszanie). |
| Kamera (v2) | **Nie oddalać na stałe** mimo szerszego toru. Zamiast tego kamera **mocniej podąża za graczem na boki**, a **oddala się (i poszerza FOV) wraz z prędkością**. |
| Model statku (v2) | **Proceduralna siatka w kodzie** (`ShipMeshBuilder`, testowalna jak teren). |
| Sekcje toru | **Zostają** — rytm odcinków o różnej gęstości wydm się podoba. |
| Skalowalność | Zmiana szerokości toru (np. **10×**) ma być **zmianą parametru**, nie przebudową (patrz 4.3/3). |
| **UI w scenie** | **Całe UI to obiekty w scenie** (Canvas `UI` → panele `Hud`, `StartMenu`, `Credits`), które przesuwa się i edytuje w edytorze — **nie jest generowane z kodu w grze**. Skrypty UI trzymają tylko referencje i logikę (teksty wartości, paski, przyciski). Nowe elementy UI dodaje się jako obiekty w scenie i podpina w inspektorze. Kodowy `BuildDefaultUi` służy wyłącznie testom i jednorazowemu utworzeniu brakującej sekcji (**Create Game UI**, nie nadpisuje istniejących); **nowe elementy do istniejącej sekcji** (np. panel „Jak grać”) Create Game UI dokłada metodą typu `AddHelpUi` — tworzy tylko brakujące obiekty i nie rusza reszty (wyjątek: zrobienie miejsca przez przesunięcie elementu, który stoi w domyślnym miejscu); **żadne narzędzie nie może kasować ani przebudowywać UI w scenie**, bo zniszczyłoby ręczne zmiany. Patrz Etap 9b. |

### 4.3 Uwagi z testu gry po Etapie 3

1. **Teren za gładki / duże górki nienaturalne.** Grzbiety mają stałą wysokość na całej szerokości, idealnie gładkie stoki
   i regularne (sinusoidalne) wygięcie — wyglądają jak sztuczne wały.
   → **Etap 3b**: wielooktawowy szum (nierówności średnie + drobne zmarszczki piasku), zmienna wysokość wzdłuż grzbietu,
   wygięcie grzbietu z szumu zamiast sinusa, zaburzenie stoków, delikatne garby na płaskich odcinkach.
   Zasada: duże kształty sterują rozgrywką, drobne nierówności są niskie (nie psują przejezdności ani limitu nachylenia — testy).
2. **Kamera „skacze”, gdy przestajesz skręcać.** Przyczyny: ruch boczny jest natychmiastowy (prędkość w x skacze z 18 do 0 m/s),
   a kamera patrzy bezpośrednio na gracza (rotacja przenosi każde szarpnięcie).
   → **Etap 4**: bezwładność boczna w modelu ruchu (prędkość boczna zmienia się płynnie) + kamera na sprężynie krytycznie tłumionej
   z wygładzonym punktem patrzenia i ograniczonym przyspieszeniem; logika kamery w `Core` (`CameraRigModel`) z testami
   „brak skoku prędkości/obrotu kamery po puszczeniu skrętu”.
3. **Łatwa rozbudowa — np. 10× szerszy tor bez przepisywania.** Obecne ograniczenia:
   - gęstość wydm pojedynczych liczona **na 100 m długości** → przy szerszym torze byłoby ich proporcjonalnie mniej,
   - siatka ma jeden chunk na całą szerokość → przy 10× szerokości ~60k wierzchołków na chunk,
   - część rozmiarów (skarpy, kamera, prędkość boczna) to stałe w metrach, niezależne od szerokości.
   → **Etap 3b**: gęstość **na powierzchnię** (wydmy / 10 000 m²), chunki w siatce 2D (x × z) + streaming w obu osiach,
   prędkość boczna i rozmiary pochodne wyrażone względem szerokości tam, gdzie ma to sens, walidacja ustawień,
   test skalowania (tor ×10: liczba wydm rośnie ~×10, reguły nadal spełnione, generowanie mieści się w budżecie czasu).

### 4.4 Uwagi i pomysły po Etapie 5

1. **Statek jako zwykły model** (nie tylko kod) → ✅ zrobione (prefab + siatka + OBJ, patrz Etap 5).
2. **Statek za gruby, stateczniki za małe i „nieprzyczepione”** → ✅ zrobione (smuklejszy kadłub, wyższe stateczniki na końcach skrzydeł).
3. **Menu w grze** — zamiast osobnej sceny menu: start w scenie gry, kamera pokazuje statek na starcie (widok „hangar / lądowisko”),
   jeden duży przycisk **ESCAPE!** → statek rusza, kamera płynnie przechodzi za statek. → **Etap 8**.
4. **Złom (coiny) do zbierania** na trasie — waluta zapisywana między grami. → **Etap 8b**.
5. **Sklep z ulepszeniami / boostami** — w menu z boku statku; kamera obraca się w stronę sklepu, kupujesz za złom.
   Ulepszenia modyfikują parametry z `GameTuning` (np. +boost, +maks. prędkość, +sterowność), mogą też odblokować inną
   strategię `IBoostModel` (np. boost ładowany). → **Etap 8c**.
6. **Start w nocy → wschód słońca** jako epicki moment chwilę po starcie (pomysł „na później”). → **Etap 9**.

### 4.5 Sterowanie v3 (pomysły po Etapie 5) → Etap 5b
1. **Dash w bok**: Shift + A/D → **natychmiastowy teleport** w lewo/prawo (6.6 m; decyzja 2026-12-02 — animowany odskok wyglądał dziwnie; wcześniej ~6–8 m w ~0.2 s), z **cooldownem** (np. 1.5 s);
   pomaga omijać skały. Działa na ziemi i w powietrzu; nie wyprowadza poza pas toru.
2. **Dive jednym kliknięciem**: Spacja w powietrzu = nurkowanie w dół **aż do lądowania** (nie trzeba trzymać), mocniejsze niż obecny docisk.
   Wizualnie: pochylenie dziobu w dół **ograniczone** (np. maks. ~20–25°), żeby statek nie wyglądał dziwnie.
3. **Usunięcie docisku na ziemi**: obecnie trzymanie Spacji na ziemi zwiększa grawitację przy regule oderwania
   (statek „przykleja się” do grzbietu zamiast z niego wylecieć), co zmienia prędkość na krawędziach wydm — do usunięcia.
   Spacja działa tylko w powietrzu (dive). *(Interpretacja potwierdzona.)*

### 4.6 Uwagi po Etapie 6
1. Skały daleko i za graczem nie powinny być renderowane → ✅ streaming + pula (Etap 6, poprawki 2).
2. Skały jako obiekty → ✅ są (instancje prefabów `Rock_0..2` pod `Obstacles/Rocks`; tylko te w pobliżu gracza).
3. Usunąć boost na górkach; górki nie mogą za bardzo spowalniać; prędkość ma rosnąć z postępem gry → ✅ `ProgressiveSpeed`.
4. Dash: wolniejsze ładowanie, szybsze wykonanie, nie wylatywać poza mapę → ✅ (cooldown 3 s, 0.12 s; krawędź toru zatrzymuje).
5. **Pomysł: hologramy przy trzymaniu Shift** — po lewej i prawej półprzezroczyste „duchy” statku pokazujące, gdzie wylądujemy po dashu
   (z uwzględnieniem krawędzi toru i ruchu do przodu w czasie dasha); przygaszone / ukryte, gdy dash się ładuje. → **Etap 5c**.
6. Wniosek techniczny: presety trzymają stare wartości przy zmianie domyślnych — rozważyć **wersjonowanie presetów** (pole `version` w `GameTuning`
   + migracja w `OnValidate`) albo przycisk „Zresetuj do domyślnych” w Inspectorze.

### 4.7 Rozgrywka jest „miałka” — więcej decyzji (po Etapie 6)
Diagnoza: jedno zagrożenie (skały) i jedna odpowiedź (skręt / dash); latanie jest zawsze bezpieczne, skok niczego nie kosztuje.
Każdy nowy przeciwnik ma wymuszać **inną** odpowiedź.

**Wybrane (uwagi gracza):**
1. **Mniej skał, ale szerszych** — wydłużone skały i **ściany skalne z przerwą** → dash / skręt przez przerwę (przerwa zawsze przejezdna).
2. **Latające drony** na wysokości skoku nad grzbietami wydm → latanie przestaje być bezpieczne, **nurkowanie** (Spacja) ma sens.
3. **Crawler** — ruchomy przeciwnik na ziemi patrolujący prawo–lewo → wyczucie czasu.

**Wybrane z propozycji:**
- (2) **Złom w ryzykownych miejscach** — nad grzbietami między dronami, w przerwach ścian skalnych, na trasie crawlera (gracz sam decyduje o ryzyku).
- (5) **Sekcje tematyczne** — każda sekcja toru ma dominujący typ zagrożenia (pole skał / strefa dronów / kanion crawlerów / spokojny odcinek),
  im dalej, tym ciaśniejsze mieszanki → tempo i poczucie progresji.
- (6) **Czytelne ostrzeżenia** — cień drona na piasku przed nim, migające światła dronów i crawlerów, ściany widoczne z daleka;
  przy 70 m/s gracz musi zdążyć zareagować (gra ma być trudna, ale uczciwa).

**Odrzucone na razie:** bonus za przelot „o włos”, bonus za lądowanie zgodne ze zboczem, bariery przelatywane dashem.

---

## 5. Architektura (v2)

```
Assets/
  Scripts/
    Core/                       (ToTheStars.Core.asmdef — czysty C#, testy EditMode)
      Terrain/
        ITerrainField.cs          Height(x,z), Gradient(x,z) [+ ewentualnie druga pochodna kierunkowa]
        DuneFeature.cs            pojedyncza wydma: środek, długość, szerokość, wysokość, asymetria, krzywizna grzbietu
        DuneLayoutGenerator.cs    rozmieszcza wydmy z seeda wg reguł (strefy, odstępy, budżet, typy)
        DuneField.cs              h = szum bazowy + Σ wydmy + góra końcowa (+ indeks przestrzenny po z)
        BankedSurface.cs          (zamiast TerrainSurface) skarpy poza pasem jazdy
        TerrainMeshBuilder.cs     ✅ bez zmian (już przyjmuje h(x,z))
        DuneProfile.cs            (v1) → zostaje jako źródło łagodnego falowania bazowego / do usunięcia
      Player/
        PlayerState.cs            pozycja 3D + prędkość 3D + Airborne
        PlayerMotionModel.cs      opór kwadratowy, gradient 2D, ruch boczny z bezwładnością; boost delegowany do IBoostModel
        IBoostModel.cs            strategia boostu: Acceleration(kontekst: nachylenie, prędkość, wejście, w powietrzu, dt)
        ContinuousSlopeBoost.cs   podjazd → przyspieszenie (domyślna); w przyszłości np. ChargedBoost (pasek + przycisk)
        LaunchRule.cs             ✅ bez zmian (reguła działa dla dowolnego kierunku)
      Ship/
        ShipMeshBuilder.cs        proceduralny model low poly statku (MeshData)
      Obstacles/ ...              ObstaclePlacer (gwarancja luki), ObstacleHitRule
      Game/ ...                   EscapeEvaluator, GameStateMachine, ScoreCalculator
      Simulation/
        Bots.cs                   boty testowe („dobry” / „bierny”) do testów balansu
    Runtime/                    (ToTheStars.Runtime.asmdef — cienkie MonoBehaviour)
      Terrain/TerrainGenerator.cs   + streaming chunków
      Player/PlayerController.cs    + unoszenie nad terenem, przechył przy skręcie
      Ship/ShipVisual.cs            model, świecenie silników
      CameraRig/CameraFollow.cs     + silniejsze podążanie w bok, dystans i FOV rosnące z prędkością
      ...
  Tests/EditMode, Tests/PlayMode
```

### Model terenu v2 (szkic)
```
h(x, z) = B(x, z)                    — łagodny szum bazowy (1–2 m), nieregularność
        + Σ Dᵢ(x, z)                 — wydmy
        + M(z)                       — wielka góra (na całą szerokość)
```
- **Wydma grzbietowa** (nieomijalna): szerokość > szerokość toru, grzbiet lekko falujący w osi x,
  profil asymetryczny (łagodny wjazd 30–60 m, stromy zjazd 8–20 m), wysokość 4–10 m.
- **Wydma pojedyncza** (omijalna): szerokość 10–30 m, kształt kopuły/półksiężyca, wysokość 3–12 m.
- **Reguły generatora**: płaski start, brak wydm tuż przed górą, min. odstępy, limit nachylenia stoku wjazdowego,
  rytm odcinków (spokojne ↔ gęste), co najmniej jeden grzbiet na X metrów, budżet podjazdów na odcinek.
- Każda wydma ma **zwarty nośnik** (poza swoim prostokątem = 0) i gładkie (C1/C2) brzegi → analityczny gradient.

### Model ruchu v2 (szkic)
- Stan: pozycja (x, y, z), prędkość (vx, vy, vz), `Airborne`.
- Na ziemi, nachylenie w kierunku jazdy `s∥`, boczne `s⊥` (z gradientu):
  - `a∥ = boost.Acceleration(...) − drag₂·v²`; dla `ContinuousSlopeBoost`: podjazd `+k_boost·g·sin θ∥`,
    zjazd `+k_down·g·|sin θ∥|` z `k_down < k_boost` (oba przyspieszają, podjazd mocniej; wagi do strojenia)
  - Model ruchu nie wie, jaki boost jest używany — dostaje `IBoostModel` w konstruktorze (wymiana bez przebudowy).
  - `a⊥ = steer·lateralAccel − lateralSlopeInfluence·g·sin θ⊥ − lateralGrip·vx`
- Oderwanie: `LaunchRule` na prędkości pionowej wynikającej z gradientu (bez zmian koncepcyjnie).
- Lądowanie: rzut prędkości na płaszczyznę styczną (normalna z gradientu).
- Zawsze do przodu: `vz ≥ minForwardSpeed`; `|x| ≤ trackHalfWidth`.
- Unoszenie statku (`hoverHeight`) — czysto wizualne, fizyka liczy kontakt z powierzchnią.

---

## 6. Podejście TDD

> **Zasada projektu: pracujemy w TDD (test driven development).** Każda nowa funkcja i każda zmiana zachowania zaczyna się od testu:
> najpierw test (czerwony), potem minimalna implementacja (zielony), potem porządki. Dotyczy także oprawy graficznej — logika
> (kolory, krzywe, odległości, rozmieszczenie) siedzi w testowalnych modelach w `Core/`, a komponenty Unity i shadery tylko ją wykonują
> (Humble Object); integrację sprawdzają testy PlayMode. Nie zostawiamy czerwonych testów — test, który przestał mieć sens, zmieniamy
> świadomie (z opisem w tym pliku), a nie wyłączamy.

- Cykl **Red → Green → Refactor** dla każdej klasy z `Core/`.
- **Zmiana zachowania = najpierw zmiana testu.** Np. `Step_OnUphill_DecreasesSpeed` (v1) zostaje zastąpiony
  przez `Step_OnUphill_IncreasesSpeed` (boost) — test czerwony → zmiana modelu → zielony.
- Testy v1 na profilach 1D zostają jako przypadek szczególny (pole niezależne od x) — pilnują, że przebudowa nie psuje podstaw.
- Testy **EditMode** (szybkie), **PlayMode** tylko integracja.
- Konwencja: `Metoda_Warunek_OczekiwanyWynik`.

### Nowe testy (v2)
- `DuneFeature`: `Height_OutsideFootprint_IsZero`, `Height_AtCrest_EqualsFeatureHeight`, `Gradient_MatchesNumericalDerivative`,
  `WindwardSlope_IsGentlerThanSlipFace`.
- `DuneLayoutGenerator`: `SameSeed_SameLayout`, `NoDunesInStartZone`, `NoDunesBeforeMountain`, `RidgesSpanWholeTrack`,
  `AtLeastOneRidgeEvery_N_Meters`, `SingleDunesFitInsideTrack`, `WindwardSlopes_NeverExceedLimit`, `ClimbBudget_SimilarAcrossSeeds`.
- `DuneField`: `Gradient_MatchesNumericalDerivative_ForManySeeds`, `IsContinuous`, `SpatialIndex_GivesSameResultAsBruteForce`.
- `ContinuousSlopeBoost`: `Uphill_GivesPositiveAcceleration`, `Downhill_AcceleratesLessThanUphill`, `Flat_NoBoost`, `InAir_NoBoost`.
- `PlayerMotionModel` + `IBoostModel`: `Step_UsesInjectedBoostModel` (fałszywa strategia → przewidywalny wynik),
  `Step_WithZeroBoostModel_BehavesLikePlainPhysics`.
- `PlayerMotionModel` v2: `Step_OnUphill_IncreasesSpeed`, `Step_OnConstantSlope_ConvergesToTerminalSpeed`, `Step_InAir_NoBoost`,
  `Step_OnDuneSide_DriftsDownhillSideways`, `Step_SteerInput_AcceleratesUpToMaxLateralSpeed`, `Step_NoSteer_LateralSpeedDecays`,
  `Landing_ProjectsVelocityOntoTangentPlane`, `Step_DiveOverCrest_StaysGrounded` (docisk = dłuższy boost).
- Boty: `GoodBot_ReachesEscapeSpeed_OnMostSeeds`, `PassiveBot_DoesNotReachEscapeSpeed`.
- `ShipMeshBuilder`: poprawne normalne/winding, symetria względem osi X, rozmiar w zadanych granicach.
- `ObstaclePlacer`: `AlwaysLeavesPassableGap`, `SameSeed_SameLayout`, `NoRocksOnFinalMountain`.

---

## 7. Plan implementacji (etapy, v2)

### Etap 0 — Przygotowanie ✅
- [x] Zacommitowany stan wyjściowy, nazwa produktu „To The Stars”, asmdefy (`Core`, `Runtime`, `Tests.EditMode`, `Tests.PlayMode`), testy smoke Red → Green.

### Etap 1 — Teren v1 (TDD) ✅
- [x] `DuneProfile` (h(z): płaski start, wydmy z sinusoid, góra `P·t³`), `TerrainSurface` (skarpy), `TerrainMeshBuilder` (flat shading),
      `TerrainGenerator` (chunki 50 m, losowy seed), materiał `Sand.mat`. 26 EditMode + 3 PlayMode.

### Etap 2 — Ruch gracza v1 (TDD) ✅
- [x] `PlayerMotionModel` (grawitacja na zboczu, docisk, `LaunchRule`, lądowanie z rzutem na zbocze, zawsze do przodu, podkroki 5 ms),
      `PlayerController`, `DevicePlayerInput`, `CameraFollow`, `PlayerSled` z prymitywów. +26 EditMode + 5 PlayMode.
- Wnioski z testu gry → rewizja v2 (ta wersja dokumentu).

### Etap 3 — Teren 2D: szeroki tor i nieregularne wydmy (TDD) ✅
- [x] `ITerrainField` + `TerrainSample` (wysokość, ∂h/∂x, ∂h/∂z); adapter `ProfileField` (profil 1D → pole 2D) — stare testy ruchu działają bez zmian.
- [x] `DuneFeature`:
  - **Ridge** (nieomijalny): `H·Px(x)·Pz(z − crest(x))`, pełna wysokość na całej szerokości toru, grzbiet falujący (`A·sin`), wygaszanie na końcach w skarpach.
  - **Single** (omijalna): zaokrąglony pagórek `H·S(1 − (u² + v²))` — szeroka podstawa, rogi półksiężyca (`horn·u²`).
  - Obie asymetryczne: łagodny podjazd (windward), stromy zjazd (slip) → naturalne skocznie. Analityczny gradient, zwarty nośnik.
  - `SlopeCoefficient(kind)`: 1.875 (Ridge), 2.726 (Single) → `MaxWindwardSlope = k·H/windward`.
- [x] `DuneLayoutGenerator`: grzbiety co losową przerwę (zawsze ≥ 3), potem wydmy pojedyncze losowane **tylko w wolnych przerwach** między grzbietami,
      docelowa liczba na odcinek wg rytmu (`singlesPer100m × gęstość odcinka`), gwarantowane minimum (`singleMinCount = 8`).
      Reguły: brak wydm na starcie i przed górą, brak nakładania footprintów, **dokładne** sprawdzenie przejazdu ≥ `minPassGap` obok wydm pojedynczych
      (sprawdzane na krawędziach aktywności, nie próbkowane), limit nachylenia podjazdu.
- [x] `DuneField`: szum bazowy (wygaszony na starcie / przed górą) + wydmy + góra `P·t³` na całą szerokość; **indeks przestrzenny** (kubełki 25 m).
- [x] `BankedSurface` (zastępuje `TerrainSurface`): pas ±36 m = dokładnie pole terenu, skarpy poza nim.
- [x] `TerrainGenerator`: pole 2D, siatka 2 × 2 m, **streaming chunków** wokół gracza (450 m przed, 60 m za, ≤ 2 chunki/klatkę); bez celu buduje całą trasę.
- [x] Tymczasowo (do Etapu 4): `PlayerMotionModel` działa na `ITerrainField` (wysokość i nachylenie wzdłuż z w punkcie (x, z)); `lateralSpeed` 18, kamera `lateralFollow` 0.85.
- [x] Usunięte: `DuneProfile`, `DuneSettings`, `TerrainSurface` (+ ich testy; wymagania przeniesione do testów `DuneField` / `BankedSurface`).
- Testy: 71 EditMode (nowe: `DuneFeatureTests`, `DuneLayoutGeneratorTests`, `DuneFieldTests`, `ProfileFieldTests`, `BankedSurfaceTests`) + 10 PlayMode (m.in. streaming).
- Średnio ~12 wydm pojedynczych + 4 grzbiety na trasę (sprawdzone na 40 seedach).
- ✅ Kamień milowy: w scenie widać szeroki tor z wydmami, które da się ominąć, i grzbietami przez całą szerokość.
- Do Etapu 9: koniec streamowanego terenu i krawędź świata widoczne bez mgły; oświetlenie słabo pokazuje łagodne stoki.

### Etap 3b — Naturalny teren i skalowalność (TDD) ✅
**Zrobione:**
- [x] `ValueNoise` (szum 1D/2D z analitycznym gradientem, `Fractal1D`) + `FractalNoise2D` (fBm: 4 oktawy, amplituda 1.6 m,
      najniższa fala 50 m, najdrobniejsza ~5 m; znane ograniczenia `Amplitude` i `MaxSlope`). Zastępuje pojedynczy szum bazowy w `DuneField`.
- [x] Grzbiety: wysokość zmienna wzdłuż grzbietu (±35%, szum 1D), wygięcie grzbietu z szumu (≥ 30% maks., nigdy proste);
      `LimitHeight` uwzględnia wahania wysokości, więc limit nachylenia podjazdu nadal obowiązuje.
- [x] Wydmy pojedyncze: nieregularny kontur (przesunięcie grzbietu z szumu, do 2 m) + rogi półksiężyca.
- [x] Skalowalność: gęstość wydm **na 10 000 m²** (`singlesPer10000m2`, `singleMinPer10000m2` → `MinimumSingleCount` z wolnej powierzchni),
      szerokość grzbietu = `trackHalfWidth + ridgeExtraHalfWidth`, `DuneFieldSettings.Validate()` z czytelnymi komunikatami
      (m.in. „tor za wąski na najszerszą wydmę + przejazd”).
- [x] `TerrainGenerator`: chunki 50 × 50 m w siatce 2D (x × z), streaming w obu osiach (450 m przód, 60 m tył, 250 m na boki),
      budowa od najbliższych; `FieldSettings` do zmiany szerokości przed `Generate`.
- [x] Scena: zresetowane zapisane w scenie ustawienia toru (scena trzymała stare wartości i przesłaniała nowe domyślne).
- Testy: 85 EditMode (+`NoiseTests`, nowe w `DuneFeatureTests` / `DuneLayoutGeneratorTests` / `DuneFieldTests`:
  nieregularność grzbietów, nierówność płaskich odcinków, walidacja, skalowanie ×10, budżet czasu) + 11 PlayMode
  (+`Streaming_WideTrack_KeepsChunkCountBounded`).
- Wniosek na przyszłość: po zmianie domyślnych wartości w klasach `[Serializable]` sprawdzić, czy scena nie trzyma starych.

**Pierwotny plan:**
- **Nierówności** (uwaga 4.3/1):
  - `DetailNoise`: wielooktawowy szum z analitycznym gradientem (średnie garby 0.5–1.5 m, drobne zmarszczki 0.1–0.3 m).
  - Grzbiety: wysokość zmienna wzdłuż x (szum), wygięcie grzbietu z szumu (zamiast czystego sinusa), lekko nieregularne stoki.
  - Wydmy pojedyncze: lekka losowa deformacja konturu (nie idealne elipsy).
  - Testy: gradient = pochodna numeryczna, nachylenie podjazdów nadal ≤ limit (z marginesem na szum), przejezdność bez zmian,
    „grzbiet nie ma stałej wysokości na całej szerokości”.
- **Skalowalność** (uwaga 4.3/3):
  - `DuneFieldSettings`: gęstość wydm pojedynczych na powierzchnię; wartości pochodne od `trackHalfWidth` (np. szerokość grzbietu, zasięg skarp).
  - `TerrainGenerator`: chunki 2D (x × z), streaming w obu osiach, rozmiar chunka niezależny od szerokości toru.
  - Walidacja ustawień (czytelne błędy zamiast dziwnego terenu).
  - Testy: `Layout_ScalesWithTrackWidth` (tor ×10 → wydm ~×10, reguły spełnione), `Streaming_WideTrack_KeepsChunkCountBounded`,
    budżet czasu generowania pola i chunka.
- ✅ Kamień milowy: teren wygląda naturalnie; zmiana szerokości toru to zmiana jednej liczby w Inspectorze.

### Etap 4 — Ruch v2: boost i fizyka 2D + płynna kamera (TDD) ✅
**Zrobione:**
- [x] `IBoostModel` + `BoostContext` (nachylenie, prędkość, grawitacja, wejście, lot) — strategia wstrzykiwana do modelu;
      `ContinuousSlopeBoost` (podjazd `+1.4·g·sinθ`, zjazd `+0.6·g·|sinθ|`, w powietrzu 0), `RealisticSlope` (`−g·sinθ`, punkt odniesienia),
      `BoostType` + `BoostFactory` → wybór w Inspectorze `PlayerController`. Nowa strategia = nowa klasa + wpis w enumie.
- [x] `PlayerMotionModel` v2 na `ITerrainField`: opór liniowy + **kwadratowy** (prędkość graniczna), docisk działa w powietrzu
      i na regułę oderwania (nie na boost), **bezwładność boczna** (przyspieszenie 60 m/s², wygaszanie 4/s, maks. 16 m/s),
      słabe spychanie przez boczne nachylenie (30% g), słabszy skręt w powietrzu (50%), oderwanie z gradientu 2D,
      lądowanie = rzut prędkości na płaszczyznę styczną, krawędź toru zatrzymuje ruch boczny.
- [x] Poprawka fizyki: lot liczony dokładnym wzorem rzutu w podkroku (`y += vy·dt − ½g·dt²`). Półjawny Euler „spadał” 2× szybciej
      w pierwszym podkroku i statek lądował w tym samym podkroku, w którym się oderwał (wykryte testem docisku na grzbiecie).
- [x] `PlayerState` z `VX`; obrót statku wg pełnego wektora prędkości (odchyla się przy skręcie).
- [x] `Core/CameraRig/CameraRigModel`: krytycznie tłumiona sprężyna dla x/y i punktu patrzenia (prędkość kamery ciągła → brak
      szarpnięć), sztywne z, dystans / wysokość / FOV rosną płynnie z prędkością (z limitami), twarde „nigdy pod terenem”.
      `CameraFollow` = Humble Object (podaje pozycję i prędkość gracza, ustawia transform i FOV).
- [x] Scena: zresetowane zapisane ustawienia `PlayerController` (scena znowu trzymała stare wartości) i nowe ustawienia kamery.
- Testy: 107 EditMode (+`BoostModelTests`, przepisane `PlayerMotionModelTests`, +`CameraRigModelTests`) + 12 PlayMode (+`CameraFollowTests`).
- Do balansu (Etap 10): asymetryczny boost sprawia, że **każda** nierówność (także drobny szum) lekko przyspiesza — do obserwacji;
  w razie potrzeby próg nachylenia, poniżej którego boost nie działa.

**Pierwotny plan:**
- **Kamera** (uwaga 4.3/2): `CameraRigModel` w `Core` (sprężyna krytycznie tłumiona, wygładzony punkt patrzenia, dystans/FOV od prędkości,
  mocniejsze podążanie w bok); `CameraFollow` tylko ustawia transform. Testy: brak skoków po puszczeniu skrętu, ciągłość prędkości kamery.
- Najpierw zmiana testów (boost, opór kwadratowy, boczne nachylenie, bezwładność boczna), potem model.
- `IBoostModel` + `ContinuousSlopeBoost` (strategia wstrzykiwana do modelu; wybór w Inspectorze `PlayerController`).
- Model na `ITerrainField`; `PlayerState` z prędkością 3D.
- Boty symulacyjne + testy balansu na wielu seedach.
- ✅ Kamień milowy: dynamiczna jazda — wydmy dają prędkość, grzbiety wyrzucają w powietrze.

### Etap 4b — GameTuning: jedno miejsce na strojenie ✅
- [x] `Runtime/Config/GameTuning` (ScriptableObject, menu *Create → To The Stars → Game Tuning*): tor i wydmy (`DuneFieldSettings`),
      skarpy, ruch (`MotionSettings`), typ i parametry boostu, kamera (`CameraRigSettings`); `IsValid` + ostrzeżenie w konsoli
      przy błędnych wartościach (gra nie jest wtedy przebudowywana).
- [x] `GameConfig` (obiekt w scenie) — pole z **aktywnym presetem**; przełączenie presetu w trakcie gry działa od razu.
- [x] `TuningBinding` — wspólna subskrypcja aktywnego presetu i jego zmian dla komponentów.
- [x] `TerrainGenerator`, `PlayerController`, `CameraFollow` **nie trzymają już strojenia w scenie** (koniec problemu „scena trzyma stare wartości”);
      bez `GameConfig` (testy) używają wartości domyślnych.
- [x] Zmiany na żywo: kamera — od razu; ruch / boost — przebudowa modelu bez restartu jazdy;
      teren — regeneracja z tym samym seedem **tylko gdy zmieniły się ustawienia terenu** (porównanie migawki JSON).
- [x] Presety: `Assets/Settings/Tuning/Default.asset`, `Assets/Settings/Tuning/Fast.asset` (mniejszy opór, mocniejszy boost, gęstsze wydmy).
- Testy: 112 EditMode (+`GameTuningTests`, w tym „wszystkie presety w projekcie są poprawne”) + 18 PlayMode (+`GameTuningIntegrationTests`).
- Zmiany w presecie zrobione w trybie Play **zostają** (to asset) — dobre do strojenia; do eksperymentów warto zrobić kopię presetu.

### Etap 5 — Statek kosmiczny ✅
**Zrobione:**
- [x] `Core/Ship/ShipMeshBuilder` → `ShipMeshParts` (kadłub, akcent, kabina, dysze + pozycje dysz): klinowy kadłub, skrzydła
      ze statecznikami, kabina, 2 sześciokątne silniki; ~90 trójkątów, płaskie cieniowanie, symetria względem x
      (ściany definiowane dla prawej połowy i odbijane, winding z wektora „na zewnątrz”), dziób w +z, spód na y = 0, ~4 × 3.3 × 1.1 m.
- [x] `Core/Ship/ShipPose` + `ShipVisualSettings`: przechył w stronę skrętu (maks. 28°), unoszenie 0.6 m z bujaniem (bez bujania w locie),
      moc świecenia silników zależna od prędkości.
- [x] `Runtime/Ship/ShipVisual`: siatka z 4 submeshami, wygładzony przechył, unoszenie, emisja silników przez `MaterialPropertyBlock`;
      materiały zastępcze, gdy nie przypisano (testy).
- [x] `GameTuning` ma sekcję „Statek (wygląd)”; `PlayerController.yawInfluence` (0.35) — dziób tylko lekko skręca w stronę ruchu bocznego.
- [x] Scena: `PlayerSled` → `PlayerShip` z dzieckiem `ShipVisual`; materiały `ShipHull`, `ShipAccent`, `ShipCanopy`, `ShipEngine` (emisja);
      usunięte `PlayerBody`/`PlayerAccent`.
- Testy: 126 EditMode (+`ShipMeshBuilderTests`, `ShipPoseTests`) + 21 PlayMode (+`ShipVisualTests`: siatka, unoszenie nad terenem, przechył i powrót).
- Do Etapu 9: dysze świecą słabo bez bloomu (postprocessing), brak smug/cząsteczek.

**Poprawki po teście (uwagi 4.4/1–2):**
- [x] Statek jako **zwykły model w projekcie**: `Assets/Models/Ship/Ship.prefab` (MeshFilter + MeshRenderer + materiały + `ShipVisual`),
      siatka `ShipMesh.asset`, kopia do Blendera `Ship.obj` (eksporter `Core/Ship/ObjExporter` — zamiana układu Unity → OBJ).
      Narzędzie: **Tools → To The Stars → Bake Ship Model** (`Assets/Editor/ShipModelBaker.cs`, asmdef `ToTheStars.Editor`);
      ponowne wypiekanie aktualizuje pliki z zachowaniem GUID-ów. Statek widać w scenie bez uruchamiania gry.
- [x] `ShipVisual` nie podmienia siatki, jeśli model ją ma (proceduralnie tylko awaryjnie, np. w testach); `ShipMeshFactory` wspólne dla gry i narzędzia.
- [x] Kształt: kadłub smukły i płaski (szer. 1.2 m, wys. ~0.8 m, dł. 4.2 m), stateczniki 0.75 m, odchylone do tyłu,
      **stojące na krawędzi końca skrzydła** (podstawa na całej długości końcówki).
- Testy: 133 EditMode (+`ObjExporterTests`, `ShipModelAssetTests`, nowe testy proporcji i osadzenia stateczników) + 22 PlayMode.

**Pierwotny plan:**
- `ShipMeshBuilder` (low poly, testy siatki) albo ProBuilder — wg decyzji 4.2/5.
- `ShipVisual`: unoszenie nad piaskiem z lekkim „bujaniem”, przechył przy skręcie, pochylenie wg zbocza, świecące silniki.
- Kamera: bez stałego oddalenia — mocniejsze podążanie za graczem na boki; dystans i FOV rosną z prędkością.
- Usunięcie `PlayerSled`.

### Etap 5b — Sterowanie v3: dash, dive jednym kliknięciem (TDD) (sekcja 4.5) ✅
**Zrobione:**
- [x] `PlayerInput`: oś skrętu + zdarzenia jednorazowe `DivePressed`, `Dash` (−1/+1); `InputEventLatch` buforuje kliknięcia z `Update`
      do najbliższego kroku fizyki (nie gubi i nie dubluje). `IPlayerInputSource.Poll()` wołane co klatkę przez `PlayerController`.
- [x] `DevicePlayerInput`: Shift + A/D (←/→) lub LB/RB = dash; Spacja / LPM / A = nurkowanie.
- [x] `PlayerState`: `Diving`, `DashTimeLeft`, `DashCooldownLeft`, `DashDirection` (+ metody `WithMotion/WithDiving/WithDash`).
- [x] `PlayerMotionModel`: zdarzenia stosowane raz na `Step` (nie na podkrok); dash = stała prędkość boczna 32 m/s przez 0.2 s (~6.4 m),
      potem powrót do normalnego limitu prędkości bocznej, cooldown 1.5 s, krawędź toru zatrzymuje; nurkowanie tylko w powietrzu,
      kasuje ruch w górę, grawitacja × 4 do lądowania; **na ziemi zawsze zwykła grawitacja** (usunięty docisk przy regule oderwania).
- [x] `ShipPose.TargetPitch` (limit: 22° w dół, 30° w górę) + `ShipVisual` pochyla model; `PlayerController` obraca obiekt gracza tylko w poziomie.
- [x] Debug na ekranie: stan nurkowania i cooldown dasha.
- [x] Presety `Default`/`Fast`: poprawione `diveGravityMultiplier` (asset trzymał starą wartość 2.5 — ta sama pułapka co ze sceną).
- Testy: 145 EditMode (+`InputEventLatchTests`, testy dasha / nurkowania / pochylenia, przepisane testy docisku) + 22 PlayMode.
- Wniosek: po zmianie **znaczenia** istniejącego parametru (nie tylko nowego pola) poprawić też presety `GameTuning`.

**Pierwotny plan:**
- `PlayerInput`: zdarzenia jednorazowe (`DashLeft`, `DashRight`, `DivePressed`) obok osi skrętu; `DevicePlayerInput` wykrywa naciśnięcia
  (Shift + A/D, Spacja/LPM/przycisk pada) — w `FixedUpdate` nie wolno zgubić kliknięcia z `Update` (bufor zdarzeń).
- `PlayerState`: `DashTimeLeft`, `DashCooldownLeft`, `DashDirection`, `Diving`.
- `PlayerMotionModel`:
  - dash: ~~prędkość boczna `dashSpeed` przez czas trwania~~ → od 2026-12-02 **teleport** o `dashDistance` (patrz Etap 5c);
    cooldown blokuje kolejny dash; krawędź toru zatrzymuje dash;
  - dive: kliknięcie w powietrzu włącza tryb nurkowania (`diveGravityMultiplier` większy niż dotąd), wyłącza się przy lądowaniu;
    na ziemi kliknięcie nic nie robi;
  - usunięcie wpływu docisku na regułę oderwania na ziemi (zawsze zwykła grawitacja).
- `MotionSettings` / `GameTuning`: `dashDistance` (wcześniej `dashSpeed`, `dashDuration`), `dashCooldown`, `diveGravityMultiplier`.
- Wygląd: `ShipPose.TargetPitch` — pochylenie dziobu wg prędkości z limitem w dół (np. 22°) i w górę; `PlayerController` przestaje
  obracać statek pełnym wektorem prędkości.
- Testy: dash przesuwa o oczekiwany dystans, cooldown blokuje drugi dash, dash zatrzymuje się na krawędzi, dive trwa do lądowania
  bez trzymania przycisku, dive na ziemi nic nie robi, na grzbiecie z wciśniętą Spacją statek wylatuje tak samo jak bez niej,
  pochylenie nigdy nie przekracza limitu; PlayMode: krótkie kliknięcie między klatkami fizyki nie ginie.
- HUD (Etap 8): wskaźnik cooldownu dasha.

### Etap 5c — Hologramy podglądu dasha (TDD) (uwaga 4.6/5) ✅
- [x] `Core/Player/DashPredictor`: symuluje dash **tym samym modelem ruchu** co gra (`PlayerMotionModel.Step`, te same podkroki) —
      wynik zawsze zgodny z prawdziwym dashem (krawędź toru, teren, lot, ruch do przodu). Cooldown pomijany (podgląd „gdy będzie gotowy”).
      Sprawdza przeszkody po drodze (8 odcinków, `ShipSweep` w czasie, w którym statek tam będzie — także drony i crawlery) → `Blocked`.
- [x] `IPlayerInputSource.DashPreviewHeld` (domyślnie false); `DevicePlayerInput`: trzymany Shift lub lewy spust pada.
- [x] `PlayerController.PredictDash(dir)`, `DashReady`, `DashPreviewHeld`.
- [x] `Runtime/Ship/DashHologram`: dwie kopie modelu statku (ta sama siatka) w miejscach końca dasha w lewo/prawo;
      **turkus = droga wolna, czerwony = dash wpadnie na przeszkodę**; przygaszone (×0.3), gdy dash się ładuje; płynne pojawianie/znikanie.
- [x] Shader `ToTheStars/Hologram` (`Assets/Shaders/Hologram.shader`): przezroczysty, poświata na krawędziach, **ZTest Always** —
      hologram widać także wewnątrz/za skałą (czerwone ostrzeżenie nie chowa się w przeszkodzie). Materiał `DashHologram.mat`.
- Testy: 236 EditMode (+6 `DashPredictorTests`: zgodność z prawdziwym dashem, symetria, krawędź toru, cooldown, przeszkoda, przeszkoda ruchoma)
  + 38 PlayMode (+5 `DashHologramTests`: ukryte bez Shift, pozycje = koniec dasha, model statku, przygaszenie przy cooldownie, znikanie).

**Poprawki po teście (2026-12-02):**
- [x] **Dash = natychmiastowy teleport w bok** o `dashDistance` (6.6 m, przycięty do toru) — animowany odskok wyglądał dziwnie.
      Przeszkody po drodze nie mają znaczenia (można „przeskoczyć” przez skałę), liczy się miejsce docelowe. Prędkości bez zmian;
      na ziemi statek staje na terenie w nowym miejscu, w powietrzu zachowuje wysokość (chyba że cel jest pod terenem → ląduje).
      `PlayerMotionModel.ApplyEvents` publiczne: kontroler stosuje zdarzenia przed krokiem, a odcinek zderzenia i interpolacja
      zaczynają się w miejscu docelowym (bez „przesuwania” modelu). Usunięte `dashSpeed`, `dashDuration`, `DashTimeLeft`, `DashDirection`.
- [x] Podgląd: cel teleportu + sprawdzenie zderzeń przez `LookAhead` = 0.15 s lotu od celu (także przeszkody ruchome).
- [x] **Czerwony hologram, gdy dash jest zużyty** (ładuje się) albo w celu jest przeszkoda; turkus = można się teleportować.
- Testy: 237 EditMode (teleport natychmiastowy, na terenie w celu, w powietrzu, krawędź toru, cooldown, raz na krok;
  predyktor: zgodność, przeskok przez przeszkodę po drodze, przeszkoda w celu) + 40 PlayMode (+`Teleport_PassesThroughRockInBetween`,
  `Teleport_IntoRock_Crashes`, `Holograms_TurnRed_WhileDashIsUsed`).

### Etap 6 — Przeszkody: skały (TDD) ✅
**Zrobione:**
- [x] `Core/Obstacles`: `ObstacleSettings` (gęstość na 10 000 m², rytm odcinków, odstępy, przejazd ≥ 8 m, maks. nachylenie terenu,
      rozmiary 1.4–3.2 m × 0.9–1.8, promień i prześwit statku + walidacja), `RockSpec`, `RockPlacer` (seed, brak skał na starcie i na górze,
      tylko na łagodnym terenie, bez nakładania, **dokładne** sprawdzenie przejazdu jak przy wydmach), `ObstacleHitRule`
      (test **odcinka** ruchu → brak „tunelowania” przy dużej prędkości; przeskok nad skałą ≠ zderzenie), `ObstacleField` (indeks po z),
      `RockMeshBuilder` (podzielony ośmiościan, wybrzuszenia, losowe „ociosanie” płaszczyznami, płaski spód, rozmiar jednostkowy).
- [x] Modele skał jako zwykłe prefaby: `Assets/Models/Rocks/Rock_0..2.prefab` (+ `RockMesh_N.asset`, `Rock_N.obj`), materiał `Rock.mat`;
      narzędzie **Tools → To The Stars → Bake Rock Models**.
- [x] `Runtime/Obstacles/ObstacleSpawner`: skały po każdym wygenerowaniu terenu i po zmianie ustawień skał w presecie; `UseRocks` do testów/scenariuszy.
- [x] `PlayerController`: wykrywanie uderzenia po każdym kroku fizyki → `IsCrashed`, zdarzenie `Crashed`, statek staje przed skałą.
- [x] `Runtime/Game/CrashHandler` (przejściowo do Etapu 8): zapis dystansu jako wynik (`PlayerPrefs "Wynik gry"`) i po 1.5 s scena `EndGame`.
- [x] `GameTuning`: sekcja „Przeszkody (skały)” (walidowana razem z terenem); presety poprawione (Default trzymał stare rozmiary skał).
- [x] Scena: obiekty `Obstacles` (spawner + 3 prefaby) i `GameFlow` (`CrashHandler`).
- Testy: 168 EditMode (+`RockPlacerTests`, `ObstacleHitTests`, `RockMeshBuilderTests`, `RockModelAssetTests`) + 26 PlayMode (+`ObstacleTests`).
- Sprawdzone w grze: uderzenie → „ROZBITY!” → po 1.5 s ekran `EndGame` z dystansem.

**Poprawki po teście (więcej skał, dłuższa gra):**
- [x] **Gęstość skał rośnie z postępem**: `rocksPer10000m2Start` (4) → `rocksPer10000m2End` (16), liniowo wg postępu w strefie skał
      (rampa względna — ten sam charakter dla każdej długości trasy). Przykład (5 km): 22 / 34 / 53 / 73 / 65 skał na kolejnych km (razem ~250).
- [x] **Gra 5× dłuższa**: `trackLength` 1000 → **5000 m** (domyślnie i w presetach).
- [x] **Długość gry = jedna liczba**: `GameTuning → Tor → Track Length`; góra, strefa wydm, strefa skał i rampa gęstości wynikają z niej
      (test `TrackLength_IsTheOnlySettingNeededToChangeGameLength` dla 1 / 5 / 12 km; `RocksSpanWholeTrack_ForAnyTrackLength`).
- [x] Indeksy przestrzenne w `RockPlacer` i `DuneLayoutGenerator` (kandydat porównywany tylko z sąsiadami) — generowanie długich i szerokich torów
      w milisekundach; licznik wydm pojedynczych zamiast liczenia od nowa.
- [x] Test gradientu: pochodna numeryczna dzielona przez faktycznie reprezentowany krok (przy z ≈ 5000 float ma rozdzielczość ~0.0005 m).
- Testy: 173 EditMode + 26 PlayMode.
- Uwaga na przyszłość: przy trasach > ~10 km warto rozważyć „floating origin” (precyzja float daleko od środka świata).

**Poprawki po teście 2 (sekcja 4.6):**
- [x] **Streaming skał + pula obiektów**: obiekty istnieją tylko w oknie 40 m za / 450 m przed graczem (z 235 skał ~8 jako obiekty),
      obiekty wracają do puli per wariant (`RockVariantTag`). Zderzenia nadal z pełnych danych `ObstacleField` (test: skała daleko od okna nadal rozbija).
- [x] **Koniec boostu na górkach → prędkość rosnąca z postępem**: nowa strategia `ProgressiveSpeed` (domyślna, `BoostType.Progressive = 2`):
      prędkość dąży do docelowej `speedAtStart → speedAtEnd` (25 → 70 m/s, liniowo z postępem), wyrównuje opór,
      podjazd spowalnia tylko o 25% prawdziwej grawitacji, zjazd lekko przyspiesza. `BoostContext` ma teraz `Z` i `Drag`.
      Stary boost (`Continuous`) i `Realistic` nadal do wyboru w presecie. Preset Fast: 30 → 90 m/s.
- [x] **Dash**: ładuje się dłużej (cooldown 1.5 → 3 s), wykonuje szybciej (0.2 → 0.12 s, 55 m/s ≈ 6.6 m); krawędź toru nadal zatrzymuje.
- [x] Presety: `boostType`, dash, `startSpeed` (20) poprawione — kolejny raz asset trzymał stare wartości.
- Testy: 182 EditMode (+testy `ProgressiveSpeed` i symulacja „ostatni km szybciej niż pierwszy”) + 28 PlayMode (+streaming skał).
- Do Etapu 9: brak efektu wybuchu / kurzu przy uderzeniu. Stare prefaby `Assets/Prefabs/Enemies/*` i skrypty `RockMovement`/`RockSpawner` do usunięcia przy sprzątaniu.

**Pierwotny plan:**
- `ObstaclePlacer` na polu 2D (gwarancja luki, brak skał na górze końcowej, skały mogą stać na wydmach i w dolinach).
- `ObstacleHitRule` (w tym przeskok nad skałą) → `EndGame`.
- Low poly skały (proceduralne lub istniejące prefaby z nowym materiałem); zastępuje `RockMovement`/`RockSpawner`.

### Etap 6b — Sekcje tematyczne i nowe przeszkody (TDD) (sekcja 4.7) ✅
**Zrobione:**
- [x] `IObstacle` + `ShipSweep` (odcinek ruchu, spód i wysokość kadłuba, promień, **czas symulacji**); `ObstacleField` dla wszystkich typów
      (indeks po z; kolejność: skały, drony, crawlery). `PlayerController.SimulationTime` = wspólny zegar; zdarzenie `Crashed(IObstacle)`.
- [x] `SectionPlanner` + `SectionSettings`: sekcje 250–450 m (`Calm`, `RockField`, `DroneZone`, `CrawlerCanyon`, `Mixed`), pierwsza spokojna,
      bez powtórzeń pod rząd, wagi od postępu (mieszanki dalej), `SectionMix` = zawartość każdego typu (skały / ściany / drony / crawlery).
- [x] **Skały mniej, ale szersze**: `RockSpec` eliptyczne (półszerokość 2.5–6 m, półdługość × 0.4–0.75, wysokość 2.2–4.5 m), gęstość 1.5 → 6.5 / 10 000 m²;
      zderzenie elipsa–okrąg; obrót modelu tylko 0/180° (zgodny z elipsą).
- [x] **Ściany skalne**: rząd stykających się skał z jedną przerwą (12 m), tylko na łagodnym terenie, z pasem bez innych przeszkód (±25 m),
      **nigdy tuż za grzbietem nieomijalnej wydmy** (≥ 45 m — inaczej niewidoczne do ostatniej chwili); fragmenty wizualnie poszerzone ×1.4,
      wszystkie skały wizualnie +15% (model nigdy mniejszy niż strefa zderzenia).
- [x] **Drony** (`DroneSpec`): kula r = 1.3 m dryfująca w x (±3 m) i y; wysokość liczona od najwyższego terenu pod całym zasięgiem dryfu
      (statek jadący po ziemi nigdy nie trafi), stawiane głównie tuż za grzbietami (tam statek jest w powietrzu) → trzeba nurkować.
- [x] **Crawlery** (`CrawlerSpec`): patrol prawo–lewo (amplituda 8–20 m, okres 2.5–5 s), tylko na płaskim, jeden w danym miejscu, z dala od skał
      → przejazd w każdej chwili; można przeskoczyć.
- [x] `ObstacleLayoutGenerator`: ściany → skały → crawlery → drony wg sekcji i postępu; `ObstacleLayout` (sekcje, skały, ściany, drony, crawlery).
- [x] **Ostrzeżenia**: cień drona na piasku (krąg dopasowany do terenu), migające światła (`BlinkingLight`) — czerwone na dronach, pomarańczowe na crawlerach.
- [x] Modele low poly (`LowPolyBuilder`, `EnemyMeshBuilder`) wypiekane: **Tools → To The Stars → Bake Enemy Models** → `Assets/Models/Enemies`
      (`Drone`, `Crawler`, `DroneShadow` + materiały `EnemyBody`, `EnemyAccent`, `EnemyLightRed/Orange`, `DroneShadow` (przezroczysty)).
- [x] `ObstacleSpawner`: streaming + pule dla wszystkich typów (wspólna klasa `Streamed<T>`), ruch dronów i crawlerów wg czasu gracza.
- [x] `GameTuning`: sekcja „Sekcje i przeciwnicy” (`EncounterSettings`: sekcje, ściany, drony, crawlery) + walidacja; presety zaktualizowane (Fast — gęściej).
- Testy: 218 EditMode (+`SectionPlannerTests`, `EncounterHitTests`, `ObstacleLayoutGeneratorTests` — m.in. przejazd po ziemi w każdym miejscu
  i chwili, drony nie trafiają statku na ziemi, ściany tylko z przerwą, ściany widoczne, `EnemyMeshBuilderTests`) + 32 PlayMode.
- Do strojenia: liczba dronów (~13–21 na trasę) i widoczność crawlerów (ciemny korpus) — ewentualnie jaśniejsze kolory / większe światła.

**Poprawki po teście (gra za prosta):**
- [x] **Dużo trudniej, zwłaszcza na początku**: pierwsza sekcja spokojna tylko 150 m (`firstSectionLength`), sekcje spokojne rzadkie (< 15%),
      wagi od startu z dronami, crawlerami i mieszankami; gęstości: skały 4 → 10 / 10 000 m², drony 2.2 → 3.5 / 100 m, crawlery 1.8 → 3 / 100 m
      (odstęp 22 m), pas bez przeszkód na starcie 50 m; prędkość docelowa 30 → 75 m/s. Przykład: ~182 skał, 8 ścian, 69 dronów, 37 crawlerów.
      Rampa „dalej trudniej” łagodniejsza (≥ 1.4× zamiast 2×), bo start jest już trudny.
- [x] **Szybszy skręt przy większej prędkości**: mnożnik przyspieszenia i maks. prędkości bocznej = prędkość / `lateralReferenceSpeed` (25 m/s),
      od 1 do `lateralMaxMultiplier` (2.2).
- [x] **Większe drony i crawlery, strefy zderzenia mniejsze niż model**: dron r = 1.6 m (model ×1.5 → ~2.4 m), crawler r = 2 m, wys. 1.8 m
      (model ×1.5 → ~3 m); skały: model ×1.35 w poziomie (×1.2 w pionie) względem elipsy zderzenia — `visualScale` / `rockVisualScale` w presecie.
      Model skały normalizowany do dokładnie [−1, 1] w x i z (wyśrodkowany) — wcześniej po „ociosaniu” jedna strona bywała węższa niż strefa zderzenia.
      Fragmenty ścian nie są już dodatkowo poszerzane (globalna skala wystarcza; przerwa w ścianie pozostaje wyraźnie widoczna — test).
- Testy: 224 EditMode (+skręt od prędkości, krótka rozgrzewka, wyzwanie od startu, widoczna przerwa w ścianie, modele większe od stref zderzenia)
  + 33 PlayMode (+`Models_AreBiggerThanTheirColliders`).

**Drony z blokiem na linie (nie da się nad nimi przeskoczyć):**
- [x] Pod dronem na linie wisi długi blok (`blockLength` 14 m, `cableLength` 2.5 m). Strefa zderzenia to stała pionowa kolumna od spodu bloku
      po wierzch drona (~18 m) — nic nagle nie rusza się w górę, wysokość widać z daleka. Statek jadący po ziemi przelatuje pod blokiem;
      w powietrzu trzeba zanurkować (Space) albo uskoczyć w bok (dash). (Odrzucony wariant: dron podążający za wysokością statku — zaskakujący.)
- [x] Model budowany pod wymiary z presetu (`EnemyMeshBuilder.HaulerDrone`); blok szerszy niż strefa zderzenia.
- [x] Drony turkusowe (`DroneBody`) z żółtymi pasami — z daleka odróżnialne od ciemnych crawlerów.
- [x] Drony stoją 10–25 m za grzbietem (wcześniej 2–8 m) — czas na reakcję po wybiciu.
- Testy: 230 EditMode (+kolumna zderzenia, przelot pod blokiem, brak przeskoku, mijanie z boku, model drona z blokiem) + 33 PlayMode.

**Pierwotny plan:**

**Fundament:**
- `Core/Obstacles/IObstacle` — wspólny interfejs: `Bounds(t)` (zakres w z dla indeksu), `IsHit(odcinek ruchu statku, wysokość spodu, czas)`;
  przeszkody ruchome są **deterministyczną funkcją czasu symulacji** (powtarzalne, testowalne).
- `ObstacleField` uogólniony na `IObstacle` (indeks po z jak teraz); czas symulacji przekazywany z `PlayerController`.
- `SectionPlanner` (seed): dzieli trasę na sekcje typów `Calm`, `RockField`, `DroneZone`, `CrawlerCanyon`, `Mixed`;
  wagi typów zależą od postępu (na początku spokojniej, `Mixed` dopiero dalej), brak dwóch takich samych sekcji pod rząd, pierwsza zawsze `Calm`.
  Testy: deterministyczność, reguły kolejności, rozkład zależny od postępu, działa dla każdej długości toru.

**Przeszkody:**
- **Szerokie skały i ściany skalne**: `RockSpec` z osobnym promieniem w x i z (elipsa); `RockWallSpec` = rząd skał z jedną przerwą
  (szerokość ≥ `minPassGap`, położenie przerwy losowe); w `RockField` mniej, ale większych przeszkód. Testy: przerwa zawsze przejezdna,
  zderzenie elipsy z okręgiem statku, ściana widoczna z odległości (wysokość).
- **Drony**: unoszą się w paśmie wysokości nad terenem (powyżej statku jadącego po ziemi, w zasięgu skoku z grzbietu), lekko dryfują
  (sinus w x/y od czasu); stawiane nad grzbietami wydm. Testy: statek na ziemi nigdy nie trafia drona, statek w locie nad grzbietem — tak,
  nurkowanie pozwala uniknąć; dryf ograniczony do pasa toru.
- **Crawlery**: jeżdżą prawo–lewo w zadanym zakresie x (wahadło od czasu), na ziemi; w jednym z nigdy więcej niż tyle, by przejazd ≥ `minPassGap`
  istniał w każdej chwili. Testy: przejazd zawsze istnieje, przeskok nad crawlerem nie jest zderzeniem, ruch deterministyczny.
- Modele low poly (wypiekane jak statek/skały): `Drone.prefab`, `Crawler.prefab`; streaming i pula jak skały.

**Ostrzeżenia (czytelność):**
- Cień drona rzutowany na teren pod nim (proste półprzezroczyste koło dopasowane do wysokości terenu) + migające światło.
- Crawler: migające światło ostrzegawcze, wyraźny kolor.
- Testy PlayMode: cień zawsze pod dronem na wysokości terenu; ostrzeżenie widoczne z odległości ≥ X m (na wejściu do okna streamingu).

**Strojenie:** sekcja `GameTuning` „Sekcje i przeciwnicy” (długość sekcji, wagi typów od postępu, gęstości, rozmiary, zasięg patrolu, pasmo wysokości dronów).
- ✅ Kamień milowy: każda sekcja wymaga innego ruchu (dash przez przerwę / nurkowanie pod dronami / wyczucie czasu przy crawlerach).

### Etap 7 — Góra końcowa i finał (TDD) ✅
> **Decyzja (2026-12-02):** dojechanie do góry = **zawsze wygrana**, niezależnie od prędkości (brak „prędkości ucieczki” i przegranej „za wolno”).
> Jedyny sposób na przegraną to zderzenie z przeszkodą.

**Zrobione:**
- [x] Góra: istniejąca rampa `DuneField.Mountain` (60 m na ostatnich 150 m, bez przeszkód); finał startuje `triggerBeforePeak` (5 m) przed szczytem.
- [x] `Core/Game/GameStateMachine`: Playing → Launching → Credits → Finished; Playing → Crashed; w finale nic nie rozbija statku;
      `TimeSinceLaunch`, zdarzenie `Changed`, czas napisów ustawiany po ich złożeniu.
- [x] `Core/Game/LaunchSequence` (funkcja czasu): ruch jednostajnie przyspieszony od prędkości zjazdu z rampy (bez dryfu w bok),
      zadarcie dziobu wg kierunku lotu (limit `maxPitch`), `SkyBlend` (niebo → kosmos), `StarsAlpha` (gwiazdy, gdy już ciemno).
- [x] `Core/Game/CreditsRoll`: napisy wjeżdżają od dołu i zatrzymują się z „Thanks for playing” na środku ekranu.
- [x] `Core/Game/StarFieldBuilder`: kopuła gwiazd (trójkąty na sferze, głównie nad horyzontem, zwrócone do środka).
- [x] `FinaleSettings` + `DebugSettings` w presecie `GameTuning` (sekcje „Finał” i „Debug / testy”).
- [x] `Runtime/Game/FinaleDirector`: wykrywa szczyt, zamraża symulację (`PlayerController.Freeze`), prowadzi statek po `LaunchSequence`,
      kamera zostaje i płynnie patrzy na statek (`CameraFollow.Watch`), niebo (kopia materiału skyboxa: ekspozycja, atmosfera),
      słońce, światło otoczenia, kopuła gwiazd; po napisach dowolny klawisz → scena od nowa (nowa losowa trasa).
- [x] `Runtime/Game/CreditsRoller`: Canvas + TextMeshPro tworzone w locie; teksty edytowalne w Inspectorze (GameFlow → CreditsRoller):
      „TO THE STARS”, „A game by [Your name]”, „Made with Unity 6 · URP”, „Thanks for playing”, podpowiedź „Press any key to fly again”.
- [x] **Kod testowy P**: nieśmiertelność (`PlayerController.Invincible` — przeszkody nie rozbijają) + przeniesienie 250 m przed górę
      (`WarpTo`, zachowuje prędkość). **Wyłączany w presecie: Debug / testy → `cheatsEnabled`** (domyślnie włączony; wyłącz w wersji dla graczy).
      W debugowym OnGUI napis „NIEŚMIERTELNOŚĆ (kod P)”. Gdy powstanie menu (Etap 8) — ten sam przełącznik w opcjach.
- Testy: 260 EditMode (+23: automat stanów, sekwencja startu, napisy, gwiazdy, meta, warp) + 48 PlayMode (+8 `FinaleTests`:
  szczyt → finał i lot w górę, zawsze wygrana, napisy z „Thanks for playing”, gwiazdy, kod P, kod P wyłączony, nieśmiertelność, rozbicie).
- ✅ Kamień milowy: pełna grywalna pętla start → meta → napisy → nowa trasa.

### Etap 8 — Menu w grze, przepływ i HUD (uwaga 4.4/3) ✅
> **Decyzje (2026-12-02):** interfejs **po polsku** (także napisy końcowe; nazwa gry „TO THE STARS” zostaje); kamera na ekranie startowym
> **stoi w miejscu** za statkiem (bez krążenia) i po starcie rusza za graczem; **po rozbiciu od razu powrót na start** (nowa trasa)
> z wypisanym ostatnim wynikiem. Wynik: przy ucieczce czas przejazdu (+ rekord), przy rozbiciu % trasy. Stare sceny i skrypty zostają
> nietknięte (nieużywane) — do decyzji, czy je usunąć.

**Zrobione:**
- [x] `GameStateMachine`: stan **Menu** i `StartRun()` (Menu → Playing); z menu nie ma finału ani rozbicia.
- [x] `Core/Game/ScoreKeeper` + `RunResult` + `IKeyValueStore`: ostatni wynik, czy był rekordem, najlepszy czas — zapis między uruchomieniami.
- [x] `Core/Game/GameOptions`: opcja kodu P (domyślnie włączona, zapisywana); działa tylko, gdy pozwala preset **i** opcja jest włączona.
- [x] `Core/Game/GameTexts` (czas m:ss.d, „Rozbity na 42% trasy”, „Ucieczka udana! Czas: … — nowy rekord!”, „Rekord: …”, km/h)
      i `HudModel` (postęp, naładowanie teleportu, „Teleport gotowy / za 1.5 s”).
- [x] `PlayerController.IsHeld` / `SetHeld`: statek czeka na starcie (symulacja i czas stoją, kliknięcia z menu nie przechodzą do jazdy);
      `DashCooldown`.
- [x] `Runtime/Game/Ui` (budowa uGUI + TMP w kodzie, EventSystem z Input System), `PlayerPrefsStore`.
- [x] `Runtime/Game/StartMenu`: „TO THE STARS”, ostatni wynik, rekord, przycisk **UCIEKAJ!** (lub Enter), **Opcje** (przełącznik kodu P;
      gdy preset go wyłącza — informacja „wyłączony w tej wersji gry”), pasek ze sterowaniem.
- [x] `Runtime/Game/GameHud`: prędkość (km/h), pasek Start → Góra ze znacznikiem, pasek i napis teleportu, „NIEŚMIERTELNOŚĆ (kod P)”.
- [x] `FinaleDirector` rozszerzony: ekran startowy (`startInMenu`), HUD, zapis wyniku (rozbicie / ucieczka), po rozbiciu
      `crashReturnDelay` (1 s) i scena od nowa; po napisach klawisz → start. `CrashHandler` usunięty ze sceny (scena `EndGame` nieużywana),
      debugowy OnGUI wyłączony (`showDebug = false`).
- [x] Napisy końcowe po polsku: „Autor / [Twoje imię]”, „Stworzone w Unity 6 · URP”, „Dziękujemy za grę!”, „Naciśnij dowolny klawisz, aby wrócić na start”.
- [x] **UI jako obiekty w scenie** (prośba 2026-12-02): Canvas `UI` → `Hud`, `StartMenu` (Main, OptionsPanel), `Credits` — przyciski, TextMeshPro,
      paski, przełącznik edytowalne w edytorze; komponenty (`StartMenu`, `GameHud`, `CreditsRoller` na GameFlow) mają tylko referencje
      i podpinają przyciski w `Awake`. Teksty (tytuł, UCIEKAJ!, sterowanie, napisy końcowe) edytuje się w komponentach TMP.
      Domyślny układ: **Tools → To The Stars → Create Game UI** (`GameUiBaker`, nie nadpisuje istniejących sekcji);
      ta sama metoda `BuildDefaultUi` służy testom (gdy referencji brak, UI powstaje w locie).
- Testy: 276 EditMode (+16: menu w automacie, wyniki i rekord, opcje, teksty, HUD) + 55 PlayMode (+7 `StartMenuTests`: statek czeka,
  start → jazda i HUD, ostatni wynik na starcie, zapis rozbicia, zapis czasu ucieczki jako rekordu, wyłączenie kodu P w opcjach,
  start zablokowany przy otwartych opcjach).

### Etap 8b — Złom do zbierania (uwaga 4.4/4, TDD)
- `ScrapPlacer` (seed): złom **w ryzykownych miejscach** (uwaga 4.7/2) — nad grzbietami między dronami, w przerwach ścian skalnych,
  na trasie crawlerów; trochę „bezpiecznego” złomu w spokojnych sekcjach. Testy: deterministyczność, brak złomu wewnątrz przeszkód,
  większość złomu w pobliżu zagrożeń, rozkład wzdłuż trasy.
- `PickupRule` (zebranie w promieniu, także w locie) + `Wallet` (suma złomu).
- `SaveData` / `ISaveStore` (JSON w `Application.persistentDataPath`, interfejs do mockowania w testach): złom, kupione ulepszenia, najlepszy wynik.

### Etap 8c — Sklep i ulepszenia (uwaga 4.4/5, TDD)
- `UpgradeDefinition` (ScriptableObject): nazwa, poziomy, ceny, efekt (modyfikator parametru `GameTuning` lub odblokowanie strategii boostu).
- `UpgradeApplier`: preset `GameTuning` + kupione poziomy → efektywne ustawienia (preset zostaje nietknięty); testy: kumulacja poziomów, limity.
- `Shop`: zakup (wystarczająco złomu, maks. poziom), zapis; testy.
- Widok sklepu w menu: kamera obraca się na bok statku, lista ulepszeń z cenami i poziomami.

### Etap 8d — (opcjonalnie) kolejne boosty jako zakupy
- Np. `ChargedBoost` (pasek energii ładowany na podjazdach, odpalany przyciskiem) jako nowa strategia `IBoostModel` — bez zmian w modelu ruchu.

### Etap 9 — Oprawa low poly sci-fi ✅ (bez dźwięku)
> **Decyzja (2026-12-02):** start i ekran startowy nocą; wschód słońca po ~6 s jazdy, trwa ~14 s, słońce wstaje **przed statkiem**;
> potem dzień. Wszystko w presecie: sekcja „Oprawa”. Dźwięk — później.

**Zrobione:**
- [x] `Core/Game/DayCycleModel` (czas jazdy → kąt/kolor/jasność słońca, księżyc, światło otoczenia, mgła, ekspozycja i atmosfera nieba,
      gwiazdy; smootherstep, gradient barw noc → wschód → złota godzina → dzień) + `VisualSettings` w `GameTuning`.
- [x] `Runtime/Game/DayCycleDirector`: słońce, **światło księżyca** (rzeźba wydm nocą, gaśnie o wschodzie), ambient Flat,
      **mgła liniowa** 220–650 m (ukrywa krawędź świata), kopia skyboxa; czas = czas przejazdu (ekran startowy = noc); w finale oddaje niebo.
- [x] `Runtime/Game/StarDome`: wspólna kopuła gwiazd (noc + finał), shader **`ToTheStars/Unfogged`** (gwiazdy są dalej niż koniec mgły).
- [x] `Runtime/Game/SkyPlanet`: obca planeta z pierścieniem, stała odległość i kierunek względem kamery; shader **`ToTheStars/Planet`**
      (płaskie cieniowanie low poly, poświata krawędzi, bez mgły); `PlanetMeshBuilder` (sfera low poly, pierścień).
- [x] `Runtime/Ship/ShipEffects`: **pył piasku** spod statku (`ShipEffectsModel.DustRate`: rośnie z prędkością, zanika z wysokością,
      wyłączony na starcie i w finale) i **smugi silników** przy dyszach modelu (HDR → bloom), czyszczone przy teleporcie i na starcie
      (inaczej rysowały jaskrawą linię przez ekran).
- [x] **Postprocessing URP**: Volume `PostProcess` + `Assets/Settings/PostProcessProfile.asset` (Bloom, Tonemapping Neutral, Vignette,
      Color Adjustments), postprocessing włączony w kamerze.
- [x] Finał: mgła rozsuwa się w kosmosie, gwiazdy z tej samej kopuły.
- [x] **Tools → To The Stars → Setup Visuals** (`VisualsSetup`): materiały (Stars, PlanetBody, PlanetRing, SandDust, EngineTrail),
      tekstura `SoftDot.png`, komponenty na GameFlow i PlayerShip, obiekty efektów (Dust, EngineTrail_L/R) i Volume jako zwykłe obiekty
      w scenie — nie nadpisuje istniejących.
- Testy: 289 EditMode (+13: cykl dnia, księżyc, pył, teleport, planeta) + 61 PlayMode (+6 `VisualsTests`: noc z gwiazdami i mgłą,
  wschód → dzień, noc na ekranie startowym, pył na ziemi, brak pyłu na starcie, czyszczenie smug przy teleporcie).
- Do zrobienia później: dźwięk (silnik zależny od prędkości, wiatr, start w gwiazdy).

### Etap 9b — Wygląd UI: minimalistyczny „premium” ✅
> **Decyzja (2026-12-02):** UI proste, ale z klasą: bez paneli i obrysów, sam tekst + cienkie linie. Układ ustawiony przez autora
> w scenie (start i opcje po prawej, wynik i rekord w lewym dolnym rogu, cienkie paski, bez prędkości i dużego tytułu).
> **Zasada: UI żyje w scenie i edytuje się je w edytorze** (patrz 4.1 „UI w scenie”).

**Zrobione:**
- [x] Krój **Manrope** (Google Fonts, OFL — `Assets/Fonts/Manrope/OFL.txt`): Light do dużych tekstów, Medium do małych etykiet
      wersalikami z szerokim odstępem liter. Zasoby TMP (atlas dynamiczny, ASCII + polskie znaki) i materiał z miękkim cieniem
      (czytelność na jasnym piasku) w `Assets/Fonts/Manrope/Resources/Fonts & Materials/` — **Tools → To The Stars → Create UI Fonts**.
- [x] `Ui`: paleta (`Ink`, `Muted`, `Faint`, `Accent`, `Scrim`), `Text` / `Label` / `Hairline` / `TextButton` / `Frame` / `Bar`.
- [x] `UiHover`: przycisk tekstowy rozjaśnia się, a linia pod nim płynnie wydłuża (mysz i zaznaczenie, czas niezależny od pauzy).
- [x] Ekran startowy: znak „TO THE STARS” w rogu, „UCIEKNIJ DO GWIAZD” + „ENTER”, „OPCJE”; wynik i rekord jako podpis + wartość
      z cienką linią z boku; opcje na przyciemnieniu całego ekranu, przełącznik jako cienka ramka.
- [x] HUD: pasek postępu i teleportu po 2 px, etykieta „TELEPORT” zapala się na turkusowo, gdy gotowy; dyskretna „NIEŚMIERTELNOŚĆ · P”.
- [x] Napisy końcowe w tym samym stylu.
- [x] **Kod testowy O**: sama nieśmiertelność **bez przeniesienia** przed górę (`FinaleDirector.ActivateInvincibility`) — do testowania
      przeszkód na trasie. Te same warunki co P (tylko w trakcie jazdy, preset `cheatsEnabled` i opcja w menu).
- Testy: 289 EditMode + 61 PlayMode (+2: kod O daje nieśmiertelność bez przeniesienia, kod O wyłączony w opcjach;
  usunięte 2 testy zależne od starego HUD-a i pozycji hologramu).

### Etap 9c — Oprawa v2: minimalizm inspirowany Journey (TDD)
> **Decyzje (2026-12-02):** minimalistyczny look inspirowany Journey, ale **zostaje low poly** (płaskie cieniowanie, **bez brokatu**
> piasku). Paleta: **chłodne niebo (blady turkus za dnia, fiolet + brzoskwiniowy horyzont o wschodzie, granat w nocy) kontra ciepły
> piasek**. Mgła: **liniowa Unity w kolorze horyzontu nieba** (opcja C — ekranowa — zrobiona i wycofana, patrz krok 2); gwiazdy i planeta bez mgły.
> **Długie cienie** wydm przy niskim słońcu. Diagnoza wyjściowa: żółte niebo = `atmosphereDay` 2 w Default-Skybox + beżowa mgła;
> „wyskakujące” obiekty = mgła w innym kolorze niż niebo za nimi; słońce „spod ziemi” = skończony świat, a pod horyzontem skyboxa pustka;
> świat po bokach kończy się ~81 m od osi toru; pył spod statku ma stały kolor (świeci w nocy); bloom nie ma czego łapać (słońce nie HDR).

**Plan (kolejność):**
1. ✅ **Niebo** — własny shader `ToTheStars/Sky` zamiast Default-Skybox: gradient zenit → horyzont, pod horyzontem kolor mgły,
   **duża tarcza słońca** (HDR → bloom) z poświatą, **przycięta do horyzontu**. Kolory nieba i słońca w `DayCycleModel` + preset;
   **kolor mgły = kolor horyzontu** (obiekty rozpływają się w niebie). Finał dalej przyciemnia niebo przez `_Exposure`.
   Testy: noc ciemna / dzień jasny, dzień chłodny (nie żółty), wschód: fioletowy zenit + ciepły horyzont, mgła = horyzont w każdej
   chwili, tarcza słońca jasna (HDR > 1); PlayMode: shader nieba w scenie, horyzont nieba = kolor mgły, kierunek słońca = światło.
   **Zrobione:** `Assets/Shaders/Sky.shader`, `Assets/Materials/Sky.mat` (Setup Visuals podpina go do `DayCycleDirector.skyMaterial`
   i `RenderSettings.skybox`). W presecie (Oprawa → Niebo) kolory zenitu/horyzontu dla nocy, wschodu i dnia, `sunDiscSize` 3.5°,
   `sunHaloSize` 28°, `sunDiscIntensity` 6, `sunHaloStrength`. **Usunięte** ustawienia `fogNight/Sunrise/Day`, `skyExposure*`,
   `atmosphere*` (mgła = horyzont nieba; Default-Skybox nieużywany). Szczyt barw wschodu w fazie 0.15 (jak pomarańczowe słońce).
   Poświata pojawia się, gdy słońce zbliża się do horyzontu (w nocy jej nie ma). Test `Ambient_And_Fog_GoFromNightToDay` zastąpiony
   przez `Ambient_GoesFromNightToDay` + `FogColor_MatchesTheSkyHorizon_AtAnyTime`. Testy: 297 EditMode (+8) + 62 PlayMode (+1).
2. ✅ **Mgła** — **decyzja końcowa: mgła liniowa Unity** (`RenderSettings.fog`, Linear) w kolorze horyzontu nieba (z kroku 1).
   **Streaming terenu i przeszkód od mgły:** pole `View Distance Ahead` zastąpione przez **`Extra Distance Beyond Fog`**
   (w `TerrainGenerator` i `ObstacleSpawner`, domyślnie 0): zasięg = **zasięg mgły (`FogModel.VisibleDistance` = koniec mgły)
   + dodatek z inspektora** (`FogModel.StreamingDistance`; 0 = dokładnie do końca mgły, 200 = 200 m dalej; nigdy bliżej niż
   mgła). Zasięg mgły podaje `DayCycleDirector` (`SetFogDistance`, także po zmianie presetu); bez niego (testy) baza 450 m.
   Odczyt wynikowego zasięgu: `ViewDistanceAhead`. (Wcześniej automat nadpisywał pole z inspektora — pole „nic nie robiło”.) Gwiazdy tylko nad horyzontem (pod nim jest niebo w kolorze mgły, a nie ziemia) —
   test `Stars_AreMostlyAboveTheHorizon` zastąpiony przez `Stars_AreAllAboveTheHorizon`. Ograniczenie mgły liniowej: jeden kolor,
   więc przy samym słońcu (jasna poświata) zamglone sylwetki są lekko ciemniejsze od nieba za nimi.
   **Historia (2026-12-02):** najpierw zrobiona **opcja C** — mgła ekranowa (Full Screen Pass z głębi: odległość + wysokość,
   kolor z nieba w danym kierunku z poświatą słońca, wspólny `SkyCommon.hlsl`). Po testach poprawiona (poziom bazowy mgły
   wysokościowej 15 m, bo drony i wydmy były zamglone tylko w 60–80%; błąd przestrzeni kolorów — `Shader.SetGlobalColor`
   nie konwertuje sRGB → linear, trzeba wysyłać `color.linear`), ale dawała artefakty, więc **wycofana na rzecz prostszej mgły
   liniowej** (decyzja autora: nie komplikować). Nie była commitowana. Gdyby wrócić do tematu: mgła liczona wzdłuż promienia,
   wyłanianie się przeszkód (dithering) albo ręczne dobranie gradientu nieba przy horyzoncie do koloru mgły.
   Testy: 302 EditMode (`FogModelTests`: liniowa gęstość, zasięg widoczności, dodatek 0 / 200 / ujemny) + 63 PlayMode
   (streaming = zasięg mgły, a z dodatkiem 200 m — o 200 m dalej).
3. ✅ **Długie cienie** — zasięg i kaskady cieni URP dobrane do niskiego słońca o wschodzie (bez urwanych cieni wydm).
   **Zrobione:** przyczyna — zasięg cieni w `PC_RPAsset` = **50 m** przy mgle do 200 m (długie cienie dronów i wydm urywały się).
   `Core/Game/ShadowModel`: zasięg cieni = zasięg mgły (min 40 m, max `shadowMaxDistance` z presetu — Oprawa → Cienie, 300 m);
   4 kaskady liczone w metrach — pierwsza (najostrzejsza) zawsze ~15 m wokół statku. `DayCycleDirector` ustawia to w aktywnym
   zasobie URP (także po zmianie presetu) i **przywraca poprzednie wartości przy wyjściu**, żeby Play Mode nie zmieniał projektu.
   Poziome pasy na piasku przy niskim słońcu to **nie** artefakt cieni (są też bez cieni) — płaskie ścianki terenu low poly
   oświetlone pod ostrym kątem (cecha stylu). Słońce zawsze wschodzi przed statkiem (`sunYaw` 180), więc cienie biegną w stronę
   kamery; cienie z boku = zmiana `sunYaw` (decyzja artystyczna). Testy: 307 EditMode (+5 `ShadowModelTests`) + 64 PlayMode
   (+1: cienie do końca mgły, zasób URP przywrócony po wyjściu). Niestabilny test (istniejący wcześniej):
   `DashHologramTests.Holograms_TurnRed_WhileDashIsUsed` mierzy przezroczystość po 0,3 s, gdy hologram może się jeszcze pojawiać.
4. ✅ **Pył w kolorze piasku** — kolor z modelu: kolor piasku × (otoczenie + słońce × jasność), co klatkę; mgła na pyle.
   Testy: ciemny w nocy, ciepły o wschodzie, zawsze w odcieniu piasku.
   **Zrobione:** `Core/Game/DustModel.LitColor` — kolor piasku oświetlony jak płaski grunt: otoczenie + każde światło
   kierunkowe × jasność × max(0, N·L), liczone w przestrzeni liniowej (jak Unity), wynik sRGB 0–1. `ShipEffects` co klatkę
   bierze żywe światła sceny (słońce, księżyc; skan co 0,5 s, bo księżyc powstaje w locie) i `RenderSettings.ambientLight`,
   kolor piasku z `Sand.mat` (`sandMaterial`, podpina Setup Visuals; zapasowo `sandColor`) i ustawia `startColor` nowych
   cząsteczek (przezroczystość `dustAlphaMin/Max`). Działa też w finale. Mgła na pyle: shader URP Particles/Unlit ją ma.
   Ograniczenie: cząsteczki nie dostają cieni, więc w cieniu skały pył jest odrobinę jaśniejszy od piasku. Testy: 313 EditMode
   (+6 `DustModelTests`) + 65 PlayMode (+1: pył ciemny w nocy, jasny w dzień, kolor nowych cząsteczek).
5. ✅ **Bloom i kolory** — próg ~0,8, ACES zamiast Neutral, korekcja w HDR, lekki split toning (chłodne cienie, ciepłe światła).
   **Zrobione:** `VisualsSetup.ApplyLook` (Setup Visuals; nadpisuje wartości przy każdym uruchomieniu): Tonemapping **ACES**,
   Bloom próg **0,8** / intensywność 0,8 / scatter 0,7, Color Adjustments: post exposure +0,4 (ACES przyciemnia średnie tony),
   kontrast 4, nasycenie 8; **Split Toning** delikatny (cienie 0.46/0.52/0.56, światła 0.58/0.52/0.45 — szarość 0,5 = bez
   zmian; mocniejszy odcień robił o wschodzie granatowy obraz); korekcja kolorów **HDR** w `PC_RPAsset` i `Mobile_RPAsset`.
   Testy: `PostProcessLookTests` (+4: ACES, próg bloomu 0,7–0,9, chłodne cienie / ciepłe światła, HDR w każdym zasobie URP).
   **Mgła w presecie Default (prośby 2026-12-02, lepsza widoczność):** najpierw 40–260 m, ale przy starcie 40 m było widać,
   gdzie mgła się zaczyna — ostatecznie **0–320 m** (od gracza, ale łagodniejsza rampa: 40 m od statku ~12% mgły zamiast 20%
   przy 0–200 m); streaming idzie za nią, cienie do limitu 300 m. Noc była prawie czarna (ACES + `moonIntensity` 0,01) —
   `moonIntensity` = **0,3**.
   Niestabilne testy zależne od czasu (przechodzą osobno): `Holograms_TurnRed_WhileDashIsUsed`, `Credits_RollIn_AndEndWithThanks`.
6. ✅ **Wydmy po bokach** — dalekie pasmo terenu (81 m → 500–800 m) w niskiej rozdzielczości (oczko 8–16 m), duże łagodne wydmy
   z szumu, płynne łączenie ze skarpami, bez kolizji, streamowane jak chunki. Testy: ciągłość na styku ze skarpą, nie wchodzi na tor,
   deterministyczne dla seeda.
   **Zrobione:** `BankedSurface` za skarpą dokłada **duże wydmy** (`BankSettings`: `farDuneHeight` 25 m, `farDuneWavelength`
   150 m, `farDuneBlend` 80 m — waga smootherstep od końca skarpy, więc tor i skarpa bez zmian; kształt: szum „ridged” = grzbiety
   + łagodne pofałdowanie, zawsze dodawane na wierzch). `Core/Terrain/FarTerrainLayout`: kolumny dalekich chunków po obu stronach
   od krawędzi szczegółowych chunków (±100 m, z 4 m zakładki) do zasięgu widoczności (`ViewDistanceAhead` = mgła + dodatek),
   „spódniczka” obniżająca wewnętrzną krawędź o 0,8 m na 12 m (różna gęstość siatek bez szczelin). `TerrainGenerator`: dalekie
   chunki 100×100 m, oczko 10 m (~600 wierzchołków, 25× rzadziej niż przy torze), bez kolizji, obiekt `FarDunes`, max 2 na klatkę;
   **tylko przy streamingu** (tryb „cała trasa” w testach i edytorze bez zmian). Z wysokości 90 m po bokach są wydmy po horyzont
   zamiast wąskiego pasa na „morzu mgły”. Uwaga: w scenie `Extra Distance Beyond Fog` = 600 → zasięg 920 m (~200 dalekich chunków).
   Testy: 325 EditMode (+4 dalekie wydmy w `BankedSurfaceTests`, +4 `FarTerrainLayoutTests`) + 67 PlayMode (+2: wydmy po obu
   stronach do mgły, nie wchodzą na tor, rzadka siatka, bez kolizji; bez celu streamingu — brak dalekich wydm).
7. ❌ **Wiatr — zrobiony i usunięty (decyzja autora 2026-12-02).** Smugi piasku sunące przy ziemi (`WindModel` + `WindSand`,
   emisja wokół gracza, przyklejanie do terenu, kolor oświetlonego piasku) — po testach w grze (najpierw za gęste, potem rzadsze
   i szybsze) autor uznał, że nie pasują. Nie były commitowane; kod, testy, ustawienia presetu i obiekt w scenie usunięte.
   Wniosek na przyszłość: smuga w dokładnie tym samym kolorze co piasek jest na nim niewidoczna — trzeba ją rozjaśnić.

### Etap 9d — Zakończenie: dłuższa rampa, lot po prostej, kamera (TDD) ✅
> **Decyzje (2026-12-02):** rampa dłuższa; statek po wystrzale leci **prosto, pod kątem wybicia** (bez zadzierania dziobu);
> kamera **jeszcze chwilę jedzie za statkiem**, a gdy ten oddali się od powierzchni — zatrzymuje się i patrzy; potem napisy.

**Zrobione:**
- [x] Rampa (presety Default i Fast): `mountainLength` 150 → **300 m**, `peakHeight` 60 → **80 m** (profil t³: wybicie
      3·80/300 ≈ 0,8 → ~39°, zamiast ~50°; podjazd dwa razy dłuższy i łagodniejszy).
- [x] `LaunchSequence`: lot po prostej w kierunku wybicia (bez dryfu w bok), kąt stały w granicach `minLaunchPitch` (15°) –
      `maxPitch` (75°), ruch jednostajnie przyspieszony wzdłuż kierunku (`launchAcceleration` 40 m/s² — zastępuje
      `launchAccelerationUp/Forward`). Testy przepisane świadomie: zamiast „nos się zadziera” — „leci po prostej”, „kąt stały”,
      płaskie / strome wybicie w granicach.
- [x] Kamera: `FinaleSettings.ShouldReleaseCamera` — kamera jedzie za statkiem do `cameraFollowTime` (2 s) albo aż statek
      wzniesie się o `cameraReleaseHeight` (40 m), potem `CameraFollow.Watch` (stoi i patrzy). Napisy po `creditsDelay` (5,5 s),
      czyli po puszczeniu kamery (test pilnuje kolejności).
- [x] **Bez skoku kąta modelu przy wybiciu** (poprawka po teście): model (`ShipVisual`) w jeździe ma własne pochylenie dziobu
      (na rampie do limitu 30°), a finał w jednej klatce obraca cały obiekt gracza o kąt lotu → przez chwilę ~69°. Teraz
      w chwili zamrożenia model zachowuje swój kąt w świecie i płynnie (~0,5 s) obraca się w kierunek lotu.
- [x] **Wydmy za rampą** (poprawka po teście): za szczytem był płaskowyż 80 m na 60 m, a dalej pustka. Teraz góra opada
      do poziomu pustyni na `mountainBackLength` (90 m, smootherstep), `BankedSurface` za końcem świata (`farDunesFromZ` =
      szczyt + opadanie) dokłada dalekie wydmy na całej szerokości i wygasza skarpy (otwarta pustynia, bez korytarza),
      a `TerrainGenerator` buduje teren za szczytem co najmniej do zasięgu widoczności (`WorldEndZ`). Test `DuneFieldTests`
      „za szczytem wysokość = szczyt” zastąpiony przez „za szczytem góra opada do pustyni”.
- Obserwacja: w dzień słońce stoi na 38° prosto przed trasą, a wybicie to ~39° → statek leci dokładnie w tarczę słońca
  i znika w blasku (do decyzji: zostawić jako „lot w światło” albo przesunąć słońce / kąt).
- Testy: 334 EditMode (`LaunchSequenceTests` przepisane; +opadanie za szczytem, +wydmy i brak skarp za końcem świata)
  + 70 PlayMode (+`Finale_ShipFliesStraight_CameraFollowsFirst_ThenLetsGo`, +model bez skoku przy wybiciu,
  +teren za szczytem do zasięgu mgły).

### Etap 9e — Menu: kamera od dołu i z boku, „Jak grać” (TDD) ✅
> **Decyzje (2026-12-02):** na ekranie startowym patrzymy na statek **od dołu i z boku**, a po starcie kamera **płynnie
> przelatuje** za statek; przyciski ułożone sensownie; przycisk ze **sterowaniem i celem gry**. Zasada „UI w scenie” obowiązuje.

**Zrobione:**
- [x] `Core/CameraRig/MenuCameraShot` + `CameraRigSettings` (preset, sekcja kamery — „Ekran startowy”): kamera nisko przy piasku
      (`menuHeightAboveGround` 0,2 m), `menuSide` 8 m w bok, `menuForward` 3 m przed, patrzy na statek od dołu
      (`menuLookHeight` 0,9 m) i `menuLookAhead` 3 m przed dziób → statek w lewej części kadru, dziobem w stronę przycisków;
      `menuFov` 45°. Po starcie `Blend` (smootherstep, `menuTransitionTime` 1,8 s) z ujęcia menu do kamery zza pleców.
      `CameraFollow`: menu = `player.IsHeld`; ujęcie zapamiętane w chwili startu, potem Lerp/Slerp pozycji, obrotu i FOV.
- [x] Menu (prawa kolumna): **UCIEKNIJ DO GWIAZD** (główny) + ENTER, pod spodem drugorzędne **STEROWANIE** i **OPCJE**.
- [x] Panel **„Jak grać”** (`HelpPanel`, na całym ekranie jak opcje): po lewej **cel gry**, po prawej **sterowanie** (jeden tekst
      TMP z tabulatorem `<pos>` — klawisz + czynność, wiersze zawsze równo; zgodne z `DevicePlayerInput`: A/D i strzałki — skręt,
      Shift + A/D — teleport, Shift — podgląd teleportu, Spacja — nurkowanie, Enter — start), „WRÓĆ”. Start zablokowany, gdy
      panel otwarty. Do istniejącej sceny dołożone przez **Create Game UI** (`StartMenu.AddHelpUi` — tylko brakujące obiekty;
      „Opcje” zjechały niżej, bo stały w domyślnym miejscu).
- Sprzątanie: ręczne testy finału kodem P zapisały w PlayerPrefs „rekord” 0:01.1 — przywrócony poprzedni 0:53.2.
  Do decyzji: nie zapisywać wyników przejazdów z kodem P (warp robi z rekordu fikcję).
- Testy: 339 EditMode (+6 `MenuCameraShotTests`) + 73 PlayMode (+1 kamera menu → przelot za statek, +2 „Jak grać”).
  Ustabilizowany `Credits_RollIn_AndEndWithThanks` (czeka do 5 s czasu zamiast 200 klatek).

### Etap 9f — Mgła w buildzie, sprzątanie projektu, przycisk „Wyjdź” ✅
- [x] **Mgła w buildzie** (błąd: w edytorze była, w buildzie nie): Graphics → **Fog Modes = Custom** z mgłą liniową
      (przy „Automatic” Unity wycinał warianty shaderów z mgłą, bo w scenie mgła była wyłączona — włączamy ją z kodu);
      mgła liniowa włączona też w scenie. Setup Visuals ustawia oba; test `Build_KeepsTheLinearFogShaders`.
      Cienie: przy 15 m widać było „doładowywanie” ostrości tuż za statkiem → pierwsza kaskada **40 m** (`shadowNearCascade`
      w presecie, max 40% zasięgu cieni) i mapa cieni na PC **4096** (test `PcShadows_HaveAHighResolutionShadowMap`).
- [x] **Planeta usunięta** (decyzja autora 2026-12-03): `SkyPlanet`, `PlanetMeshBuilder` (+ testy), shader `ToTheStars/Planet`,
      materiały `PlanetBody` / `PlanetRing`, ustawienia `planet*` w presecie, komponent na GameFlow.
- [x] **Sprzątanie** (analiza zależności sceny `Game` + `Resources` + potoków URP): usunięte stare sceny (Menu, Instruction,
      EndGame, GameWon, ExitConfirm, `notUsed/*`), stare skrypty v1 (`Gracz`, `RockMovement`, `RockSpawner`, `ScoreManager`,
      `SManager`, `TheEnd`) i nieużywany `CrashHandler`, wyłączone obiekty v1 w scenie (Plane, Rock, RockSpawnerManager, Player,
      ScoreManager), folder `Prefabs` (stare skały, menedżery, przycisk), animacje, `Textures and Sprites`, materiały `Base*`,
      readme szablonu URP (`TutorialInfo`, `Readme.asset`). **Zostawione celowo:** `TextMesh Pro` (zasoby pakietu),
      `UniversalRenderPipelineGlobalSettings` i `DefaultVolumeProfile` (wymagane przez URP), preset `Fast`,
      `InputSystem_Actions` (domyślne akcje Input System), licencja `OFL.txt`, eksporty `.obj` modeli (do edycji w Blenderze).
- **Jak działają modele (statek, skały, drony, crawlery):** kształt jest generowany **kodem** (`ShipMeshBuilder`,
  `RockMeshBuilder`, `EnemyMeshBuilder` — testowalne), a **wypiekacze** w edytorze (Tools → To The Stars → Bake … Model)
  zapisują go jako zwykły model w projekcie: siatka `*Mesh.asset` + prefab z materiałami + `.obj` do Blendera. Gra używa
  zapisanych prefabów (`Assets/Models/...`); kod generuje siatkę w locie tylko awaryjnie (np. w testach, gdy prefab nie ma siatki).
  Ponowne wypieczenie nadpisuje pliki z zachowaniem GUID-ów (odwołania w scenie zostają).
- [x] **Przycisk „Wyjdź”** — ostatni w prawej kolumnie menu (pod „Opcje”); w buildzie zamyka grę, w edytorze kończy Play Mode
      (`FinaleDirector.QuitAction`, w testach podstawiana); nieaktywny przy otwartych opcjach / sterowaniu. Dołożony do sceny
      przez Create Game UI (`StartMenu.AddMissingUi` → `AddHelpUi` + `AddExitUi`).
- Testy: 341 EditMode + 75 PlayMode (+2: „Wyjdź” zamyka grę, nie działa przy otwartym panelu).

### Etap 9g — Modele w stylu gry: jeden język materiałów (TDD)
> **Decyzja (2026-12-03):** minimalistyczny, elegancki low poly — **gracz = światło** (kość słoniowa, przyciemniona kabina,
> turkus tylko w dyszach), **przeciwnicy = ciemność** (matowy grafit + jedno ciepłe czerwone światło zagrożenia),
> **skały = pustynia** (piaskowiec z koloru piasku). Bez konkurujących nasyconych kolorów. W dwóch krokach: 1) paleta,
> 2) kształty.

**Krok 1 — paleta ✅:**
- [x] `Core/Game/ModelPalette` — jedno źródło kolorów modeli (`ShipHull/Accent/Canopy/Engine`, `EnemyBody/Accent`, `DroneBody`,
      `EnemyLight` + `EnemyBlink`, `Sandstone(sand)` = kolor piasku ciemniejszy i spokojniejszy). Wcześniej: pomarańczowe skrzydła,
      turkusowe drony z żółtymi pasami, żółto-czarne crawlery z czerwonymi i pomarańczowymi światłami, szaro-brązowe skały.
- [x] **Tools → To The Stars → Apply Model Palette** (`ModelPaletteApplier`) wpisuje paletę do materiałów i do koloru
      `BlinkingLight` w prefabach Drone / Crawler (częstotliwość i submesh zostają). Wypiekacze modeli też biorą kolory z palety
      (ponowne wypieczenie nie cofa zmian); zapasowe materiały `ShipVisual` też.
- Testy: `ModelPaletteTests` (+5 zasad: gracz jasny, przeciwnicy ciemni i matowi, jedno ciepłe światło, brak nasyconych
  powierzchni, skały z piasku) + `ModelMaterialsTests` (+2: materiały i światła w prefabach mają kolory z palety).
  348 EditMode + 75 PlayMode.
- Obserwacja: za dnia ciemne sylwetki przeciwników są czytelne, **nocą giną** (światła to małe punkty u podstawy) →
  w kroku 2 światło zagrożenia jako cienka świecąca linia wzdłuż całej bryły.

**Krok 2 — kształty ✅:** kolizje bez zmian.
- [x] `LowPolyBuilder.Frustum` — ścięty ostrosłup / graniastosłup (promień 0 = wierzchołek), baza dla nowych brył.
- [x] `EnemyMeshBuilder` (przepisany): **monolit** (`HaulerDrone`) — lewitujący, fasetowany obelisk wypełniający kolumnę
      kolizji: płaskie ostrze u dołu (≤ 0,3 m — pod blokiem da się przelecieć), trzon z 3 segmentów zwężający się ku górze,
      piramida-czapka; **4 świecące linie** wzdłuż krawędzi (grubość ≥ 0,14 m, żeby z bloomem były widoczne z daleka nocą).
      Kolizja to pionowy walec, a dron się obraca, więc **środek ściany** (apotema, nie krawędź) zakrywa walec do 0,6
      wysokości kolumny; wyżej obelisk zwęża się swobodnie. Test sprawdza zakrycie w każdym kierunku co 5°. **Mały dron** = ostry odłamek
      (rozciągnięty ośmiościan) ze świecącym pierścieniem. **Crawler** = niska sześciokątna skorupa z czapką na 4 cienkich
      nogach, świecąca szczelina dookoła. Zamiast wirnika i liny.
- [x] `RockMeshBuilder` — 5–7 cięć (większe ściany) i wspólne pochylenie „wiatrem” (ścinanie po normalizacji, potem
      ponowna normalizacja x do ±1, więc rozmiar się nie zmienia).
- [x] `ShipMeshBuilder` — smuklejszy grot: skrzydła odchylone do tyłu, niskie skośne stateczniki, dłuższy nos.
- [x] Światło zagrożenia „oddycha” zamiast gasnąć: `ModelPalette.EnemyBlinkMinimum = 0.55` (`BlinkingLight.Minimum`,
      ustawiane przez wypiekacz i Apply Model Palette).
- **Naprawiony błąd:** emisja świateł przeciwników i dysz statku była po cichu wyłączona. URP przy walidacji materiału
  (zapis/import) ustawia `_EMISSION` tylko, gdy `globalIlluminationFlags` jest emisyjna, a było `None`. `ModelPaletteApplier`
  ustawia teraz `RealtimeEmissive`. Test `GlowingMaterials_HaveEmissionEnabled` pilnuje tego.
- Modele wypieczone ponownie (Bake Ship / Rock / Enemy Models). Testy: +4 przeciwnicy, +1 skały, +2 statek, +1 emisja,
  +progi grubości linii i minimalnej jasności. 353 EditMode + 75 PlayMode.

### Etap 9h — Menu: światło na statek i spokojniejsze przyciski (TDD) ✅
> **Decyzja (2026-12-03):** w menu (noc) statek ginął w ciemności, a brzoskwiniowe paski pod przyciskami gryzły się z resztą.
- [x] `Core/Game/UiPalette` — kolory UI: `Ink`, `Muted`, **jeden akcent = turkus dysz statku** (ten sam odcień co
      `ModelPalette.ShipEngine`, spokojniejszy), `ButtonLine` neutralna kość słoniowa. `Ui.Ink/Muted/Accent` biorą wartości stąd
      (akcent zmienił się z brzoskwini na turkus także w HUD: pasek postępu, napis nieśmiertelności, linie nagłówków, checkbox).
- [x] Przyciski: drugorzędne **bez linii w spoczynku**, po najechaniu rysuje się cienka neutralna linia; główny
      („Ucieknij do gwiazd”, krój Light) ma mały turkusowy znacznik (`PrimaryMarkerWidth` = 20), który rośnie po najechaniu.
- [x] `Core/Game/MenuKeyLight` + `Runtime/Game/MenuShipLight` — ciepłe światło punktowe (spot) na statek tylko w menu
      (dziecko `PlayerShip`, z góry od strony kamery menu: wydobywa jasny kadłub, księżyc zostaje chłodnym światłem od spodu).
      Po starcie gaśnie płynnie w czasie przejazdu kamery (1,8 s), w trakcie gry jest wyłączone (bez kosztu).
- [x] **Tools → To The Stars → Apply Menu Look** (`MenuLookApplier`) — przestylowuje ISTNIEJĄCE UI w scenie (zasada §4.1:
      niczego nie usuwa ani nie przebudowuje) i dodaje `MenuShipLight`, jeśli go brakuje. Nowe elementy z `Create Game UI`
      dostają ten sam styl z `Ui.TextButton`.
- Testy: `UiPaletteTests` (+3), `MenuKeyLightTests` (+3), `StartMenuTests` (+2: wygląd przycisków, gaśnięcie światła).
  359 EditMode + 77 PlayMode.

> **Uwaga — wolne wejście w Play (diagnoza 2026-12-03):** każdy Play przeładowuje domenę; w długiej sesji edytora czas rósł
> z 2–3 s do ~35 s przez wyciek wewnętrznych `TextCore.FontAsset` Unity (≈21 na przeładowanie, nie nasz kod ani pakiety).
> Lekarstwo doraźne: restart edytora. Na stałe: Enter Play Mode Settings → bez Domain Reload (kod jest gotowy:
> `GameConfig.ResetStatics`, `StarDome` czyści `Instance` w `OnDestroy`).

### Etap 9i — Anty-aliasing (TDD) ✅
- **MSAA**: PC_RPAsset 4×, Mobile_RPAsset 2× (wcześniej wyłączone — poszarpane krawędzie low-poly i ostrych grzbietów wydm).
- Dlaczego MSAA, a nie postprocesowe AA na kamerze: low-poly to same krawędzie geometrii, które MSAA wygładza bez rozmywania
  obrazu (FXAA/SMAA lekko mydlą detale i tekst UI w świecie) i bez smug przy szybkim ruchu (TAA ciągnie ślady za przeszkodami
  w runnerze). Kamera zostaje z `Anti-aliasing: None`.
- Test: `AntiAliasingTests` (EditMode) pilnuje 4× / 2×.

### Etap 9j — Nowe napisy końcowe (TDD) ✅
- Kolejność: **TO THE STARS** → AUTOR: Kamil Lewandowski → STWORZONE W: Unity (bez wersji i URP) → **Dziękuję za grę!**
  z czasem ucieczki pod spodem („Twój czas: m:ss.d”, `GameTexts.YourTime`).
- Czas ucieczki jest ukryty w trakcie przewijania i **pojawia się razem z „Naciśnij dowolny klawisz”** (`CreditsRoll.EndFade`).
- `CreditsRoll` (Core) liczy dwa bloki: napisy jadą ze stałą prędkością i **odjeżdżają za górną krawędź**, a podziękowanie
  (po odstępie `gap`, domyślnie 420 j. UI) **zatrzymuje się środkiem na środku ekranu**. Koniec (`Duration`) = podziękowanie
  stoi i napisów już nie widać — wtedy pojawia się podpowiedź o powrocie na start.
- Scena: UI → Credits → `Roll` (treść napisów), `Thanks` (podziękowanie) i `Thanks/Time` (czas wpisywany przez grę).
  `CreditsRoller.AddMissingUi` dokłada tylko brakujące `Thanks`/`Time`, istniejących obiektów ani treści nie rusza, i działa
  wyłącznie w edytorze (Tools → To The Stars → Create Game UI) — nigdy w trakcie gry (§4.1). Zmiana treści napisów w scenie
  to jednorazowa, punktowa edycja tekstu `Roll` (jak ręcznie w Inspectorze). Czas zapamiętuje `FinaleDirector` przy starcie
  finału (`escapeTime`).
- Testy: `CreditsRollTests` (EditMode, 7), `FinaleTests.Credits_RollIn_AndEndWithThanks` + `Credits_TimeIsHidden_WhileTheCreditsRoll` (PlayMode: treść, czas razem z podpowiedzią, podziękowanie
  na środku, reszta za ekranem).

### Etap 10a — Tempo zręcznościowe: dłuższa trasa, odstępy w czasie reakcji (TDD) ✅
Problem: wszystkie odstępy były w metrach, a gracz odczuwa je w sekundach. Przy 30→75 m/s przerwa między grzbietami
(70–140 m) kurczyła się z 2,3–4,7 s do 1–2 s, a gęstość przeszkód dodatkowo rosła na metr — trudność rosła podwójnie;
do tego przy większej prędkości skok jest dłuższy, a lądowanie trafiało w następny grzbiet.
- **`TrackPace`** (Core/Terrain): prędkość docelowa w miejscu trasy (jak `ProgressiveSpeed`), `Scale(z)` = prędkość / prędkość
  startowa. Odstępy w presecie = odstępy **na starcie**; dalej generatory mnożą je przez `Scale`, a gęstości dzielą przez `Scale`
  (tyle samo na sekundę, nie na metr). `TrackPace.Constant` = stare zachowanie (metry) — domyślne, gdy tempa nie podano.
- `TerrainGenerator` buduje `DuneField(settings, seed, TrackPace.From(Progression, trackLength))`; `DuneField.Pace` przejmuje
  `ObstacleLayoutGenerator` (i `RockPlacer`). Zmiana krzywej prędkości w presecie regeneruje teren (snapshot).
- Wydmy: przerwa między grzbietami × `Scale` (na końcu 175–350 m); wydmy pojedyncze ÷ `Scale`, także gwarantowane minimum
  (liczone w każdym odcinku, żeby dokładanie brakujących nie wyrównywało gęstości).
- Przeszkody: liczba dronów/crawlerów/skał ÷ `Scale`, minimalne odstępy dronów i crawlerów × `Scale`, dron „za grzbietem”
  dalej za grzbietem (dłuższy lot).
- Presety (Default/Fast) i wartości domyślne: **trasa 10 000 m** (~3 min), **wydmy pojedyncze 3 / 10 000 m²** (Fast 4,
  wcześniej 7/9), minimum 1 (wcześniej 2,5).
- **Prędkość boczna nadąża za prędkością do końca**: `lateralMaxMultiplier` = prędkość końcowa / `lateralReferenceSpeed`
  (Default 3, Fast 3,8; wcześniej 2,2 — unik przestawał rosnąć przy ~55 m/s).
- Testy: `TrackPaceTests` (5), `DuneLayoutGeneratorTests` (+3: przerwa = czas reakcji, rzadsze wydmy przy prędkości, reguły),
  `ObstacleLayoutGeneratorTests` (+2: mniej przeszkód na metr przy prędkości, odstępy dronów/crawlerów × tempo),
  `GameTuningTests.TuningAssetsInProject_AreArcadePaced`.
- Do sprawdzenia w grze: czy 3 minuty to dobra długość, czy przerwy między grzbietami (2,3–4,7 s) nie są za długie/krótkie
  — strojenie w presecie (`ridgeGapMin/Max`, `singlesPer10000m2`, gęstości przeszkód).

### Etap 10b — Kolizja statku: szeroka, płytka i niska (TDD) ✅
- Wcześniej statek był walcem r = 1.1 m, wysokość 0.9 m (spód 0.3 m nad terenem). Teraz to **poziomy pasek**:
  półszerokość `shipRadius` = 1.1 m (bez zmian — unik w bok musi zmieścić cały statek), głębokość `shipDepth` = 0.15 m,
  wysokość `shipHeight` = 0.2 m, płytka w połowie dawnego kadłuba (`shipClearance` 0.65 → środek 0.75 m jak wcześniej).
  Otarcia nosem/tyłem i o wierzch/spód przeszkód są wybaczane — bardziej zręcznościowo.
- `ShipSweep.HalfWidth` (≥ `Radius`, domyślnie = `Radius` — stare wywołania bez zmian); `ObstacleField.FirstHit` sprawdza
  szeroki statek rzędem kółek o promieniu głębokości co ≤ 0.4 m na całej szerokości (przeszkody są dużo większe, więc nie
  „przecisną się” między kółkami). Używają tego `PlayerController` i `DashPredictor` (podgląd teleportu).
- Testy: `ShipHitboxTests` (4): bok statku dalej zahacza, nos 0.5 m przed skałą już nie, płytka mieści się pod blokiem drona,
  wartości domyślne.

### Etap 10c — Trudniej: drony na torze lotu, ściany z dwiema przerwami, ostra końcówka (TDD) ✅
Uwagi z gry: za łatwo, drony „mało robią”, ściana z jedną przerwą przy krawędzi bywa nie do zdążenia (jedyny trudny,
ale nieuczciwy segment), końcówka za łatwa. Decyzja: zostajemy przy generatorze proceduralnym (bez ręcznych presetów układów).
- **`JumpPredictor`** (Core/Player): przewiduje skok statku jadącego prosto — na ziemi vy = v·∂h/∂z, oderwanie według tej
  samej `LaunchRule` co w grze, dalej rzut ukośny do lądowania (`PredictedJump.HeightAt(z)`). Krótkie podskoki na drobnych
  nierównościach podjazdu (lot < `minFlight`) są pomijane.
- **Drony na torze lotu**: dron „nad wydmą” (`crestBias` 0.85, z czego `ridgeShare` 0.8 za grzbietem — przez grzbiet skacze
  każdy) stoi w środkowej części przewidzianego lotu (prędkość z tempa × `flightSpeedFactor` 0.9), a płytka zderzenia statku
  wchodzi w kolumnę od spodu o `flightOverlapMin–Max` (0.5–2 m). Spód zostaje ≥ `flightGroundClearance` (2 m) nad terenem —
  unik: skręt albo nurkowanie (Spacja) pod drona. Bez skoku (wolno, łagodna wydma) — za grzbietem jak wcześniej.
- **Ściany: 2 przerwy** (`gapCount`), po jednej w każdej połowie toru z losowym przesunięciem (`gapJitter` 0.6) — z każdego
  miejsca najbliższa przerwa ≤ ~25 m (wcześniej nawet 60 m). `WallSpec.GapCenters`.
- **Ostra końcówka**: rampa trudności `postęp^difficultyExponent` (2 — połowa trasy = ćwierć przyrostu) dla skał, dronów
  i crawlerów; wyższe wartości końcowe: skały 10 → 18 / 10 000 m² (Fast 20), drony 3.5 → 6 / 100 m (Fast 7), crawlery
  3 → 5 (Fast 5.5); sekcje na końcu: spokój 0.3 → 0.1, mieszane 4 → 5. Ostatnie 20% trasy ≥ 2× więcej przeszkód na sekundę
  niż pierwsze 20%.
- Generator dostaje grawitację z presetu (`ObstacleSpawner.Gravity`).
- Testy: `JumpPredictorTests` (5), `ObstacleLayoutGeneratorTests`: dwie przerwy w zasięgu, przerwy wolne, ≥ 35% dronów na
  torze lotu i zawsze miejsce na nurkowanie, końcówka ≥ 2× trudniejsza, rampa trudności.

### Etap 11 — Muzyka i wschód słońca na dropie (TDD) ✅
- Utwory (`Assets/Music`): menu „Beyond the Last Orbit” (172 s, w pętli), gra „Beyond The Burning Horizon” (175 s, drop
  w 48. sekundzie). Import: **Streaming** (bez rozpakowywania do pamięci), bez 3D.
- **`MusicModel`** (Core): menu → utwór menu; jazda → utwór gry od pierwszej chwili czasu jazdy (w czasie dojazdu kamery
  cisza); przez finał i napisy dalej utwór gry; zderzenie → wyciszenie. Czas utworu trzymany równo z czasem jazdy
  (`NeedsResync`, tolerancja 0.15 s), więc drop zawsze trafia we wschód.
- **`MusicDirector`** (Runtime, obiekt „Music” w scenie): dwa `AudioSource` 2D, utwory i głośność w Inspectorze, wyciszanie
  `fadeTime`.
- **Wschód na dropie**: `VisualSettings.sunHorizonTime` (Default 50 s — dobrane w grze, drop jest w 48. s; Fast 48 s) —
  `DayCycleModel` liczy wstecz początek wschodu (odwrotność
  smootherstepu), żeby środek słońca stanął na horyzoncie (0°) dokładnie w tej sekundzie, niezależnie od długości wschodu.
  0 = stare zachowanie (`nightDuration`).
- **Mgła**: ogólnie rzadsza (`fogEnd` 320 → 420 m, nadal od gracza), ale `DayCycleModel.FogEnd(t)` gęstnieje przez
  `fogSunriseBuild` (10 s) przed wschodem do `fogSunriseEnd` (180 m) — najgęstsza, gdy słońce wychodzi — i rozwiewa się przez
  `fogSunriseClear` (12 s). Teren buduje się do najdalszej mgły (`FogModel.VisibleDistance` = fogEnd).
- Uwaga: utwór gry (175 s) jest krótszy niż przejazd (~190 s przy Default) — kończy się chwilę przed metą.
- Testy: `SunriseDropTests` (6), `MusicModelTests` (6), `StartMenuTests.Music_MenuTrackInTheMenu_RunTrackFollowsTheRunClock`.

### Etap 11b — Poprawki: hologramy teleportu, bujanie w menu (TDD) ✅
- **Hologramy nie w menu**: `DashPreviewRule.ShouldShow` (Core) — tylko w trakcie jazdy przy trzymanym Shift: nie gdy statek
  czeka na ekranie startowym (`PlayerController.IsHeld`), nie po zderzeniu, nie w finale (`IsFrozen`).
- **Chwila przerwy po teleporcie**: przez `HideAfterDash` = 0.2 s po teleporcie hologramy są ukryte (od razu, bez
  wygaszania), nawet gdy gracz wciąż trzyma Shift; potem wracają (czerwone, bo dash się ładuje). Czas od teleportu z
  odliczania ładowania (`PlayerController.TimeSinceDash`). Wartość w Inspectorze `DashHologram.hideAfterDash`.
- **Wolniejsze bujanie w menu**: `ShipVisualSettings.menuBobFrequency` 0.45 Hz (w jeździe 1.5 Hz). Bujanie liczone fazą
  (`ShipPose.AdvanceBob`), więc przejście menu → jazda nie przeskakuje wysokości statku.
- Testy: `DashPreviewRuleTests` (5), `ShipPoseTests` (+2), `DashHologramTests` (+2: brak w menu, przerwa po teleporcie).

### Etap 11c — Drony: zawsze w zasięgu skoku, model zakrywa zderzenie; naprawiony niestabilny test (TDD) ✅
- **Niestabilny test `Models_AreBiggerThanTheirColliders` — przyczyna**: mierzył `renderer.bounds`, czyli pudełko opisane
  na obróconym pudełku siatki. Dron się obraca (90°/s), a przy 45° takie pudełko jest o 41% szersze od bryły — wynik zależał
  od chwilowego obrotu (osobno test „przechodził”, w pełnym zestawie nie). Teraz test mierzy prawdziwą bryłę: najwęższy
  zasięg wierzchołków w dowolnym kierunku poziomym.
- Test ujawnił prawdziwy błąd: **mały dron (bez bloku) był węższy niż jego zderzenie** (~0.53 promienia). `EnemyMeshBuilder.Drone`:
  pierścień w pasie ma apotemę = promień (zakrywa walec zderzenia w każdym kierunku), odłamek tuż w nim. W obecnych presetach
  wszystkie drony mają blok (monolit sprawdzany osobnym testem), więc w grze nie było tego widać.
- **Drony „za daleko” — przyczyna**: drony, dla których generator nie znalazł skoku, stawiał „za grzbietem jak dawniej”
  (10–55 m za szczytem, spód ≥ 3.2 m nad terenem) — statek lądował przed nimi i przejeżdżał pod spodem; tak samo drony
  losowe (15%). Do tego wolniejszy statek skacze krócej niż zakładane 90% prędkości.
- Poprawka: drony **tylko na torze lotu** (bez skoku przy wydmie — próba przy innej; usunięty `crestBias`). Skok przewidywany
  dla **dwóch prędkości** (`flightSpeedMin` 0.8, `flightSpeedMax` 1.0 prędkości docelowej); dron stoi w części lotu wspólnej
  dla obu (15–75%), spód liczony od niższego toru, kolumna sięga ponad wyższy — trafia wolniejszy i szybszy statek.
- Bez podanego tempa (testy) przewidywanie skoków używa domyślnej krzywej prędkości (30 → 75 m/s).
- Wydajność: skok dla wydmy i pasa toru (co 2 m) liczony raz (pamięć podręczna), krok przewidywania 0.5 m, teren pod dronem
  co 1 m z szybkim odrzuceniem — generowanie przeszkód ~0.1 s.
- Testy: `Drones_StandInTheFlightPath_ForSlowerAndFasterJumps` (≥ 85% dronów trafia skok przy 80% i 100% prędkości, zawsze
  miejsce na nurkowanie), `SmallDrone_CoversItsRadius_InEveryDirection`, poprawiony `Models_AreBiggerThanTheirColliders`.

### Etap 12 — Rekordy, kody, końcówka napisów, opcje (TDD) ✅
- **Sterowanie (panel „Jak grać”)**: bardzo krótki cel (`StartMenu.DefaultGoal`: „Doleć do góry na końcu pustyni i wystrzel
  w gwiazdy. Zderzenie kończy przejazd.”), kolumny cel / sterowanie rozsunięte (odstęp ~210 j., cel x −370 szer. 500,
  sterowanie x 380). W scenie: punktowa zmiana tekstu i pozycji tych obiektów (nic innego).
- **O włącza / wyłącza nieśmiertelność** (`RunAssist.ToggleInvincibility`; P nadal włącza + skok przed górę).
- **Nieśmiertelność choć raz w przejeździe → bez rekordu** (`RunAssist.Used` → `ScoreKeeper.Record(result, assisted)`):
  wynik zapisany jako ostatni, rekord bez zmian. Menu: „… — nie wliczono do rekordu”. Koniec gry (pod czasem w napisach):
  „Nowy rekord!” albo „Nieśmiertelność — czas nie wlicza się do rekordu” (`GameTexts.FinishNote`).
- **Rekord w %**: dopóki nie ma żadnej ucieczki, rekordem jest najdalej przejechany % trasy (`ScoreKeeper.BestProgress`,
  `GameTexts.Best` → „55% trasy”); rozbicie dalej niż dotąd = „nowy rekord”. Pierwsza ucieczka zastępuje % czasem.
- **Napisy: najpierw czas, potem podpowiedź**: czas (z komunikatem) pojawia się na końcu przewijania, „Naciśnij dowolny
  klawisz” po `CreditsRoll.HintDelay` = 1.6 s; klawisz wraca na start dopiero, gdy podpowiedź się pojawi.
- **Opcje → „Wyczyść rekord”** (`StartMenu.AddResetRecordsUi` dołożony do sceny, `PressResetRecords` → `ScoreKeeper.ResetRecords`).
  `IKeyValueStore.DeleteKey`.
- Testy: `RecordRulesTests` (9), `StartMenuTests` (+4), `FinaleTests` (+2, poprawiony test napisów).

### Etap 12b — Drugi utwór, potwierdzanie czyszczenia rekordu, bez kodu P (TDD) ✅
- **Muzyka gry: dwa utwory po kolei** — „Beyond The Burning Horizon” (175 s), potem „Beyond the Solar Rim” (182 s,
  `MusicDirector.runMusicNext`), po drugim cisza. `MusicModel.RunPlaylistAt(czas jazdy, długości)` → (utwór, miejsce);
  czas każdego utworu trzymany równo z czasem jazdy. Import nowego utworu: Streaming, 2D.
- **„Wyczyść rekord” wymaga potwierdzenia**: pierwsze kliknięcie zmienia napis na „Na pewno? Kliknij ponownie”, drugie
  kasuje rekord; zamknięcie / ponowne otwarcie opcji anuluje (`StartMenu.ResetRecordsConfirmPending`).
- **Rekord między uruchomieniami gry** — już działało: `PlayerPrefsStore` + `PlayerPrefs.Save()` po każdym przejeździe.
- **Usunięty kod P** (nieśmiertelność + skok przed górę: `ActivateCheat`, `DebugSettings.warpDistanceBeforeMountain/WarpZ`
  i ich testy). Zostaje O.
- **HUD po O**: „Nieśmiertelność — wynik nie liczy się do rekordu”, a po wyłączeniu zostaje „Wynik nie liczy się do rekordu”
  (`GameTexts.AssistNote`, `GameHud.Assist` ← `FinaleDirector`). Opis kodu w opcjach (scena) zaktualizowany — bez P.
- Testy: `MusicModelTests` (+2), `RecordRulesTests` (+1), `StartMenuTests` (+2, potwierdzenie), `FinaleTests` (+1 HUD,
  −2 testy kodu P).

### Etap 12c — Poprawki: muzyka po starcie z rampy, napis „poza rekordem” (TDD) ✅
- **Muzyka zacinała się po wystrzeleniu z rampy** — przyczyna: w finale statek jest zamrożony (`player.Freeze()`), więc czas
  jazdy stoi, a utwór był co 0.15 s cofany do tej zamrożonej chwili (synchronizacja z czasem jazdy) → zapętlony krótki
  fragment. Teraz synchronizacja tylko w trakcie jazdy (`MusicModel.FollowsRunClock` = Playing); w finale i napisach muzyka gra
  swobodnie, drugi utwór startuje, gdy skończy się pierwszy, po nim cisza. Dodatkowo: utwór, który właśnie dobiegł końca,
  nie jest wznawiany na ostatnich milisekundach (zanim czas jazdy przekroczy jego długość).
- **HUD po O — dwa osobne napisy w stałych miejscach** (wcześniej jeden zmieniał treść i „przeskakiwał”): turkusowe
  „Nieśmiertelność” (gdy włączona) i pod nim biały „Wynik nie liczy się do rekordu” (`GameHud.recordNoteText`, dołożony
  do sceny przez `GameHud.AddMissingUi`) — zostaje po wyłączeniu O.
- Testy: `MusicModelTests.RunClock_IsFollowedOnlyWhileDriving`, `FinaleTests.Music_KeepsPlaying_AfterTheLaunch`,
  `FinaleTests.Hud_ImmortalityLabel_WithAWhiteNoteBelow_ThatStaysAfterSwitchingOff`.

### Etap 12d — Poprawki: „REKORD” bez zlepionych liter, minimalne wyniki w menu, mniejszy przechył (TDD) ✅
- **„REKORD”: K, O, R nachodziły na siebie** — przyczyna: kerning (dosuwanie par liter). Tabela kerningu Manrope w atlasie
  dynamicznym ma za mocne pary (K-O ~6 px przy 14 pt), co przy rozstrzelonych wersalikach daje zlepione litery. Etykiety
  (`Ui.Label`, napisy przycisków) mają teraz wyłączony kerning (`Ui.NoKerning`) — przy szerokim odstępie liter i tak nic nie daje;
  w scenie punktowo wyłączony w 11 istniejących etykietach. Test `UiLabelTests`: litery nigdy się nie stykają.
- **Menu: same wartości** — ostatni wynik i rekord to tylko `42%` albo `1:35.0` (bez „Rozbity na … trasy — nowy rekord!”),
  `GameTexts.ResultValue` / `GameTexts.Best`. Komunikat o rekordzie / nieśmiertelności zostaje na końcu gry i w HUD.
- **Przechył statku 28° → 18°** (`maxBankAngle`, presety i domyślnie): model ma rozpiętość ±1.71 m i unosi się 0.47 m
  (0.5 − bujanie); przy 28° koniec skrzydła schodził 11 cm pod płaski piasek. Test na presetach: przy pełnym przechyle
  skrzydło ≥ 12 cm nad piaskiem (18° → 17 cm).

### Etap 13 — Opcje: głośność muzyki, przełącznik trybu nieśmiertelności, rekord (TDD) ✅
- **„Wyczyść rekord” nieaktywne, gdy nie ma czego czyścić** (`ScoreKeeper.HasRecord`): napis „Brak rekordu”, przygaszony,
  bez reakcji na najechanie (`UiHover` zna stan nieaktywny — `disabledAlpha`), kliknięcie nic nie robi; tak też zaraz po
  wyczyszczeniu.
- **Głośność muzyki**: `GameOptions.MusicVolume` (0–1, domyślnie 1, zapis w PlayerPrefs), `MusicDirector.VolumeScale` =
  głośność główna × opcja.
- **Wygląd (futurystyczno-minimalistyczny)**, układ **wyśrodkowany w dwóch kolumnach** (`StartMenu.OptionsLayout`): nazwy
  po lewej, wyrównane do prawej krawędzi przy środku (−40), kontrolki po prawej od +40.
  - „Muzyka” — suwak `Ui.Slider` jako **pasek 20 segmentów** (`UiSegmentBar`): cienkie pionowe kreski, zapalone turkusem do
    wartości, ostatnia zapalona wyższa (wskaźnik), bez gałki (niewidoczny uchwyt na całej szerokości); obok „70%”.
  - „Nieśmiertelność (O)” — krótka nazwa, bez opisu i myślnika; przełącznik `Ui.Switch` (`UiSwitch`): **cienka ramka**
    (linie 2 j.), w środku blok — po lewej przygaszony, po prawej turkusowy, ramka zapala się razem z nim; obok „WŁ.” / „WYŁ.”.
    Przy otwieraniu opcji ustawia się od razu (`Snap`), zmiana — płynnie.
- **Zasada UI**: `StartMenu.AddOptionsUi` dokłada tylko brakujące; nic nie jest kasowane. Stary kwadratowy przełącznik
  (`CheatToggle`) i obiekty z pierwszej wersji tego etapu (`MusicCaption/MusicSlider/MusicValue/CheatSwitch (stary)`) są
  w scenie ukryte — można je usunąć ręcznie. Elementy stojące w dawnych domyślnych miejscach (nazwa trybu, „Wyczyść rekord”,
  „Wróć”) przeszły do nowego układu.
- Testy: `GameOptionsTests` (+2), `RecordRulesTests.HasRecord_…`, `StartMenuTests` (+6: przycisk nieaktywny, suwak zapisuje
  i pokazuje %, głośność trafia do muzyki, przełącznik z krótką nazwą i stanem, układ wyśrodkowany, pasek segmentów).

### Etap 14 — Znacznie trudniej (presety, TDD) ✅
Uwaga z gry: za łatwo. Zmienione tylko presety (Default i Fast), prędkość bez zmian (długość przejazdu i zgranie z muzyką).
- Gęsto od startu: skały 4 → 8 / 10 000 m² na starcie, 18 → 26 na końcu (Fast 9 → 28); drony 2.2 → 3.5 / 100 m, koniec 6 → 9
  (Fast 4 → 10), odstęp dronów 14 → 11 m; crawlery 1.8 → 3, koniec 5 → 7.5 (Fast 3.3 → 8), odstęp 22 → 18 m.
- Rampa trudności `difficultyExponent` 2 → 1.2 — trudność rośnie od początku, nie dopiero w końcówce.
- Mniej oddechu: wagi sekcji spokojnych 0.4 → 0.15 (koniec 0.1 → 0.05), mieszane na starcie 1.5 → 3; spokojne sekcje mają
  skały 0.4 → 0.7; pola skał mają więcej ścian (1.5 → 2).
- Szybsze crawlery: okres 2.5–5 s → 1.8–3.5 s. Węższe przerwy w ścianach: 12 → 10 m (≥ `minPassGap` 8 m, statek 2.2 m).
- Efekt (5 seedów, Default): ok. 2× więcej skał, ~1.7× dronów i crawlerów, 1.3× ścian; pierwsza trzecia trasy prawie 2× gęstsza.
- Test: `GameTuningTests.TuningAssetsInProject_AreHard_FromTheStart` (gęstość startowa, rampa, mało spokojnych sekcji,
  szybsze crawlery, węższe przerwy, końcówka dalej ≥ 2× gęstsza od początku).

### Etap 15 — Crawler bez nóg: unosząca się skorupa (TDD) ✅
- Problem: crawler stoi na stałej wysokości `BaseY` przez cały patrol (do ±20 m w bok), a teren pod nim się zmienia —
  nogi raz zapadały się w piasek, raz wisiały w powietrzu (typowo 0.2–0.6 m, rzadko do 3 m).
- `EnemyMeshBuilder.Crawler`: bez nóg i bez dociskania do ziemi — skorupa (z szczeliną światła) unosi się nad piaskiem,
  spód ok. 0.32 wysokości modelu nad terenem (w grze ~0.9 m), więc drobne nierówności nie są widoczne. Zderzenie bez zmian.
  Skorupa szersza (0.8 → 0.9 promienia), żeby bez nóg nadal zakrywała strefę zderzenia z każdej strony.
- Przepieczone: `Crawler.obj`, `CrawlerMesh.asset` (Tools → Bake Enemy Models). Model drona po przepieczeniu wychodził inny
  (szerszy blok — siatka w projekcie pochodzi ze starszej wersji kodu), więc pliki drona przywrócone bez zmian.
- Test: `EnemyMeshBuilderTests.Crawler_IsALeglessShell_HoveringAboveTheGround` (nic nie dotyka ziemi, brak nóg poza skorupą).

### Etap 16 — Płynny powrót do ekranu startowego po rozbiciu (TDD) ✅
- Wcześniej: 1 s po rozbiciu twarde przeładowanie sceny (cięcie prosto do menu).
- Teraz: wypadek widać przez `crashReturnDelay` (1 s), potem ekran **płynnie ściemnia się** (0.9 s), za czernią wczytuje
  się scena, a ekran startowy **rozjaśnia się z czerni** (1.3 s). Tak samo powrót po napisach (dowolny klawisz).
- `ScreenFadeModel` (Core): przezroczystość zasłony od bieżącej do docelowej, smoothstep, bez skoku przy przerwaniu.
- `ScreenFader` (Runtime, na GameFlow): czarna zasłona `UI → ScreenFade` (ostatnia = na wierzchu), łapie kliknięcia tylko
  w trakcie przejścia; `FadeInOnNextLoad` (statyczne) przechodzi przez przeładowanie i jest zużywane w `Awake` (bez mignięcia
  menu). Krok czasu ograniczony do 1/30 s — pierwsza klatka po wczytaniu (teren) trwa długo i inaczej przejście by przeskoczyło.
  Czasy w Inspectorze (`fadeOutTime`, `fadeInTime`).
- `FinaleDirector`: `ReturnToMenu` (ściemnienie → `ReloadAction`), w testach `ReloadAction` podmieniane; `Fader`,
  `ReturnToMenuAfterCrash`, `CrashReturnDelay`. Pierwsze uruchomienie gry — bez przejścia.
- Scena: zasłona dołożona przez Create Game UI (`GameUiBaker` dokłada tylko brakującą i podpina `fader`).
- Testy: `ScreenFadeModelTests` (6), `StartMenuTests` (+3: najpierw widać wypadek, stopniowe ściemnienie, przeładowanie raz
  za czernią; menu po rozbiciu zaczyna od czerni i płynnie się rozjaśnia, potem nie blokuje kliknięć; pierwsze uruchomienie
  bez przejścia).

### Etap 17 — Spokojny start bez przeszkód (TDD) ✅
- Wcześniej pierwsze przeszkody stały 50 m za startem (< 2 s jazdy), a od Etapu 14 spokojna pierwsza sekcja też ma skały.
- `startClearance` w presetach: Default 50 → 200 m (~6–7 s, statek dopiero się rozpędza od 20 m/s), Fast 50 → 220 m.
  Dotyczy wszystkiego: skał, ścian, dronów i crawlerów (generator zaczyna strefę przeszkód od `startClearance`).
- Test: `GameTuningTests.TuningAssetsInProject_GiveAQuietStart_WithoutObstacles` (pas ≥ 6 s × prędkość startowa i generator
  naprawdę nie stawia tam żadnej przeszkody).

### Etap 18 — Subtelniejsze hologramy, efekt teleportu (TDD) ✅
- **Hologramy podglądu dasha bardziej przezroczyste**: turkus 0.38 → 0.2, czerwony 0.45 → 0.26 (domyślne w `DashHologram`
  i punktowo w scenie na PlayerShip).
- **Efekt teleportu** (`Runtime/Ship/TeleportEffect` na PlayerShip, matematyka w `Core/Player/TeleportFx`):
  - w miejscu startu zostaje turkusowy **odcisk statku** (ta sama siatka, shader hologramu), rozpływa się w 0.35 s i lekko rośnie;
  - **iskry**: w miejscu startu rozlatują się na zewnątrz, wzdłuż skoku przelatuje **smuga** (co 0.3 m), w miejscu docelowym
    iskry **zbiegają się do statku** (dolatują do środka dokładnie, gdy gasną); kolor HDR → bloom; całość ~0.35 s;
  - `PlayerController.Teleported(przed, po)` — zdarzenie w kroku fizyki, zanim model się przesunie (model stoi jeszcze w starcie).
- Przełączniki `showStreak` / `showAfterimage` (domyślnie włączone). **W scenie na próbę wyłączone** — same iskry w miejscu
  startu i celu (test `SparksOnly_BothEnds_NoStreak_NoAfterimage`).
- Scena: `PlayerShip → TeleportSparks` (system cząsteczek, materiał `EngineTrail` — addytywny miękki punkt) dołożony punktowo;
  na przyszłość robi to też Setup Visuals (tylko gdy brakuje). Parametry w Inspectorze (`TeleportEffect`).
- Testy: `TeleportFxTests` (7: zanikanie i wzrost odcisku, smuga od startu do celu, iskry na zewnątrz / do środka,
  deterministyczne), `TeleportEffectTests` (5 PlayMode: zdarzenie raz z pozycją startu, odcisk w starcie znika, iskry na obu
  końcach i wzdłuż skoku i szybko gasną, brak efektu przy zwykłym skręcie, hologramy subtelne).

### Etap 19 — Piasek niesiony wiatrem, w stylu Journey (TDD) ✅ (do oceny w grze)
- Druga próba wiatru (pierwsza — Etap 9c/7 — usunięta: smugi przy ziemi w kolorze piasku były niewidoczne i nie pasowały).
- Wersja 1 (kropki z grzbietów + kropki przy ziemi) wyglądała „tanio i dziwnie”: pojedyncze punkty po prostych liniach,
  pomarańczowe na pomarańczowym, z daleka mniejsze niż piksel. **Wersja 2 — trzy warstwy, sprawdzona zrzutami w grze:**
  1. **Podmuchy z losowych plam** (`SandGusts`): w kilku (7) losowych plamach (promień 3–8 m) przed statkiem wiatr podrywa
     piasek — plama narasta, 2.5–5 s wyrzuca ziarenka z długimi, zwężającymi się wstęgami (moduł **Trails**, szer. 2.5 m),
     wyginanymi turbulencją (moduł **Noise**), i gaśnie (sin²); zgasłą (albo minięta) zastępuje nowa w innym miejscu.
     (Najpierw wstęgi leciały z grzbietów wydm — wyglądało to dziwnie, autor wybrał losowe plamy.)
  2. **Smugi wiatru** (`WindStreaks`): długie cienkie faliste linie w powietrzu (0.4–12 m nad piaskiem, ~2/3 nisko),
     szybsze niż piasek (× 2.2), mocniejsza turbulencja → „widzialny wiatr”.
  3. **Zasłony piasku** (`SandVeils`): duże (10–24 m) miękkie, prawie przezroczyste kłęby sunące nad pustynią, łagodnie
     „przelewające się” przez grzbiety (wysokość dosuwana do terenu) → głębia i piaskowa mgiełka.
- **Kolor**: oświetlony piasek, rozjaśniony i **blady** (`windSandPale` — zmierza do ciepłej bieli × jasność oświetlenia),
  bo rozjaśniony pomarańcz przesycał się na żółto-zielono. Nocą ciemny (oświetlony), w dzień jak podświetlony pył.
- **Wiatr z boku** (`windYaw` 60°): wzdłuż trasy smugi zbiegały się w punkt i wyglądały jak promienie; z boku przecinają
  ekran.
- **Wiatr tylko na 2. dropie: 1:51–2:25 czasu przejazdu** (`windStart` 111 s, `windEnd` 145 s — ten sam zegar co muzyka
  i wschód; 1. drop = wschód słońca, 2. drop = wiatr). `WindSand.Window`: narasta przez `windFadeIn` (2 s), gaśnie przez
  `windFadeOut` (3 s) tak, że o 2:25 jest już cicho; **poza oknem nie ma nic** — pozostałym ziarenkom (zasłony żyją do 8 s)
  życie skracane do 0.6 s, dogasają przez krzywą przezroczystości; ślady wstęg i smug dogasają ~1 s (cząsteczka żyje,
  dopóki jej ślad nie zniknie) — po ~2 s po 2:25 nie ma nic. Systemy cząsteczek symulują się zawsze (`AlwaysSimulate`):
  domyślnie Unity wstrzymuje niewidoczne cząsteczki, które wtedy nie starzeją się (wychodziło w testach bez kamery).
  W menu czas = 0, więc wiatru nie ma. Okno puste
  (koniec ≤ początek) = wiatr zawsze (do oglądania). `windSandIntensity` (0–1) dodatkowo skaluje całość.
- **Mgła w czasie wiatru** (`DayCycleModel.FogEnd` = min(mgła wschodu, mgła wiatru)): od 1:51 gęstnieje przez
  `fogWindBuild` (4 s) do `fogWindEnd` (Default 280 m; zwykle 600 m, o wschodzie 180 m — gęstsza, ale nie aż tak),
  trzyma się do 2:25 i rozwiewa przez `fogWindClear` (6 s). Fast: 450 m (zwykle 650, wschód 300).
  Testy: `WindDropTests` (5), `WindSandEffectTests` (+3: nic przed dropem, wiatr w oknie, po końcu wszystko szybko znika).
- **Wiatr w menu: tylko rzadkie cienkie smugi** (`windMenuStreaksPerSecond` 0.9/s — 20× mniej niż pierwsza wersja menu
  z całym efektem na 20%; bez podmuchów i zasłon), wiejące **tam, gdzie wskazuje dziób statku** (`WindSand.MenuWindDirection`),
  rodzą się **wokół statku** (kamera menu patrzy z boku). Po starcie: okno przejazdu = 0 aż do dropu, smugi dogasają ~1 s.
  Słabszy wiatr na dropie (narastanie) = głównie mniej ziarenek, przezroczystość tylko pierwiastek z intensywności
  (`WindSand.Visibility`). **Nocą piasek srebrzy się** (`windSandNightLift` 0.55 — im ciemniej, tym bliżej chłodnej,
  bladej bieli), bo oświetlony piasek w nocy ginął. Testy: `WindDropTests.MenuWind_…`, `WindSandTests` (+3: nocne
  srebrzenie, dzień bez zmian, widoczność), `WindSandEffectTests.Menu_…` (tylko smugi, kilka, w kierunku dziobu, wokół
  statku, po starcie znikają).
- **Rzadsza mgła na co dzień** (Default): nadal od statku (`fogStart` 0), ale `fogEnd` 420 → **600 m** (40 m od statku ~7%
  mgły zamiast ~10%); dropy bez zmian (wschód 180 m, wiatr 280 m). Teren i przeszkody budują się do końca mgły (+ dodatek
  ze sceny), więc zasięg świata urósł o 180 m. Testy: `GameTuningTests.DefaultPreset_FogIsThin_ButThickensForBothDrops`,
  `VisualsTests.Fog_GoesBackToNormal_AfterBothDrops` (w grze: noc 600 → wschód 180 → 600 → wiatr 280 → 600, start od statku).
- Krok emisji ograniczony do 0.1 s (długa klatka po wczytaniu sceny nie wyrzuca całej porcji naraz).
- `Core/Game/WindSand`: kierunek wiatru, plamy podmuchów (`PatchSpawn`, `PatchStrength`, `PatchPoint`), prędkość wstęgi,
  miejsca smug i zasłon, `Amount(full, intensity)`, `SandColor(…, pale)`.
- Scena: obiekt `WindSand` (`WindSandEffect`, dzieci `SandGusts`, `WindStreaks`, `SandVeils`, materiał `SandDust`);
  Setup Visuals dokłada go, jeśli brakuje. Ustawienia: preset → Oprawa → „Wiatr” (zmiany na żywo).
- Testy: `WindSandTests` (12 EditMode), `WindSandEffectTests` (8 PlayMode: plamy przed statkiem, rozrzucone, wstęgi nisko
  nad piaskiem, plamy gasną i przenoszą się, wstęgi mają
  Trails + Noise, smugi w powietrzu wokół statku, zasłony duże / przezroczyste / nisko, intensywność 0 = nic, kolor
  jaśniejszy od piasku, przełączniki).

### Etap 10 — Balans i szlify
- Strojenie presetów `GameTuning` (zrobione w Etapie 4b): boost, opór, gęstość wydm i przeszkód; testy botów jako zabezpieczenie.
- Build i weryfikacja.

---

## 8. Co dzieje się z obecnym kodem

### Z etapów 0–2 (v1)
| Element | Los w v2 |
|---|---|
| `TerrainMeshBuilder`, `MeshData`, `Smooth` | **Bez zmian.** |
| `LaunchRule` | **Bez zmian** (reguła jest niezależna od kierunku). |
| `DuneProfile`, `DuneSettings` | ✅ Usunięte w Etapie 3 (zastąpione przez `DuneField`). `IHeightProfile` zostaje dla testowych profili 1D (przez `ProfileField`). |
| `TerrainSurface` | ✅ Zastąpiona przez `BankedSurface` w Etapie 3. |
| `TerrainGenerator` | ✅ Rozbudowany w Etapie 3: pole 2D, gęstsza siatka, streaming chunków. |
| `PlayerMotionModel`, `PlayerState`, `MotionSettings` | **Przebudowa** (boost, 2D, bezwładność boczna). Część testów v1 zmienia oczekiwania (np. podjazd). |
| `PlayerController`, `DevicePlayerInput`, `IPlayerInputSource` | Drobne zmiany (unoszenie, przechył). |
| `CameraFollow` | Drobne zmiany (mocniejsze podążanie w bok, dystans i FOV od prędkości). |
| `PlayerSled` (scena) + materiały | Zastąpione statkiem w Etapie 5. |

### Stary kod z laboratoriów
| Plik | Los |
|---|---|
| `Gracz.cs` | Zastąpiony przez `PlayerController` + `PlayerMotionModel` (obiekt w scenie wyłączony). |
| `RockMovement.cs`, `RockSpawner.cs` | Zastąpione przez `ObstaclePlacer` + spawner (Etap 6). |
| `ScoreManager.cs`, `TheEnd.cs` | Zastąpione przez `ScoreCalculator` + HUD (Etap 8). |
| `SManager.cs` | Zastąpiony przez `SceneLoader` (Etap 8). |
| Sceny menu/UI, animacje, sprite'y UI | Zachowane, przerobione wizualnie. |
| `Scenes/notUsed/` | Do usunięcia na końcu (lub zostają jako archiwum ćwiczeń). |
