using System;
using UnityEngine;

namespace ToTheStars.Core.Player
{
    /// <summary>
    /// Matematyka efektu teleportu: znikający „odcisk” statku w miejscu startu, smuga cząsteczek wzdłuż skoku
    /// i iskry — w miejscu startu rozlatują się na zewnątrz, w miejscu docelowym zbiegają się do środka.
    /// </summary>
    public static class TeleportFx
    {
        public readonly struct Spark
        {
            public readonly Vector3 Position;
            public readonly Vector3 Velocity;
            public Spark(Vector3 position, Vector3 velocity) { Position = position; Velocity = velocity; }
        }

        /// <summary>Przezroczystość odcisku: od <paramref name="startAlpha"/> do 0 w <paramref name="duration"/> (szybko, potem łagodnie).</summary>
        public static float AfterimageAlpha(float t, float duration, float startAlpha)
        {
            if (duration <= 0f || t >= duration) return 0f;
            float k = 1f - Math.Max(0f, t) / duration;
            return startAlpha * k * k;
        }

        /// <summary>Odcisk lekko rośnie, rozpływając się (1 → 1.15).</summary>
        public static float AfterimageScale(float t, float duration)
        {
            if (duration <= 0f) return 1f;
            float k = Math.Min(Math.Max(t / duration, 0f), 1f);
            return 1f + 0.15f * (1f - (1f - k) * (1f - k));
        }

        /// <summary>Punkty smugi co <paramref name="spacing"/> m od startu do celu (z oboma końcami).</summary>
        public static Vector3[] StreakPoints(Vector3 from, Vector3 to, float spacing)
        {
            float length = Vector3.Distance(from, to);
            if (length < 1e-4f || spacing <= 0f) return new Vector3[0];
            int count = Math.Max(2, (int)Math.Ceiling(length / spacing) + 1);
            var points = new Vector3[count];
            for (int i = 0; i < count; i++) points[i] = Vector3.Lerp(from, to, i / (float)(count - 1));
            return points;
        }

        /// <summary>
        /// Iskry wokół <paramref name="center"/>. Na zewnątrz (start): rodzą się w kuli o promieniu <paramref name="radius"/>
        /// i odlatują od środka. Do środka (cel): rodzą się na powłoce wokół celu i dolatują do środka dokładnie po
        /// <paramref name="lifetime"/> s. Kierunki spłaszczone w pionie — efekt czyta się jako poziomy błysk w bok.
        /// </summary>
        public static Spark[] Sparks(Vector3 center, int count, float radius, float lifetime, int seed, bool inward)
        {
            var rng = new System.Random(seed);
            var result = new Spark[Math.Max(0, count)];
            float life = Math.Max(1e-3f, lifetime);
            for (int i = 0; i < result.Length; i++)
            {
                var dir = RandomDirection(rng);
                if (inward)
                {
                    float r = radius * (0.6f + 0.4f * (float)rng.NextDouble());
                    var start = center + dir * r;
                    result[i] = new Spark(start, (center - start) / life);
                }
                else
                {
                    float r = radius * (0.1f + 0.5f * (float)rng.NextDouble());
                    float speed = radius * (2f + 3f * (float)rng.NextDouble()) / life * 0.5f;
                    result[i] = new Spark(center + dir * r, dir * speed);
                }
            }
            return result;
        }

        static Vector3 RandomDirection(System.Random rng)
        {
            float angle = (float)(rng.NextDouble() * Math.PI * 2.0);
            float y = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.45f; // spłaszczone w pionie
            var d = new Vector3((float)Math.Cos(angle), y, (float)Math.Sin(angle));
            return d.normalized;
        }
    }
}
