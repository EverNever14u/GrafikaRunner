using System;
using System.Collections.Generic;

namespace ToTheStars.Core.Obstacles
{
    /// <summary>Zbiór skał z indeksem przestrzennym po z — szybkie wykrywanie zderzeń co krok fizyki.</summary>
    public class ObstacleField
    {
        const float BucketSize = 20f;

        readonly RockSpec[] rocks;
        readonly Dictionary<int, List<int>> buckets = new Dictionary<int, List<int>>();
        readonly float maxRadius;

        public int Count => rocks.Length;
        public RockSpec this[int index] => rocks[index];
        public IReadOnlyList<RockSpec> Rocks => rocks;

        public ObstacleField(IReadOnlyList<RockSpec> rocks)
        {
            if (rocks == null) throw new ArgumentNullException(nameof(rocks));
            this.rocks = new RockSpec[rocks.Count];
            for (int i = 0; i < rocks.Count; i++)
            {
                this.rocks[i] = rocks[i];
                maxRadius = Math.Max(maxRadius, rocks[i].Radius);
                int first = Bucket(rocks[i].Z - rocks[i].Radius), last = Bucket(rocks[i].Z + rocks[i].Radius);
                for (int b = first; b <= last; b++)
                {
                    if (!buckets.TryGetValue(b, out var list)) buckets[b] = list = new List<int>();
                    list.Add(i);
                }
            }
        }

        /// <summary>Indeks pierwszej skały trafionej na odcinku ruchu (−1 = brak).</summary>
        public int FirstHit(float x0, float z0, float x1, float z1, float shipBottomY, float shipRadius)
        {
            float zMin = Math.Min(z0, z1) - shipRadius, zMax = Math.Max(z0, z1) + shipRadius;
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int b = Bucket(zMin); b <= Bucket(zMax); b++)
            {
                if (!buckets.TryGetValue(b, out var list)) continue;
                foreach (int i in list)
                {
                    if (!ObstacleHitRule.IsHit(x0, z0, x1, z1, shipBottomY, shipRadius, rocks[i])) continue;
                    // najbliższa punktowi startu — pierwsza na drodze statku
                    float dx = rocks[i].X - x0, dz = rocks[i].Z - z0;
                    float d = dx * dx + dz * dz;
                    if (d < bestDistance) { bestDistance = d; best = i; }
                }
            }
            return best;
        }

        static int Bucket(float z) => (int)Math.Floor(z / BucketSize);
    }
}
