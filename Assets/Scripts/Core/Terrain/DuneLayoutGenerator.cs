using System;
using System.Collections.Generic;

namespace ToTheStars.Core.Terrain
{
    /// <summary>
    /// Rozmieszcza wydmy z seeda:
    /// <list type="number">
    /// <item>Grzbiety (nieomijalne) co losową przerwę — zawsze kilka na trasie.</item>
    /// <item>Wydmy pojedyncze metodą prób i odrzuceń, z gęstością zależną od odcinka (rytm toru).</item>
    /// </list>
    /// Reguły: brak wydm na starcie i przed górą, footprinty się nie nakładają,
    /// obok wydm pojedynczych zawsze zostaje przejazd ≥ minPassGap, podjazdy nie są za strome.
    /// Gęstość wydm pojedynczych jest liczona na powierzchnię, więc szerszy tor = proporcjonalnie więcej wydm.
    /// </summary>
    public class DuneLayoutGenerator
    {
        const double SquareMetersPerDensityUnit = 10000.0;
        const float BucketSize = 25f;

        readonly DuneFieldSettings s;
        readonly TrackPace pace;
        readonly Random rng;
        readonly List<DuneFeature> features = new List<DuneFeature>();
        // indeks przestrzenny po z — kandydat jest porównywany tylko z wydmami w pobliżu (długie i szerokie tory)
        readonly Dictionary<int, List<DuneFeature>> buckets = new Dictionary<int, List<DuneFeature>>();
        readonly List<DuneFeature> nearby = new List<DuneFeature>();
        readonly HashSet<DuneFeature> nearbySet = new HashSet<DuneFeature>();
        int singleCount;

        /// <summary>Gwarantowana liczba wydm pojedynczych dla ostatnio wygenerowanego układu (z wolnej powierzchni).</summary>
        public int MinimumSingleCount { get; private set; }

        /// <param name="pace">Tempo trasy: przerwy między grzbietami rosną, a gęstość wydm pojedynczych maleje z prędkością
        /// (stały czas na reakcję). Brak = odstępy w metrach jak w ustawieniach.</param>
        public DuneLayoutGenerator(DuneFieldSettings settings, int seed, TrackPace pace = null)
        {
            s = settings ?? throw new ArgumentNullException(nameof(settings));
            rng = new Random(seed);
            this.pace = pace ?? TrackPace.Constant;
        }

        public IReadOnlyList<DuneFeature> Generate()
        {
            features.Clear();
            buckets.Clear();
            singleCount = 0;
            PlaceRidges();
            PlaceSingles();
            features.Sort((a, b) => a.MinZ.CompareTo(b.MinZ));
            return features.ToArray();
        }

        void PlaceRidges()
        {
            float cursor = s.startFlatLength + Range(s.ridgeFirstOffsetMin, s.ridgeFirstOffsetMax);
            while (true)
            {
                float windward = Range(s.ridgeWindwardMin, s.ridgeWindwardMax);
                float slip = Range(s.ridgeSlipMin, s.ridgeSlipMax);
                // co najmniej 30% maks. wygięcia — grzbiety nigdy nie są proste
                float curve = Range(0.3f * s.ridgeCurveMax, s.ridgeCurveMax);
                float wavelength = Range(s.ridgeCurveWavelengthMin, s.ridgeCurveWavelengthMax);
                float variation = s.ridgeHeightVariation;
                float height = LimitHeight(DuneKind.Ridge, Range(s.ridgeHeightMin, s.ridgeHeightMax), windward, variation);
                int noiseSeed = rng.Next();

                float crest = cursor + windward + curve;
                var ridge = DuneFeature.Ridge(crest, s.RidgeHalfWidth, s.ridgeEdgeFade,
                    height, windward, slip, curve, wavelength, variation, noiseSeed);
                if (ridge.MaxZ > s.DuneZoneEnd) break;

                AddFeature(ridge);
                // wolna przerwa w czasie reakcji: na starcie jak w ustawieniach, dalej rośnie z prędkością
                cursor = ridge.MaxZ + Math.Max(s.footprintGap, Range(s.ridgeGapMin, s.ridgeGapMax) * pace.Scale(ridge.MaxZ));
            }
        }

        void PlaceSingles()
        {
            var free = FreeIntervalsBetweenRidges();
            float totalFree = TotalLength(free);
            double minimum = 0.0;

            for (float sectionStart = s.startFlatLength; sectionStart < s.DuneZoneEnd; sectionStart += s.sectionLength)
            {
                var sectionFree = Clip(free, sectionStart, sectionStart + s.sectionLength);
                float freeLength = TotalLength(sectionFree);
                if (freeLength <= 0f) continue;

                float density = Range(s.sectionDensityMin, s.sectionDensityMax);
                // tyle samo wydm na sekundę jazdy, nie na metr — przy większej prędkości rzadziej (także gwarantowane minimum,
                // liczone w każdym odcinku, żeby dokładanie brakujących nie wyrównywało gęstości na całej trasie)
                double pacedArea = Area(freeLength) / pace.Scale(sectionStart + 0.5f * s.sectionLength);
                minimum += s.singleMinPer10000m2 * pacedArea;
                int target = (int)Math.Round(Math.Max(s.singlesPer10000m2 * density, s.singleMinPer10000m2) * pacedArea);
                int placed = 0;
                for (int i = 0; i < target * s.attemptsPerSingle && placed < target; i++)
                    if (TryPlaceSingle(sectionFree, freeLength)) placed++;
            }

            // gwarantowane minimum — gdyby w odcinkach zabrakło miejsca na wydmy
            MinimumSingleCount = (int)Math.Ceiling(minimum - 1e-6);
            int missing = MinimumSingleCount - CountSingles();
            for (int i = 0; i < missing * s.attemptsPerSingle * 4 && CountSingles() < MinimumSingleCount && totalFree > 0f; i++)
                TryPlaceSingle(free, totalFree);
        }

        /// <summary>Powierzchnia pasa jazdy o danej długości, w jednostkach gęstości (10 000 m²).</summary>
        double Area(float length) => length * s.TrackWidth / SquareMetersPerDensityUnit;

        /// <summary>Wolne odcinki z między grzbietami (z odstępem), w których mogą leżeć wydmy pojedyncze.</summary>
        List<(float a, float b)> FreeIntervalsBetweenRidges()
        {
            var result = new List<(float, float)>();
            float cursor = s.startFlatLength;
            var ridges = features.FindAll(f => f.Kind == DuneKind.Ridge);
            ridges.Sort((p, q) => p.MinZ.CompareTo(q.MinZ));
            foreach (var r in ridges)
            {
                if (r.MinZ - s.footprintGap > cursor) result.Add((cursor, r.MinZ - s.footprintGap));
                cursor = Math.Max(cursor, r.MaxZ + s.footprintGap);
            }
            if (s.DuneZoneEnd > cursor) result.Add((cursor, s.DuneZoneEnd));
            return result;
        }

        static List<(float a, float b)> Clip(List<(float a, float b)> intervals, float lo, float hi)
        {
            var result = new List<(float, float)>();
            foreach (var (a, b) in intervals)
            {
                float ca = Math.Max(a, lo), cb = Math.Min(b, hi);
                if (cb > ca) result.Add((ca, cb));
            }
            return result;
        }

        static float TotalLength(List<(float a, float b)> intervals)
        {
            float sum = 0f;
            foreach (var (a, b) in intervals) sum += b - a;
            return sum;
        }

        /// <summary>Losuje punkt w wolnych odcinkach (proporcjonalnie do długości) i próbuje tam postawić wydmę.</summary>
        bool TryPlaceSingle(List<(float a, float b)> free, float freeLength)
        {
            float pick = Range(0f, freeLength);
            float anchor = free[free.Count - 1].b;
            foreach (var (a, b) in free)
            {
                if (pick <= b - a) { anchor = a + pick; break; }
                pick -= b - a;
            }

            float hw = s.trackHalfWidth;
            float halfWidth = Range(s.singleHalfWidthMin, s.singleHalfWidthMax);
            float windward = Range(s.singleWindwardMin, s.singleWindwardMax);
            float slip = Range(s.singleSlipMin, s.singleSlipMax);
            float horn = Range(0f, s.singleHornMax);
            float curve = Range(0f, s.singleCurveMax);
            float height = LimitHeight(DuneKind.Single, Range(s.singleHeightMin, s.singleHeightMax), windward, 0f);
            float centerX = Range(-hw + halfWidth, hw - halfWidth);
            int noiseSeed = rng.Next();
            // punkt kotwiczący to środek footprintu w z
            float crest = anchor + 0.5f * (windward - slip);

            var dune = DuneFeature.Single(centerX, crest, halfWidth, height, windward, slip, horn,
                curve, s.singleCurveWavelength, noiseSeed);
            if (!CanPlace(dune)) return false;
            AddFeature(dune);
            return true;
        }

        int CountSingles() => singleCount;

        void AddFeature(DuneFeature feature)
        {
            features.Add(feature);
            if (feature.Kind == DuneKind.Single) singleCount++;
            for (int b = Bucket(feature.MinZ - s.footprintGap); b <= Bucket(feature.MaxZ + s.footprintGap); b++)
            {
                if (!buckets.TryGetValue(b, out var list)) buckets[b] = list = new List<DuneFeature>();
                list.Add(feature);
            }
        }

        /// <summary>Wydmy, których footprint (z odstępem) może sięgać zakresu z kandydata — bez duplikatów.</summary>
        List<DuneFeature> Nearby(DuneFeature candidate)
        {
            nearby.Clear();
            nearbySet.Clear();
            for (int b = Bucket(candidate.MinZ - s.footprintGap); b <= Bucket(candidate.MaxZ + s.footprintGap); b++)
                if (buckets.TryGetValue(b, out var list))
                    foreach (var f in list)
                        if (nearbySet.Add(f)) nearby.Add(f);
            return nearby;
        }

        static int Bucket(float z) => (int)Math.Floor(z / BucketSize);

        bool CanPlace(DuneFeature candidate)
        {
            if (candidate.MinZ < s.startFlatLength || candidate.MaxZ > s.DuneZoneEnd) return false;

            float g = s.footprintGap;
            var neighbours = new List<DuneFeature>();
            foreach (var f in Nearby(candidate))
            {
                bool overlaps2D = candidate.MinX - g < f.MaxX && f.MinX - g < candidate.MaxX &&
                                  candidate.MinZ - g < f.MaxZ && f.MinZ - g < candidate.MaxZ;
                if (overlaps2D) return false;

                bool overlapsInZ = candidate.MinZ <= f.MaxZ && f.MinZ <= candidate.MaxZ;
                if (f.Kind == DuneKind.Single && overlapsInZ) neighbours.Add(f);
            }

            if (neighbours.Count == 0) return true;
            return LeavesPassableGap(candidate, neighbours);
        }

        /// <summary>
        /// Czy w całym zakresie z kandydata obok aktywnych wydm zostaje przejazd ≥ minPassGap?
        /// Zbiór aktywnych wydm zmienia się tylko na ich krawędziach w z, więc wystarczy sprawdzić
        /// krawędzie i punkty pomiędzy nimi — wynik jest dokładny, nie przybliżony.
        /// </summary>
        bool LeavesPassableGap(DuneFeature candidate, List<DuneFeature> neighbours)
        {
            var breakpoints = new List<float> { candidate.MinZ, candidate.MaxZ };
            foreach (var f in neighbours)
            {
                if (f.MinZ > candidate.MinZ && f.MinZ < candidate.MaxZ) breakpoints.Add(f.MinZ);
                if (f.MaxZ > candidate.MinZ && f.MaxZ < candidate.MaxZ) breakpoints.Add(f.MaxZ);
            }
            breakpoints.Sort();

            var probes = new List<float>(breakpoints);
            for (int i = 1; i < breakpoints.Count; i++) probes.Add(0.5f * (breakpoints[i - 1] + breakpoints[i]));

            var intervals = new List<(float, float)>();
            foreach (float z in probes)
            {
                intervals.Clear();
                intervals.Add((candidate.MinX, candidate.MaxX));
                foreach (var f in neighbours)
                    if (f.MinZ <= z && z <= f.MaxZ) intervals.Add((f.MinX, f.MaxX));

                if (MaxFreeGap(intervals, -s.trackHalfWidth, s.trackHalfWidth) < s.minPassGap) return false;
            }
            return true;
        }

        /// <summary>Obniża wysokość tak, by najwyższy punkt (z wahaniami) nie dał za stromego podjazdu.</summary>
        float LimitHeight(DuneKind kind, float height, float windward, float heightVariation) =>
            (float)Math.Min(height,
                s.maxWindwardSlope * windward / (DuneFeature.SlopeCoefficient(kind) * (1 + heightVariation)));

        float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);

        /// <summary>Największa wolna przerwa w [lo, hi] po odjęciu przedziałów.</summary>
        public static float MaxFreeGap(IList<(float min, float max)> intervals, float lo, float hi)
        {
            var sorted = new List<(float min, float max)>(intervals);
            sorted.Sort((a, b) => a.min.CompareTo(b.min));

            float best = 0f, cursor = lo;
            foreach (var (min, max) in sorted)
            {
                best = Math.Max(best, Math.Min(min, hi) - cursor);
                cursor = Math.Max(cursor, max);
                if (cursor >= hi) break;
            }
            return Math.Max(best, hi - cursor);
        }
    }
}
