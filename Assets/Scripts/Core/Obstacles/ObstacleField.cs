using System;
using System.Collections.Generic;

namespace ToTheStars.Core.Obstacles
{
    /// <summary>
    /// Wszystkie przeszkody trasy (skały, drony, crawlery) z indeksem przestrzennym po z — szybkie wykrywanie zderzeń co krok.
    /// Indeksy: najpierw skały, potem drony, potem crawlery.
    /// </summary>
    public class ObstacleField
    {
        const float BucketSize = 20f;

        readonly IObstacle[] all;
        readonly Dictionary<int, List<int>> buckets = new Dictionary<int, List<int>>();

        public IReadOnlyList<RockSpec> Rocks { get; }
        public IReadOnlyList<DroneSpec> Drones { get; }
        public IReadOnlyList<CrawlerSpec> Crawlers { get; }

        public int Count => all.Length;
        public IObstacle this[int index] => all[index];

        public ObstacleField(IReadOnlyList<RockSpec> rocks, IReadOnlyList<DroneSpec> drones = null, IReadOnlyList<CrawlerSpec> crawlers = null)
        {
            Rocks = Copy(rocks ?? throw new ArgumentNullException(nameof(rocks)));
            Drones = Copy(drones ?? new DroneSpec[0]);
            Crawlers = Copy(crawlers ?? new CrawlerSpec[0]);

            var list = new List<IObstacle>(Rocks.Count + Drones.Count + Crawlers.Count);
            foreach (var r in Rocks) list.Add(r);
            foreach (var d in Drones) list.Add(d);
            foreach (var c in Crawlers) list.Add(c);
            all = list.ToArray();

            for (int i = 0; i < all.Length; i++)
                for (int b = Bucket(all[i].MinZ); b <= Bucket(all[i].MaxZ); b++)
                {
                    if (!buckets.TryGetValue(b, out var indices)) buckets[b] = indices = new List<int>();
                    indices.Add(i);
                }
        }

        /// <summary>Odstęp kółek, którymi próbkujemy szerokość statku [m] — dużo mniej niż najmniejszy wymiar przeszkody.</summary>
        const float WidthSampleSpacing = 0.4f;

        /// <summary>
        /// Indeks pierwszej trafionej przeszkody (−1 = brak). Szeroki statek (<see cref="ShipSweep.HalfWidth"/> &gt; promień)
        /// to poziomy pasek: sprawdzamy rząd małych kółek o promieniu głębokości rozłożonych na całą szerokość.
        /// </summary>
        public int FirstHit(in ShipSweep sweep)
        {
            float half = sweep.HalfWidth - sweep.Radius;
            if (half <= 1e-4f) return FirstHitSingle(sweep);

            int samples = Math.Max(2, (int)Math.Ceiling(2f * half / WidthSampleSpacing) + 1);
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int k = 0; k < samples; k++)
            {
                float dx = -half + 2f * half * k / (samples - 1);
                var part = new ShipSweep(sweep.X0 + dx, sweep.Z0, sweep.X1 + dx, sweep.Z1, sweep.BottomY, sweep.Height,
                    sweep.Radius, sweep.Time);
                int hit = FirstHitSingle(part);
                if (hit < 0) continue;
                float d = Math.Abs(0.5f * (all[hit].MinZ + all[hit].MaxZ) - sweep.Z0);
                if (d < bestDistance) { bestDistance = d; best = hit; }
            }
            return best;
        }

        int FirstHitSingle(in ShipSweep sweep)
        {
            float zMin = Math.Min(sweep.Z0, sweep.Z1) - sweep.Radius, zMax = Math.Max(sweep.Z0, sweep.Z1) + sweep.Radius;
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int b = Bucket(zMin); b <= Bucket(zMax); b++)
            {
                if (!buckets.TryGetValue(b, out var indices)) continue;
                foreach (int i in indices)
                {
                    if (!all[i].IsHit(sweep)) continue;
                    // najbliższa punktowi startu w z — pierwsza na drodze statku
                    float d = Math.Abs(0.5f * (all[i].MinZ + all[i].MaxZ) - sweep.Z0);
                    if (d < bestDistance) { bestDistance = d; best = i; }
                }
            }
            return best;
        }

        /// <summary>Zgodność wstecz: statek bez wysokości kadłuba, czas 0 (tylko przeszkody naziemne).</summary>
        public int FirstHit(float x0, float z0, float x1, float z1, float shipBottomY, float shipRadius) =>
            FirstHit(new ShipSweep(x0, z0, x1, z1, shipBottomY, 0.01f, shipRadius, 0f));

        static T[] Copy<T>(IReadOnlyList<T> source)
        {
            var result = new T[source.Count];
            for (int i = 0; i < result.Length; i++) result[i] = source[i];
            return result;
        }

        static int Bucket(float z) => (int)Math.Floor(z / BucketSize);
    }
}
