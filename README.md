# To The Stars

Zręcznościowy runner sci-fi w stylu low poly. Gracz steruje ścigaczem unoszącym się nad piaskiem pustynnej planety,
omija przeszkody na proceduralnie generowanej trasie i na jej końcu wystrzeliwuje się z wielkiej góry w gwiazdy.
Każda gra to nowa, losowa trasa. Jedyny sposób na przegraną to zderzenie z przeszkodą.

Ten dokument opisuje **techniczną stronę gry**: z czego jest zbudowana, jak działają jej systemy i dlaczego zostały
zrobione właśnie tak.

---

## Spis treści

1. [Technologie](#1-technologie)
2. [Architektura kodu](#2-architektura-kodu)
3. [Generowanie terenu](#3-generowanie-terenu)
4. [Model ruchu statku (własna fizyka)](#4-model-ruchu-statku-własna-fizyka)
5. [Teleport, nurkowanie i hologramy](#5-teleport-nurkowanie-i-hologramy)
6. [Przeszkody i poziom trudności](#6-przeszkody-i-poziom-trudności)
7. [Kolizje](#7-kolizje)
8. [Kamera](#8-kamera)
9. [Cykl dnia: słońce, księżyc, niebo](#9-cykl-dnia-słońce-księżyc-niebo)
10. [Mgła](#10-mgła)
11. [Cienie, postprocessing i anty-aliasing](#11-cienie-postprocessing-i-anty-aliasing)
12. [Modele 3D — generowane kodem](#12-modele-3d--generowane-kodem)
13. [Efekty cząsteczkowe](#13-efekty-cząsteczkowe)
14. [Finał: start w gwiazdy i napisy](#14-finał-start-w-gwiazdy-i-napisy)
15. [Muzyka zsynchronizowana z grą](#15-muzyka-zsynchronizowana-z-grą)
16. [Interfejs użytkownika](#16-interfejs-użytkownika)
17. [Przebieg gry, wyniki i zapis](#17-przebieg-gry-wyniki-i-zapis)
18. [Strojenie gry — GameTuning](#18-strojenie-gry--gametuning)
19. [Wydajność](#19-wydajność)
20. [Testy (TDD)](#20-testy-tdd)
21. [Narzędzia edytora](#21-narzędzia-edytora)
22. [Sterowanie](#22-sterowanie)

---

## 1. Technologie

| Obszar | Technologia |
|---|---|
| Silnik | **Unity 6** (6000.2.14f1) |
| Język | **C#** |
| Renderowanie | **Universal Render Pipeline (URP) 17.2** — własne shadery HLSL, postprocessing URP, MSAA |
| Wejście | **Input System 1.16** (klawiatura, mysz i pad) |
| Interfejs | **uGUI** + **TextMeshPro**, krój **Manrope** (Google Fonts, licencja OFL) |
| Testy | **Unity Test Framework 1.6** (NUnit) — testy EditMode i PlayMode |
| Dźwięk | Unity Audio (`AudioSource`), utwory importowane jako *Streaming* |
| Modele | Generowane **proceduralnie w kodzie**, zapisywane jako siatki, prefaby i pliki `.obj` (do Blendera) |

Gra **nie używa** wbudowanej fizyki Unity (Rigidbody, Collider) ani gotowego terenu Unity (Terrain).
Teren, ruch i kolizje są policzone własnym, deterministycznym kodem. Powody opisują rozdziały 3, 4 i 7.

---

## 2. Architektura kodu

Kod dzieli się na trzy zestawy (assembly definitions):

```
Assets/Scripts/
  Core/      ToTheStars.Core     — czysta logika w C#: teren, ruch, przeszkody, cykl dnia, wyniki…
  Runtime/   ToTheStars.Runtime  — cienkie komponenty MonoBehaviour łączące logikę ze sceną
Assets/Editor/ ToTheStars.Editor — narzędzia edytora (wypiekanie modeli, tworzenie UI, konfiguracja oprawy)
Assets/Tests/  EditMode, PlayMode
```

**Wzorzec Humble Object.** Wszystko, co da się policzyć, jest w `Core`: wysokość terenu, krok fizyki, położenie słońca,
kolor mgły, rozmieszczenie przeszkód. Te klasy nie wiedzą nic o scenie, więc testuje się je szybko i bez uruchamiania gry.
Komponenty z `Runtime` tylko pobierają dane wejściowe, wywołują logikę i ustawiają transformacje, materiały oraz teksty.
Przykłady par logika ↔ komponent: `PlayerMotionModel` ↔ `PlayerController`, `CameraRigModel` ↔ `CameraFollow`,
`DayCycleModel` ↔ `DayCycleDirector`, `ScreenFadeModel` ↔ `ScreenFader`.

**Determinizm.** Trasa powstaje z jednego ziarna (seed). To samo ziarno daje zawsze ten sam teren i te same przeszkody.
Ruchome przeszkody są funkcją czasu symulacji, a nie stanu klatki. Dzięki temu testy są powtarzalne, a podgląd teleportu
może dokładnie przewidzieć przyszłość.

---

## 3. Generowanie terenu

Pliki: `Core/Terrain/*`, `Runtime/Terrain/TerrainGenerator.cs`

### 3.1 Teren jako funkcja `h(x, z)`

Teren to matematyczna funkcja wysokości `h(x, z)`, a nie siatka ani mapa wysokości. Funkcja zwraca też
**analityczny gradient** (∂h/∂x, ∂h/∂z), czyli dokładne nachylenie w każdym punkcie. Z tej samej funkcji korzystają:

- fizyka statku (wysokość i nachylenie pod statkiem),
- budowa siatki do wyświetlenia,
- generator przeszkód (np. „skała tylko na łagodnym terenie”, przewidywanie skoków).

Dzięki temu to, co widać, i to, co liczy fizyka, zawsze się zgadza.

```
h(x, z) = szum fraktalny            — drobne i średnie nierówności piasku
        + Σ wydmy                   — pojedyncze wydmy i grzbiety
        + góra końcowa M(z)         — rampa do startu w gwiazdy
```

### 3.2 Wydmy

`DuneFeature` opisuje jedną wydmę. Są dwa rodzaje:

- **Grzbiet** (*ridge*) — przecina cały tor, więc nie da się go ominąć. Jego wysokość zmienia się wzdłuż grzbietu
  (±35%), a linia grzbietu jest wygięta szumem, więc nigdy nie jest prosta.
- **Wydma pojedyncza** (*single*) — zaokrąglony pagórek z rogami półksiężyca i nieregularnym konturem.
  Można ją objechać albo z niej wyskoczyć.

Obie są **asymetryczne**, jak prawdziwe wydmy: od strony wiatru mają długi, łagodny podjazd, a od zawietrznej stromy
uskok. Taka wydma sama działa jak skocznia: statek wjeżdża po łagodnym stoku i wylatuje ze stromej krawędzi.

Każda wydma ma **zwarty nośnik** (poza swoim prostokątem wynosi 0) i gładkie brzegi (funkcje smoothstep), więc gradient
jest ciągły. Przy wydmie zapisany jest też współczynnik nachylenia, dzięki któremu generator pilnuje,
żeby żaden podjazd nie był za stromy.

### 3.3 Rozmieszczenie wydm

`DuneLayoutGenerator` (z ziarna):

1. Rozstawia grzbiety co losową przerwę. Przerwa jest liczona **w sekundach jazdy, a nie w metrach** (patrz
   `TrackPace` w 6.4), więc przy większej prędkości grzbiety stoją dalej od siebie.
2. W wolnych miejscach między grzbietami losuje wydmy pojedyncze. Gęstość jest liczona **na 10 000 m²**, więc po
   poszerzeniu toru wydm przybywa proporcjonalnie.
3. Pilnuje reguł: płaski start, brak wydm tuż przed górą, wydmy na siebie nie nachodzą, podjazdy nie są za strome,
   a obok każdej wydmy pojedynczej zostaje przejazd o szerokości co najmniej `minPassGap`. Przejazd jest sprawdzany
   dokładnie, a nie próbkowany.

Kandydaci są porównywani tylko z sąsiadami dzięki indeksowi przestrzennemu, więc nawet długą trasę generuje się
w milisekundach.

### 3.4 Szum fraktalny

`ValueNoise` i `FractalNoise2D` to własny szum wartości z **analitycznym gradientem**. Wersja fraktalna (fBm) ma
4 oktawy o amplitudzie ok. 1,6 m, od fal ~50 m do zmarszczek ~5 m. Szum jest wygaszany na starcie i przed górą.

### 3.5 Pole terenu i skarpy

- `DuneField` sumuje składniki i trzyma **indeks przestrzenny** wydm w kubełkach po osi z. Zapytanie o wysokość liczy
  więc tylko wydmy, które mogą sięgać danego miejsca, a nie wszystkie z trasy.
- `BankedSurface` otacza tor skarpami po bokach (pas jazdy ma ±36 m). Dalej, za skarpą, dokłada **duże dalekie wydmy**
  (szum typu *ridged*, ok. 25 m wysokości), żeby świat nie kończył się wąskim pasem, tylko ciągnął się po horyzont.

### 3.6 Siatka i streaming

- `TerrainMeshBuilder` buduje siatkę z funkcji `h(x, z)`. Każdy trójkąt ma własne wierzchołki, co daje
  **płaskie cieniowanie** (*flat shading*), czyli wygląd low poly.
- `TerrainGenerator` dzieli świat na **chunki 50 × 50 m** z oczkiem siatki 2 m i buduje tylko te wokół gracza: przed nim
  do granicy mgły, trochę za nim i na boki. Na klatkę powstają najwyżej 2 chunki, zaczynając od najbliższych, więc nie ma
  przycięć. Chunki za graczem znikają.
- **Dalekie chunki** (100 × 100 m, oczko 10 m, czyli ~25× mniej wierzchołków) pokazują wydmy po bokach aż do horyzontu.
  Nie mają kolizji. Ich wewnętrzna krawędź jest lekko obniżona („spódniczka”), żeby na styku siatek o różnej gęstości
  nie było szpar.
- Zasięg budowania terenu wynika z **zasięgu mgły**: dalej i tak nic nie widać.

### 3.7 Góra końcowa

Na ostatnich 300 m trasy teren unosi się do 80 m według profilu `t³`, czyli rampy coraz bardziej stromej.
Daje to kąt wybicia ok. 39°. Za szczytem góra opada z powrotem do poziomu pustyni.

---

## 4. Model ruchu statku (własna fizyka)

Pliki: `Core/Player/PlayerMotionModel.cs`, `PlayerState.cs`, `LaunchRule.cs`, `IBoostModel.cs`, `ProgressiveSpeed`

### Dlaczego nie Rigidbody?

Fizyka Unity na `MeshColliderze` szybkiego obiektu przy nierównym terenie powoduje drgania, „tunelowanie” i zależność
od liczby klatek na sekundę. Własny model na analitycznej funkcji terenu jest stabilny, deterministyczny i w pełni testowalny.

### Jak to działa

- **Stały krok.** Symulacja działa w podkrokach po **5 ms**, niezależnie od FPS. `PlayerController` wywołuje ją w `FixedUpdate`,
  a model 3D jest **interpolowany** między krokami, więc ruch na ekranie jest płynny.
- **Prędkość do przodu** dąży do prędkości docelowej, która rośnie z postępem trasy (30 → 75 m/s, strategia
  `ProgressiveSpeed`). Opór liniowy i kwadratowy daje naturalną prędkość graniczną. Podjazd lekko spowalnia, a zjazd
  lekko przyspiesza. Statek nigdy nie zatrzymuje się całkowicie ani nie cofa.
- **Strategia przyspieszenia** (`IBoostModel`) jest wymienna. Dostępne są: prędkość rosnąca z postępem (domyślna),
  boost na podjazdach i realistyczna grawitacja. Model ruchu nie wie, której używa.
- **Ruch boczny** ma bezwładność: przyspieszenie, wygaszanie i limit prędkości. Rośnie on z prędkością do przodu, żeby unik
  był skuteczny do końca trasy. W powietrzu sterowanie jest słabsze, a boczne nachylenie terenu lekko spycha statek.
- **Oderwanie od ziemi** (`LaunchRule`): żeby jechać po terenie, prędkość pionowa musi się zmienić zgodnie ze zboczem.
  Jeśli wymagane przyspieszenie w dół jest większe niż grawitacja, ziemia „ucieka” spod statku i zaczyna się lot.
  Ta jedna reguła obsługuje zarówno grzbiety wydm, jak i koniec rampy.
- **Lot** jest liczony dokładnym wzorem rzutu (`y += vy·dt − ½·g·dt²`). Półjawna metoda Eulera „spadała” w pierwszym
  podkroku dwa razy za szybko, co wykrył test.
- **Lądowanie**: prędkość jest rzutowana na płaszczyznę styczną do terenu. Normalną wyznacza gradient.
- **Unoszenie** (hover) i bujanie są czysto wizualne (`ShipPose`). Fizyka liczy kontakt z powierzchnią, a model
  przechyla się na zakrętach i lekko pochyla według kierunku lotu.

---

## 5. Teleport, nurkowanie i hologramy

Pliki: `PlayerMotionModel.ApplyEvents`, `Core/Player/DashPredictor.cs`, `DashPreviewRule.cs`, `Runtime/Ship/DashHologram.cs`, `TeleportEffect.cs`

- **Teleport** (Shift + A/D): natychmiastowe przeniesienie o 6,6 m w bok, z ładowaniem trwającym 3 s. Przeszkody
  po drodze nie mają znaczenia, liczy się tylko miejsce docelowe. Teleport zatrzymuje się na krawędzi toru.
- **Zdarzenia jednorazowe** (teleport, nurkowanie) są zbierane w `Update` i buforowane do najbliższego kroku fizyki
  (`InputEventLatch`), więc żadne kliknięcie się nie gubi ani nie dubluje.
- **Nurkowanie** (Spacja w powietrzu): zwiększona grawitacja aż do lądowania. Służy do unikania dronów.
- **Hologramy podglądu**: przy trzymanym Shift po obu stronach statku widać półprzezroczyste kopie modelu
  w miejscach, gdzie statek znajdzie się po teleporcie. Pozycje liczy `DashPredictor`, który
  **symuluje teleport tym samym modelem ruchu co gra**, więc podgląd zawsze zgadza się z rzeczywistością. Turkus oznacza,
  że droga jest wolna. Czerwień oznacza, że teleport się ładuje albo w celu jest przeszkoda (sprawdzane 0,15 s lotu
  do przodu, także dla ruchomych przeszkód).
- Shader hologramu (`Shaders/Hologram.shader`) jest przezroczysty, ma **poświatę na krawędziach** (efekt Fresnela)
  i **ZTest Always**, więc czerwony hologram widać nawet wewnątrz skały.
- **Efekt teleportu**: iskry rozlatują się w miejscu startu i zbiegają się do statku w miejscu docelowym (opis
  w rozdziale 13).

---

## 6. Przeszkody i poziom trudności

Pliki: `Core/Obstacles/*`, `Runtime/Obstacles/ObstacleSpawner.cs`

### 6.1 Rodzaje przeszkód

| Przeszkoda | Działanie | Odpowiedź gracza |
|---|---|---|
| **Skały** | Eliptyczne (szersze niż dłuższe), tylko na łagodnym terenie | Skręt lub teleport |
| **Ściany skalne** | Rząd skał z **dwiema przerwami**, po jednej w każdej połowie toru | Trafić w przerwę |
| **Drony** | Wiszą nad trasą. Pod dronem na linie wisi długi blok, tworząc kolumnę nie do przeskoczenia | Nurkowanie pod blok albo unik w bok |
| **Crawlery** | Unoszące się skorupy patrolujące tor w lewo i w prawo | Wyczucie czasu |

### 6.2 Sekcje tematyczne

`SectionPlanner` dzieli trasę na sekcje po 250–450 m: spokojna, pole skał, strefa dronów, kanion crawlerów, mieszana.
Prawdopodobieństwo typów zmienia się z postępem (dalej jest więcej sekcji mieszanych), a ten sam typ nie powtarza się
dwa razy pod rząd. Każda sekcja wymaga więc innego ruchu.

### 6.3 Gwarancja uczciwości

Generator (`ObstacleLayoutGenerator`, `RockPlacer`) pilnuje, żeby trasa zawsze była przejezdna:

- obok przeszkód naziemnych zawsze zostaje przejazd co najmniej 8 m (statek ma 2,2 m szerokości), sprawdzany dokładnie;
- crawlery mają minimalne odstępy, więc w każdej chwili istnieje przejazd;
- ściana nie stoi tuż za grzbietem, za którym byłaby niewidoczna do ostatniej chwili;
- pod każdym dronem zostaje miejsce na nurkowanie;
- przez pierwsze ok. 6 s jazdy nie ma żadnych przeszkód.

### 6.4 Drony „na torze lotu”

`JumpPredictor` przewiduje skok statku z każdej wydmy, korzystając z tej samej reguły oderwania co gra i rzutu ukośnego.
Dron jest stawiany w środkowej części przewidzianego lotu dla **dwóch prędkości** (80% i 100% prędkości docelowej).
Dzięki temu trafia w tor lotu i wolniejszego, i szybszego statku, a skok przestaje być „bezpiecznym” sposobem na przeszkody.

### 6.5 Tempo w sekundach, nie w metrach

`TrackPace` zna prędkość docelową w każdym miejscu trasy. Odstępy między przeszkodami i wydmami są mnożone przez
skalę prędkości, a gęstości przez nią dzielone. Dzięki temu gracz ma tyle samo czasu na reakcję na początku i na końcu,
a o trudności decyduje świadomie zaprojektowana rampa, a nie przypadek.

### 6.6 Rampa trudności

Gęstość skał, dronów i crawlerów rośnie z postępem według krzywej `postęp^1.2`. Gra jest trudna od początku, a końcówka
ma co najmniej dwa razy więcej przeszkód na sekundę niż początek. Pilnuje tego test.

### 6.7 Streaming i pule obiektów

Wszystkie przeszkody istnieją jako **dane** przez całą trasę, ale jako **obiekty w scenie** tylko w oknie wokół gracza.
Obiekty wracają do puli i są używane ponownie, więc z kilkuset skał na trasie w scenie jest ich naraz kilka. Ruch dronów
i crawlerów wynika z czasu symulacji. Drony mają cień na piasku i migające światła ostrzegawcze, crawlery też migają.

---

## 7. Kolizje

Pliki: `Core/Obstacles/ObstacleField.cs`, `ObstacleHitRule.cs`, `ShipSweep`

- Kolizja jest sprawdzana dla **odcinka ruchu** statku z ostatniego kroku (*swept collision*), a nie dla punktu.
  Przy 75 m/s statek przelatuje kilkadziesiąt centymetrów na krok, a sprawdzanie odcinka wyklucza „przeskoczenie”
  przeszkody między klatkami.
- Strefa zderzenia statku to **szeroki, płytki i niski pasek** (półszerokość 1,1 m, głębokość 0,15 m, wysokość 0,2 m).
  Otarcia nosem czy spodem są wybaczane, co daje zręcznościowe, przewidywalne zderzenia.
- Skały to elipsy, drony to pionowe kolumny (blok, lina i dron), a crawlery to walce poruszające się w czasie.
  Przeskok nad przeszkodą nie jest zderzeniem.
- `ObstacleField` trzyma indeks przeszkód po osi z, więc w każdym kroku sprawdza tylko najbliższe.
- **Modele są zawsze trochę większe niż strefy zderzenia**. Gracz nigdy nie rozbija się o „powietrze”,
  a pilnuje tego test.

---

## 8. Kamera

Pliki: `Core/CameraRig/CameraRigModel.cs`, `MenuCameraShot.cs`, `Runtime/CameraRig/CameraFollow.cs`

- Kamera podąża za statkiem na **krytycznie tłumionej sprężynie**: najszybszym ruchu bez przeskoku i bez drgań.
  Prędkość kamery jest ciągła, więc nie szarpie po puszczeniu skrętu.
- Dystans, wysokość i **pole widzenia (FOV) rosną z prędkością**, co podkreśla wrażenie pędu.
- Kamera nigdy nie wchodzi pod teren.
- Na ekranie startowym kamera stoi nisko przy piasku, z boku statku. Po starcie płynnie (smootherstep, 1,8 s)
  przelatuje za statek.
- W finale kamera jeszcze chwilę leci za statkiem, a potem zatrzymuje się i patrzy, jak odlatuje.

---

## 9. Cykl dnia: słońce, księżyc, niebo

Pliki: `Core/Game/DayCycleModel.cs`, `Runtime/Game/DayCycleDirector.cs`, `Shaders/Sky.shader`

Gra zaczyna się **w nocy**, a w trakcie jazdy **wschodzi słońce**.

- `DayCycleModel` to czysta funkcja **czasu jazdy**. Zwraca kąt, kolor i jasność słońca, światło księżyca, światło
  otoczenia, kolory nieba, zasięg mgły i widoczność gwiazd. Przejścia są łagodne (smootherstep), a kolory przechodzą
  przez noc, wschód, złotą godzinę i dzień.
- **Wschód trafia w drop muzyki.** Model liczy wstecz moment rozpoczęcia wschodu (odwrotność smootherstepu), tak żeby
  środek tarczy słońca stanął na horyzoncie dokładnie w zadanej sekundzie (`sunHorizonTime`, ok. 50 s). Ta sekunda
  pokrywa się z dropem w utworze.
- Słońce wschodzi **przed statkiem**, więc długie cienie wydm biegną w stronę kamery.
- **Księżyc** to drugie światło kierunkowe. W nocy wydobywa rzeźbę wydm, a o wschodzie gaśnie.
- **Niebo** rysuje własny shader `ToTheStars/Sky`:
  - gradient od zenitu do horyzontu (granat w nocy, fiolet z brzoskwiniowym horyzontem o wschodzie, blady turkus w dzień);
  - **duża tarcza słońca w HDR**, więc łapie bloom, z miękką poświatą; tarcza jest przycięta do horyzontu,
    więc słońce nie świeci „spod ziemi”;
  - poniżej horyzontu jednolity kolor mgły, więc pod światem nie ma pustki.
- **Gwiazdy** to kopuła z trójkątów na sferze (`StarFieldBuilder`), tylko nad horyzontem. Używają shadera
  `ToTheStars/Unfogged`, bo leżą dalej niż koniec mgły, a mają być widoczne.
- Wartości są zmieniane na **kopii** materiału nieba i zasobu URP, a po wyjściu z trybu Play przywracane,
  więc testowanie gry nie zmienia projektu.

---

## 10. Mgła

Pliki: `Core/Game/FogModel.cs`, `DayCycleModel.FogEnd`, `DayCycleDirector`

- Gra używa **liniowej mgły Unity**, a jej **kolor jest równy kolorowi horyzontu nieba** w każdej chwili. Obiekty w oddali
  nie „wyskakują” na tle nieba, tylko się z nim stapiają.
- Mgła ukrywa krawędź świata. **Zasięg budowania terenu i przeszkód wynika z zasięgu mgły** (`FogModel.StreamingDistance`):
  świat istnieje dokładnie tak daleko, jak sięga wzrok, plus opcjonalny dodatek ustawiany w Inspectorze.
- Mgła **gęstnieje przed wschodem słońca** (z ok. 420 m do ok. 180 m) i rozwiewa się, gdy słońce wychodzi, co daje
  efekt porannej mgły.
- W buildzie: *Graphics → Fog Modes = Custom* z wariantem liniowym. Przy ustawieniu „Automatic” Unity wycinał warianty
  shaderów z mgłą, bo w samej scenie mgła była wyłączona. Pilnuje tego test.
- Przetestowana była też mgła ekranowa (pełnoekranowy przebieg z bufora głębi, kolor zależny od kierunku i słońca),
  ale dawała artefakty, więc zostało prostsze rozwiązanie liniowe.

---

## 11. Cienie, postprocessing i anty-aliasing

- **Cienie** (`ShadowModel`): zasięg cieni jest równy zasięgowi mgły (do 300 m), z 4 kaskadami liczonymi w metrach.
  Pierwsza, najostrzejsza kaskada obejmuje 40 m wokół statku. Mapa cieni na PC ma rozdzielczość 4096. Długie cienie
  o wschodzie się nie urywają.
- **Postprocessing URP** (Volume `PostProcess`): tonemapping **ACES**, **Bloom** z progiem 0,8 (łapie słońce, dysze silników,
  iskry i smugi, a nie jasny piasek), korekcja kolorów w **HDR**, delikatny **split toning** (chłodne cienie, ciepłe światła)
  i winieta.
- **Anty-aliasing MSAA** (4× na PC). W stylu low poly obraz to głównie krawędzie geometrii, które MSAA wygładza bez rozmywania.
  FXAA i SMAA mydliłyby tekst, a TAA zostawiałoby smugi za przeszkodami przy szybkim ruchu.

---

## 12. Modele 3D — generowane kodem

Pliki: `Core/Ship/ShipMeshBuilder.cs`, `Core/Obstacles/RockMeshBuilder.cs`, `EnemyMeshBuilder.cs`, `LowPolyBuilder.cs`

- Wszystkie modele są **budowane w kodzie** z prostych brył (graniastosłupy, ostrosłupy, ścięte stożki), z płaskim
  cieniowaniem i podziałem na części materiałowe (submesh). Przykłady:
  - **statek**: klinowy kadłub, skrzydła ze statecznikami, kabina, dwa sześciokątne silniki; model jest symetryczny,
    bo ściany są definiowane dla jednej połowy i odbijane;
  - **skały**: podzielony ośmiościan z wybrzuszeniami, losowo „ociosany” płaszczyznami;
  - **drony**: monolit na linie;
  - **crawlery**: sześciokątna skorupa ze świecącą szczeliną.
- Dzięki temu kształty da się **testować**, np. sprawdzić, czy model zakrywa swoją strefę zderzenia albo czy skrzydło
  przy przechyle nie wchodzi w piasek.
- **Wypiekacze** w edytorze (Tools → To The Stars → Bake …) zapisują model jako zwykły zasób: siatkę `*Mesh.asset`,
  prefab z materiałami i plik `.obj` do edycji w Blenderze. Gra używa tych prefabów, a ponowne wypiekanie zachowuje
  identyfikatory, więc odwołania w scenie zostają.
- **Jedna paleta** (`ModelPalette`): statek jest jasny (kość słoniowa, turkusowe dysze), przeciwnicy ciemni (grafit
  z czerwonym światłem zagrożenia, drony turkusowe z żółtymi pasami), a skały mają kolor piaskowca.
- Emisja dysz zależy od prędkości i jest ustawiana przez `MaterialPropertyBlock`, bez tworzenia kopii materiałów.

---

## 13. Efekty cząsteczkowe

Pliki: `Runtime/Ship/ShipEffects.cs`, `TeleportEffect.cs`, `Core/Game/DustModel.cs`, `Core/Player/TeleportFx.cs`

- **Pył spod statku**: liczba cząsteczek rośnie z prędkością i zanika z wysokością lotu. Kolor pyłu to
  **kolor piasku oświetlony tak jak teren** (`DustModel`), czyli otoczenie plus każde światło kierunkowe × N·L,
  liczone w przestrzeni liniowej. Dzięki temu pył jest ciemny w nocy i ciepły o wschodzie, zamiast świecić stałym kolorem.
- **Smugi silników** (`TrailRenderer`) mają kolor w HDR, więc dostają poświatę od bloomu. Przy teleporcie są czyszczone,
  bo inaczej rysowałyby linię przez pół ekranu.
- **Efekt teleportu**: w chwili teleportu (zdarzenie `PlayerController.Teleported`) jeden system cząsteczek emituje iskry
  ręcznie (`ParticleSystem.Emit` z pozycją i prędkością każdej iskry):
  - w miejscu startu iskry **rozlatują się na zewnątrz** (kierunki spłaszczone w pionie, więc efekt czyta się jako błysk w bok);
  - w miejscu docelowym iskry pojawiają się na powłoce wokół statku i **zbiegają się do środka**, dolatując dokładnie
    w chwili zgaśnięcia; prędkość każdej iskry = (środek − start) / czas życia.
  - Opcjonalnie (przełączniki w Inspectorze) można włączyć smugę cząsteczek wzdłuż skoku i znikający „odcisk” statku
    w shaderze hologramu.

---

## 14. Finał: start w gwiazdy i napisy

Pliki: `Core/Game/LaunchSequence.cs`, `GameStateMachine.cs`, `CreditsRoll.cs`, `Runtime/Game/FinaleDirector.cs`

- Na szczycie góry symulacja jest **zamrażana**, a statkiem steruje `LaunchSequence`, czysta funkcja czasu: lot
  po prostej pod kątem wybicia z jednostajnym przyspieszeniem. Model płynnie obraca się w kierunek lotu, bez skoku kąta.
- Niebo przechodzi w kosmos (ekspozycja nieba w dół, gwiazdy w górę), mgła się rozsuwa.
- **Napisy końcowe** (`CreditsRoll`) przewijają się ze stałą prędkością, a podziękowanie zatrzymuje się na środku ekranu.
  Czas ucieczki pojawia się na końcu, a po chwili podpowiedź „Naciśnij dowolny klawisz”.

---

## 15. Muzyka zsynchronizowana z grą

Pliki: `Core/Game/MusicModel.cs`, `Runtime/Game/MusicDirector.cs`

- W menu gra utwór menu w pętli. W trakcie jazdy grają dwa utwory po kolei, a po nich jest cisza.
- **Czas utworu jest trzymany równo z czasem jazdy** (resynchronizacja przy odchyłce ponad 0,15 s), więc drop w muzyce
  zawsze trafia we wschód słońca (rozdział 9).
- W finale muzyka gra swobodnie, bo czas jazdy stoi. Po zderzeniu muzyka jest płynnie wyciszana.
- Utwory są importowane jako *Streaming*, więc nie są rozpakowywane do pamięci.

---

## 16. Interfejs użytkownika

Pliki: `Runtime/Game/StartMenu.cs`, `GameHud.cs`, `CreditsRoller.cs`, `Ui.cs`, `UiHover.cs`, `UiSwitch.cs`, `ScreenFader.cs`

- **Całe UI to obiekty w scenie** (Canvas `UI` z panelami `Hud`, `StartMenu`, `Credits` i `ScreenFade`), edytowane
  w edytorze. Skrypty trzymają tylko referencje i wpisują wartości (czasy, paski, stany przycisków).
  Gra nigdy nie buduje ani nie nadpisuje UI w trakcie działania. Domyślny układ tworzy narzędzie *Create Game UI*,
  które dokłada tylko brakujące elementy i niczego nie kasuje.
- **Styl minimalistyczny**: bez paneli i ramek, sam tekst (Manrope Light i Medium, wersaliki z szerokim odstępem liter)
  i cienkie linie. Jeden kolor akcentu to turkus dysz statku. Przyciski mają płynne podświetlenie i rosnącą linię
  (`UiHover`). Opcje mają własny przełącznik (`UiSwitch`) i suwak głośności w formie cienkiej linii.
- **HUD**: pasek postępu trasy, pasek ładowania teleportu, informacja o nieśmiertelności.
- **Płynne przejście po rozbiciu** (`ScreenFadeModel` + `ScreenFader`): przez 1 s widać wypadek, potem ekran płynnie
  ściemnia się do czerni. Za czernią wczytuje się nowa scena, a ekran startowy rozjaśnia się z czerni. Krok czasu jest
  ograniczony, więc długa pierwsza klatka po wczytaniu (generowanie terenu) nie przeskakuje animacji.

---

## 17. Przebieg gry, wyniki i zapis

- **Automat stanów** (`GameStateMachine`): Menu → Jazda → Start w gwiazdy → Napisy → Koniec, albo Jazda → Rozbicie.
  W finale nic nie może rozbić statku.
- **Wyniki** (`ScoreKeeper`): przy ucieczce liczy się czas przejazdu, przy rozbiciu procent przejechanej trasy.
  Dopóki gracz ani razu nie uciekł, rekordem jest najdalszy procent. Pierwsza ucieczka zamienia go na czas.
- Przejazd z włączoną nieśmiertelnością (kod testowy K) **nie liczy się do rekordu**.
- **Zapis** przez interfejs `IKeyValueStore`: w grze to `PlayerPrefs`, w testach słownik w pamięci. Zapisywane są wyniki
  i opcje (głośność muzyki, tryb nieśmiertelności).

---

## 18. Strojenie gry — GameTuning

Pliki: `Runtime/Config/GameTuning.cs`, `Assets/Settings/Tuning/Default.asset`, `Fast.asset`

- Wszystkie parametry gry są w jednym **ScriptableObject** (preset), w sekcjach: tor i wydmy, skarpy, przeszkody,
  sekcje i przeciwnicy, ruch, prędkość, kamera, wygląd statku, oprawa (niebo, mgła, cienie, pył), finał i debug.
- Aktywny preset wybiera obiekt `GameConfig` w scenie. **Zmiany działają na żywo**: kamera od razu, ruch przez przebudowę
  modelu bez restartu jazdy, a teren regeneruje się z tym samym ziarnem, ale tylko wtedy, gdy zmieniły się jego
  ustawienia (porównanie migawki JSON).
- Każda sekcja ma **walidację** z czytelnymi komunikatami (np. „tor za wąski na najszerszą wydmę + przejazd”).
- Długość gry to jedna liczba (`trackLength`). Strefa wydm, przeszkód i położenie góry wynikają z niej.

---

## 19. Wydajność

- **Streaming** terenu i przeszkód: istnieje tylko to, co widać (do granicy mgły).
- **Pule obiektów** dla przeszkód zamiast tworzenia i niszczenia.
- **Budżet budowy**: najwyżej 2 chunki terenu na klatkę, od najbliższych.
- **Indeksy przestrzenne** w generatorach i w polu przeszkód.
- **Dalekie wydmy** w niskiej rozdzielczości i bez kolizji.
- Pamięć podręczna przewidywań skoków przy rozstawianiu dronów, dzięki czemu generowanie przeszkód zajmuje ~0,1 s.
- `MaterialPropertyBlock` zamiast kopii materiałów, utwory w trybie *Streaming*.

---

## 20. Testy (TDD)

Projekt powstawał w podejściu **TDD (test-driven development)**: każda funkcja i każda zmiana zachowania zaczynała się
od testu, który najpierw nie przechodził.

- **EditMode** (~440 testów) sprawdza logikę z `Core`, m.in.:
  - teren: gradient zgodny z pochodną numeryczną, limity nachyleń, przejezdność na wielu ziarnach, skalowanie toru ×10,
    budżet czasu generowania;
  - fizykę: oderwanie, lot, lądowanie, prędkość graniczną, teleport;
  - przeszkody: zawsze istnieje przejazd, drony na torze lotu, końcówka ≥ 2× trudniejsza;
  - cykl dnia: kolor mgły równy horyzontowi, wschód na dropie;
  - presety: poprawność, spokojny start, trudność;
  - ustawienia projektu: MSAA, warianty mgły w buildzie, rozdzielczość cieni.
- **PlayMode** (~100 testów) sprawdza zachowanie w działającej grze: streaming, kolizje w scenie, hologramy, efekt teleportu,
  menu i opcje, finał i napisy, muzykę, przejście do menu po rozbiciu.
- Testy są szybkie i powtarzalne dzięki determinizmowi (stałe ziarno) i podmienianym zależnościom: wejście, magazyn
  wyników, przeładowanie sceny, wyjście z gry.

Uruchamianie: *Window → General → Test Runner*, zakładki EditMode i PlayMode.

---

## 21. Narzędzia edytora

Menu **Tools → To The Stars**:

| Narzędzie | Co robi |
|---|---|
| **Bake Ship Model** / **Bake Rock Models** / **Bake Enemy Models** | Zapisuje modele generowane kodem jako siatki, prefaby i pliki `.obj` |
| **Create Game UI** | Tworzy brakujące elementy interfejsu w scenie i podpina je (niczego nie nadpisuje) |
| **Create UI Fonts** | Tworzy zasoby TextMeshPro dla kroju Manrope (z polskimi znakami) |
| **Bake UI Sprites** | Generuje gładkie grafiki przełącznika w opcjach |
| **Setup Visuals** | Konfiguruje oprawę: materiały, niebo, efekty statku, postprocessing |
| **Apply Menu Look** / **Apply Model Palette** | Nakłada paletę kolorów na istniejące UI i modele |

---

## 22. Sterowanie

| Klawisz | Akcja |
|---|---|
| A / D, ← / → | Skręt |
| Shift + A / D | Teleport w bok |
| Shift (trzymany) | Podgląd teleportu (hologramy) |
| Spacja / LPM | Nurkowanie w locie |
| Enter | Start |
| K | Nieśmiertelność (kod testowy; można go wyłączyć w opcjach i w presecie) |

Pad: lewa gałka — skręt, LB / RB — teleport, lewy spust — podgląd, A — nurkowanie.
