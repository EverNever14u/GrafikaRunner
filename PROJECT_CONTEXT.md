# To The Stars — kontekst projektu i plan działania

> Status: **Etap 1 ukończony** (teren low poly z testami). Następny: **Etap 2 — Ruch gracza**.
> Bazowy projekt: `GrafikaRunner` (Unity 6000.2.14f1, URP, Test Framework 1.6.0).

---

## 1. Wizja gry

**To The Stars** — żyjemy na pustynnej planecie i chcemy z niej uciec do gwiazd.

- Styl graficzny: **low poly** (płaskie cieniowanie, ograniczona paleta: piaski, pomarańcze, fiolety nieba).
- Rozgrywka: gracz **ślizga się po wydmach i podskakuje** na ich grzbietach, nabierając prędkości.
- Cel: dotrzeć do **wielkiej góry (rampy) na końcu trasy** i wybić się z niej z prędkością
  wystarczającą do **opuszczenia atmosfery**.
- Przeszkody: na start **zwykłe skały** do omijania (później: inne typy przeszkód).

### Główna pętla rozgrywki
1. Start na pustyni → gracz rusza w przód.
2. Na zjazdach z wydm „dociska” (przyspiesza), na podjazdach „puszcza” i wybija się z grzbietu.
3. Omija skały (ruch na boki / skok). **Uderzenie w skałę = koniec gry.**
4. Dojeżdża do wielkiej góry:
   - prędkość ≥ **prędkość ucieczki** → sekwencja startu w kosmos → **wygrana** (`GameWon`),
   - prędkość za mała → **przegrana** (`EndGame`).

### Zasady ruchu
- **Tylko do przodu** — gracz nigdy nie cofa się w osi Z (prędkość postępowa ma dolny próg > 0).
- **Ograniczony ruch prawo/lewo** — pozycja X zawężona do pasa trasy (`[-halfWidth, +halfWidth]`).

---

## 2. Ocena pomysłu

**Czy da się to zrobić? Tak.** Mechanika „ślizgu po pagórkach z budowaniem pędu” to sprawdzony,
prosty do zrozumienia gatunek, a ucieczka z planety daje mu czytelny, własny cel i klimat.
Zakres jest realny dla projektu zaliczeniowego, o ile trzymamy się kilku zasad opisanych niżej.

**Mocne strony**
- Jedna, czytelna mechanika (pęd) + jasny cel (prędkość na szczycie góry).
- Low poly jest tani w produkcji — geometrię można generować proceduralnie, bez modelowania.
- Logika ruchu jest w dużej mierze **matematyką**, więc świetnie nadaje się do testów jednostkowych.

---

## 3. Potencjalne problemy i jak je rozwiązać

| # | Problem | Ryzyko | Proponowane rozwiązanie |
|---|---|---|---|
| 1 | **Fizyka Rigidbody na MeshColliderze wydm** — drgania, „podbijanie” na krawędziach trójkątów low poly, gubienie kontaktu, zależność od FPS | Wysokie | Własny model ruchu oparty o **analityczną funkcję wysokości terenu `h(z)`** (nie o kolizje z siatką). Rigidbody tylko kinematyczny / do triggerów przeszkód. |
| 2a | **Cofanie się na stromym podjeździe** — przy małej prędkości grawitacja zatrzymałaby/cofnęła gracza | Średnie | Dolny próg prędkości postępowej `minForwardSpeed` w `PlayerMotionModel` (testowany). |
| 2 | **Odrywanie się od grzbietu wydmy** (kiedy „wylatujemy”?) | Średnie | Warunek fizyczny: gracz odrywa się, gdy wymagana siła dośrodkowa `v²·κ` przekracza `g·cosθ` (κ — krzywizna terenu). Czysta funkcja → testowalna. |
| 3 | **Balans przy losowej trasie** — prędkość ucieczki za łatwa/za trudna zależnie od seeda | Średnie | Parametry w `ScriptableObject` (`GameTuning`). Generator ogranicza amplitudy wydm, by każdy seed był przejezdny; testy na wielu seedach sprawdzają, że dobra gra osiąga próg, a gra bez docisku — nie. |
| 4 | **TDD w Unity** — MonoBehaviour trudno testować jednostkowo | Średnie | Wzorzec **Humble Object**: cała logika w czystych klasach C#, MonoBehaviour tylko przekazuje wejście i ustawia `transform`. |
| 5 | **Assembly definitions** — testy nie widzą kodu z `Assembly-CSharp` | Pewne | Utworzyć `ToTheStars.Core.asmdef`, `ToTheStars.Runtime.asmdef` i asmdefy testów (EditMode/PlayMode). |
| 6 | **Płaskie cieniowanie low poly** | Niskie | Siatka bez współdzielonych wierzchołków (osobne normalne na trójkąt) albo shader z normalnymi z `ddx/ddy`. |
| 7 | **Długa trasa = duża siatka** | Niskie | Generowanie terenu w **chunkach** (np. co 50 m), recykling chunków za graczem. |
| 8 | **Kolejność scen wpisana na sztywno** (`LoadScene(4)`) | Średnie | Przejścia po nazwach scen / enum + jedna klasa `SceneLoader`. |
| 9 | **Dwa systemy wejścia** (stary `Input` + zainstalowany Input System) | Niskie | Zdecydować na jeden — rekomendacja: **Input System** (asset `InputSystem_Actions` już jest). Wejście opakowane interfejsem `IPlayerInput`, by dało się je mockować w testach. |
| 10 | **Losowość** przeszkód utrudnia testy | Niskie | `System.Random` z ziarnem (seed) wstrzykiwany do generatorów → deterministyczne testy. |
| 11 | **Frame-rate dependence** | Średnie | Symulacja ruchu w `FixedUpdate` ze stałym `dt`; model przyjmuje `dt` jako parametr. |

---

## 4. Podjęte decyzje

| Temat | Decyzja |
|---|---|
| Kamera | **3D zza pleców gracza**; trasa w osi Z, omijanie skał ruchem w osi X. |
| Kierunek ruchu | **Tylko do przodu**, bez cofania; prawo/lewo w ograniczonym pasie. |
| Uderzenie w skałę | **Koniec gry** (`EndGame`). |
| Dodatkowy warunek porażki | **Brak** (na razie). Przegrana = skała albo za mała prędkość na szczycie góry. |
| Trasa | **Losowa** przy każdej grze (seed losowany na starcie; w testach seed stały). |
| Sterowanie | Przytrzymanie (Spacja/LPM) = docisk w dół; A/D = prawo/lewo. Input System. |

---

## 5. Architektura

```
Assets/
  Scripts/
    Core/                 (ToTheStars.Core.asmdef — czysty C#, testowany jednostkowo)
      Terrain/
        DuneProfile.cs          h(z), h'(z), h''(z) — suma sinusoid + seed + góra końcowa
        TerrainMeshBuilder.cs   generuje wierzchołki/trójkąty low poly dla chunka
      Player/
        PlayerState.cs          pozycja, prędkość, czy w powietrzu
        PlayerMotionModel.cs    Step(state, input, dt) → nowy state
        LaunchRule.cs           warunek oderwania od grzbietu
      Obstacles/
        ObstaclePlacer.cs       rozmieszczenie skał (seed, min. odstępy, na powierzchni h(z))
        ObstacleHitRule.cs      czy gracz trafił w skałę (→ koniec gry)
      Game/
        EscapeEvaluator.cs      czy prędkość na szczycie ≥ prędkość ucieczki
        GameStateMachine.cs     Menu → Playing → Launching → Won / Lost
        ScoreCalculator.cs      wynik (dystans, max prędkość, bonus za skoki)
      Config/
        GameTuning.cs           parametry (ScriptableObject lub POCO)
    Runtime/              (ToTheStars.Runtime.asmdef — cienkie MonoBehaviour)
      PlayerController.cs, TerrainChunkView.cs, ObstacleSpawner.cs,
      CameraFollow.cs, LaunchSequence.cs, HudView.cs (TextMeshPro zamiast OnGUI),
      SceneLoader.cs, InputSystemPlayerInput.cs
  Tests/
    EditMode/             (ToTheStars.Tests.EditMode.asmdef — testy jednostkowe Core)
    PlayMode/             (ToTheStars.Tests.PlayMode.asmdef — testy integracyjne scen)
```

### Model ruchu (szkic)
- Gracz porusza się wzdłuż Z (tylko do przodu, `v ≥ minForwardSpeed`); wysokość na ziemi = `h(z)`, kąt `θ = atan(h'(z))`.
- Ruch w X: `x += input.Horizontal · lateralSpeed · dt`, przycięty do `[-halfWidth, +halfWidth]`.
- Na ziemi: `a = -g·sinθ·(docisk ? k_dive : 1) - tarcie·v`.
- W powietrzu: rzut ukośny, `g·(docisk ? k_dive : 1)`; lądowanie, gdy `y ≤ h(z)`.
  Lądowanie „zgodne ze zboczem” zachowuje pęd, „pod złym kątem” go traci.
- Oderwanie: `LaunchRule` (patrz ryzyko #2).
- Ucieczka: na szczycie góry `v ≥ v_escape` → `Launching`.

---

## 6. Podejście TDD

- Cykl **Red → Green → Refactor** dla każdej klasy z `Core/`.
- Testy **EditMode** (NUnit, Unity Test Framework) — szybkie, bez sceny, uruchamiane z Test Runnera lub przez MCP (`run_tests`).
- Testy **PlayMode** tylko dla integracji: ładowanie scen, kolizja gracza ze skałą, przejście do `GameWon`.
- Konwencja nazw: `Metoda_Warunek_OczekiwanyWynik`, np. `Step_OnDownhillSlope_IncreasesSpeed`.
- Zależności (wejście, losowość, czas) wstrzykiwane przez interfejsy/parametry.

### Przykładowe testy (pierwsza tura)
- `DuneProfile`: `Height_IsDeterministic_ForSameSeed`, `Height_AtEnd_ReachesMountainPeak`, `Slope_MatchesNumericalDerivative`.
- `PlayerMotionModel`: `Step_OnDownhill_IncreasesSpeed`, `Step_WithDive_AcceleratesMoreThanWithout`, `Step_OnUphill_DecreasesSpeed`, `Step_InAir_FollowsParabola`, `Step_IsIndependentOfStepSubdivision` (w granicy tolerancji), `Step_OnSteepUphill_NeverGoesBelowMinForwardSpeed`, `Step_LateralInput_ClampedToTrackWidth`.
- `LaunchRule`: `ShouldLaunch_FastOverCrest_True`, `ShouldLaunch_SlowOverCrest_False`.
- `EscapeEvaluator`: `CanEscape_SpeedAboveThreshold_True`, `CanEscape_SpeedBelow_False`.
- `ObstaclePlacer`: `Place_RespectsMinimumSpacing`, `Place_SameSeed_SameLayout`, `Place_NoObstaclesOnFinalMountain`.
- `ObstacleHitRule`: `IsHit_Overlapping_True`, `IsHit_PassingBeside_False`, `IsHit_JumpingOver_False`.
- `GameStateMachine`: niedozwolone przejścia rzucają wyjątek / są ignorowane.
- `TerrainMeshBuilder`: liczba wierzchołków/trójkątów, brak współdzielonych wierzchołków (flat shading), wysokości zgodne z `h(z)`.

---

## 7. Plan implementacji (etapy)

### Etap 0 — Przygotowanie ✅
- [x] Zacommitowany stan wyjściowy (`chore: add unity-mcp package`).
- [x] Nazwa produktu: „To The Stars” (Player Settings).
- [x] Asmdefy: `ToTheStars.Core` (`Scripts/Core`), `ToTheStars.Runtime` (`Scripts/Runtime`),
      `ToTheStars.Tests.EditMode` (`Tests/EditMode`), `ToTheStars.Tests.PlayMode` (`Tests/PlayMode`).
- [x] Testy smoke: `GameInfoTests` (EditMode) i `PlayModeSmokeTests` (PlayMode) — przeszły cykl Red → Green.
- [x] Decyzje z sekcji 4.
- Stare skrypty (`Gracz.cs`, `RockSpawner.cs` itd.) zostają w `Assembly-CSharp` do czasu zastąpienia.

### Etap 1 — Teren (TDD) ✅
- [x] `IHeightProfile` + `DuneProfile`: `h(z) = E(z)·D(z) + M(z)` — płaski start (30 m), wydmy z sumy sinusoid
      (seed), obwiednia smootherstep (C2), góra `P·t³` kończąca się rampą (nachylenie ≈ 1.2 na szczycie).
      Amplitudy normalizowane tak, by |nachylenie| wydm ≤ `maxDuneSlope` dla **każdego** seeda.
- [x] `TerrainSurface`: w pasie jazdy (|x| ≤ 12 m) dokładnie profil trasy; poza nim skarpy + value noise (tylko wizualne).
- [x] `TerrainMeshBuilder` → `MeshData`: flat shading (osobne wierzchołki na trójkąt), naprzemienne przekątne.
- [x] `Runtime/Terrain/TerrainGenerator` (MonoBehaviour): losowy seed na starcie, chunki po 50 m, materiał `Materials/Sand.mat`.
- [x] Scena `Game`: dodany obiekt `Terrain`; stare obiekty (Plane, Player, Rock, RockSpawnerManager, ScoreManager) **wyłączone**.
- Testy: 26 EditMode (`Tests/EditMode/Terrain/*`) + 3 PlayMode (`TerrainGeneratorTests`).
- Odstępstwo od planu: wszystkie chunki (~22) generowane od razu na starcie zamiast recyklingu — przy ~100k wierzchołków to wystarcza; recykling wróci tylko, jeśli pojawi się problem z wydajnością.
- Do zrobienia w Etapie 6: widoczna krawędź świata po bokach (poszerzyć teren / mgła).

### Etap 2 — Ruch gracza (TDD)
- `PlayerState`, `PlayerMotionModel`, `LaunchRule`.
- `IPlayerInput` + implementacja na Input System.
- `PlayerController` (Humble Object) + `CameraFollow`.
- ✅ Kamień milowy: da się jeździć i skakać po wydmach.

### Etap 3 — Przeszkody (TDD)
- `ObstaclePlacer`, `ObstacleHitRule` → uderzenie = `EndGame`.
- Skały stoją na terenie (gracz się porusza, nie skały — zastępuje obecne `RockMovement`/`RockSpawner`).
- Wykorzystanie istniejących prefabów `Rock`, `Rock2`, `TallRock` (z nowym materiałem low poly).

### Etap 4 — Góra końcowa i ucieczka (TDD)
- `EscapeEvaluator`, `GameStateMachine`.
- `LaunchSequence`: kamera, przejście nieba w kosmos, gwiazdy → scena `GameWon`.
- Nieudany start → `EndGame`.
- ✅ Kamień milowy: pełna grywalna pętla start → meta.

### Etap 5 — Przepływ gry i UI
- Reużycie scen `Menu`, `Instruction`, `ExitConfirm`, `EndGame`, `GameWon` (nowe teksty i klimat).
- `SceneLoader` po nazwach scen.
- HUD (TextMeshPro): prędkość, pasek „prędkość ucieczki”, dystans do góry.
- `ScoreCalculator` + zapis najlepszego wyniku.

### Etap 6 — Oprawa low poly
- Paleta kolorów, gradient nieba (dzień → zmierzch → kosmos), mgła, postprocessing URP.
- Model gracza (prosty low poly — np. pojazd/deska), cząsteczki piasku.
- Dźwięk: wiatr, lądowanie, start.

### Etap 7 — Balans i szlify
- Strojenie `GameTuning`, testy PlayMode całego przepływu.
- Kolejne typy przeszkód (opcjonalnie).
- Build i weryfikacja.

---

## 8. Co dzieje się z obecnym kodem

| Plik | Los |
|---|---|
| `Gracz.cs` | Zastąpiony przez `PlayerController` + `PlayerMotionModel`. |
| `RockMovement.cs`, `RockSpawner.cs` | Zastąpione przez statyczne skały z `ObstaclePlacer` + `ObstacleSpawner`. |
| `ScoreManager.cs`, `TheEnd.cs` | Zastąpione przez `ScoreCalculator` + `HudView` (TMP zamiast `OnGUI`). |
| `SManager.cs` | Zastąpiony przez `SceneLoader` (nazwy scen zamiast indeksów). |
| Sceny menu/UI, animacje, sprite'y UI | Zachowane, przerobione wizualnie. |
| `Scenes/notUsed/` | Do usunięcia na końcu (lub zostają jako archiwum ćwiczeń). |
