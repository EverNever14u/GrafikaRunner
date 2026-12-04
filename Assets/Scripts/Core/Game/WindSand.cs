using System;
using UnityEngine;

namespace ToTheStars.Core.Game
{
    /// <summary>
    /// Piasek niesiony wiatrem (w stylu Journey): wstęgi podrywane podmuchami z losowych plam na pustyni,
    /// smugi wiatru w powietrzu i zasłony piasku przy ziemi.
    /// </summary>
    public static class WindSand
    {
        /// <summary>Kierunek wiatru w poziomie z kąta: 0° = wzdłuż trasy (+z), 90° = w prawo (+x).</summary>
        public static Vector3 WindDirection(float yawDegrees)
        {
            float a = yawDegrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
        }

        /// <summary>Środek plamy podmuchu (x, z): losowe miejsce na pustyni przed statkiem.</summary>
        public static Vector2 PatchSpawn(Vector3 ship, float range, float halfWidth, System.Random rng)
        {
            float z = ship.z + 20f + (range - 20f) * (float)rng.NextDouble();
            float x = ship.x + halfWidth * (float)(rng.NextDouble() * 2.0 - 1.0);
            return new Vector2(x, z);
        }

        /// <summary>Siła plamy w czasie: płynnie narasta i gaśnie (sin² — 0 na początku i końcu, 1 w połowie).</summary>
        public static float PatchStrength(float age, float lifetime)
        {
            if (lifetime <= 0f || age <= 0f || age >= lifetime) return 0f;
            float s = Mathf.Sin(Mathf.PI * age / lifetime);
            return s * s;
        }

        /// <summary>Losowy punkt w plamie (koło o promieniu <paramref name="radius"/>).</summary>
        public static Vector2 PatchPoint(Vector2 center, float radius, System.Random rng)
        {
            float angle = (float)(rng.NextDouble() * Math.PI * 2.0);
            float r = radius * (float)Math.Sqrt(rng.NextDouble());
            return center + new Vector2(r * (float)Math.Cos(angle), r * (float)Math.Sin(angle));
        }

        /// <summary>Prędkość wstęgi podrywanej z piasku: z wiatrem (±30%, lekki rozrzut w bok) i trochę w górę — cienka smuga.</summary>
        public static Vector3 PlumeVelocity(Vector3 wind, float speed, System.Random rng)
        {
            float s = speed * (0.7f + 0.6f * (float)rng.NextDouble());
            var side = new Vector3(wind.z, 0f, -wind.x) * (s * 0.15f * (float)(rng.NextDouble() * 2.0 - 1.0));
            float up = s * (0.08f + 0.22f * (float)rng.NextDouble());
            return wind * s + side + Vector3.up * up;
        }

        /// <summary>Wysokość strużki przy ziemi: tuż nad piaskiem.</summary>
        public static float HugGround(float ground, float offset) => ground + offset;

        /// <summary>
        /// Smuga wiatru: (x, wysokość nad piaskiem, z) przed statkiem — przelatuje obok kamery. Wysokość z rozkładu
        /// gęstszego przy ziemi (sześcian losowej — ~2/3 smug poniżej 4 m), z kilkoma smugami wyżej.
        /// </summary>
        public static Vector3 StreakSpawn(Vector3 ship, float range, float halfWidth, float heightMin, float heightMax, System.Random rng)
        {
            float u = (float)rng.NextDouble();
            float height = heightMin + (heightMax - heightMin) * u * u * u;
            float z = ship.z + 5f + (range - 5f) * (float)rng.NextDouble();
            float x = ship.x + halfWidth * (float)(rng.NextDouble() * 2.0 - 1.0);
            return new Vector3(x, height, z);
        }

        /// <summary>Zasłona piasku (x, z): dalej przed statkiem, na szerokim obszarze — kłęby przetaczają się po wydmach.</summary>
        public static Vector2 VeilSpawn(Vector3 ship, float range, float halfWidth, System.Random rng)
        {
            float z = ship.z + 15f + (range - 15f) * (float)rng.NextDouble();
            float x = ship.x + halfWidth * (float)(rng.NextDouble() * 2.0 - 1.0);
            return new Vector2(x, z);
        }

        /// <summary>
        /// Siła wiatru w czasie przejazdu: 0 poza oknem [<paramref name="start"/>, <paramref name="end"/>), na początku narasta
        /// przez <paramref name="fadeIn"/> s, przed końcem gaśnie przez <paramref name="fadeOut"/> s (smoothstep). Okno puste
        /// (end ≤ start) = wiatr zawsze (np. do oglądania efektu).
        /// </summary>
        public static float Window(float t, float start, float end, float fadeIn, float fadeOut)
        {
            if (end <= start) return 1f;
            if (t < start || t >= end) return 0f;
            float rise = fadeIn > 0f ? Mathf.SmoothStep(0f, 1f, (t - start) / fadeIn) : 1f;
            float fall = fadeOut > 0f ? Mathf.SmoothStep(0f, 1f, (end - t) / fadeOut) : 1f;
            return Mathf.Min(rise, fall);
        }

        /// <summary>Wiatr w menu wieje tam, gdzie wskazuje dziób statku (w poziomie); dziób pionowo → wzdłuż trasy.</summary>
        public static Vector3 MenuWindDirection(Vector3 shipForward)
        {
            var flat = new Vector3(shipForward.x, 0f, shipForward.z);
            return flat.sqrMagnitude > 1e-6f ? flat.normalized : Vector3.forward;
        }

        /// <summary>Ilość efektu przy danej intensywności wiatru (0 = nic, 1 = pełna; pokrętło pod „drop” w muzyce).</summary>
        public static float Amount(float full, float intensity) => full * Mathf.Clamp01(intensity);

        /// <summary>Kolor piasku w powietrzu: oświetlony piasek, ale jaśniejszy — w tym samym kolorze co teren byłby niewidoczny.</summary>
        public static Color SandColor(Color litSand, float brightness, float alpha) => SandColor(litSand, brightness, alpha, 0f);

        /// <summary>
        /// Jak wyżej, ale z „bladością” 0–1: kolor zmierza do ciepłej bieli (× jasność oświetlenia), zamiast przesycać się
        /// na żółto — niesiony piasek w słońcu wygląda jak podświetlony, blady pył. Nocą zostaje ciemny (biel też jest oświetlona).
        /// </summary>
        public static Color SandColor(Color litSand, float brightness, float alpha, float pale) =>
            SandColor(litSand, brightness, alpha, pale, 0f);

        /// <summary>
        /// Jak wyżej, plus „światło księżyca” (<paramref name="nightLift"/> 0–1): im ciemniej, tym bardziej kolor zmierza do
        /// chłodnej, bladej bieli — nocą niesiony piasek srebrzy się na tle ciemnej pustyni (w dzień bez zmian).
        /// </summary>
        public static Color SandColor(Color litSand, float brightness, float alpha, float pale, float nightLift)
        {
            Color c = litSand * brightness + new Color(0.04f, 0.04f, 0.04f, 0f);
            float light = Mathf.Max(litSand.r, Mathf.Max(litSand.g, litSand.b)) * brightness; // jasność oświetlenia
            var warmWhite = new Color(1f, 0.95f, 0.86f) * Mathf.Min(1f, light);
            c = Color.Lerp(c, warmWhite, Mathf.Clamp01(pale));
            float darkness = 1f - Mathf.Clamp01(light);
            c = Color.Lerp(c, new Color(0.62f, 0.7f, 0.86f), Mathf.Clamp01(nightLift) * darkness);
            return new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), alpha);
        }

        /// <summary>
        /// Przezroczystość przy danej intensywności: słabszy wiatr to głównie mniej ziarenek (<see cref="Amount"/>), a każde
        /// widoczne tylko trochę słabiej (pierwiastek) — przy 0.2 ok. 45% krycia zamiast niewidocznych 20%.
        /// </summary>
        public static float Visibility(float intensity) => Mathf.Sqrt(Mathf.Clamp01(intensity));
    }
}
