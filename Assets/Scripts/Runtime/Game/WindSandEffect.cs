using System;
using System.Collections.Generic;
using ToTheStars.Core.Game;
using ToTheStars.Runtime.Config;
using ToTheStars.Runtime.Player;
using ToTheStars.Runtime.Ship;
using ToTheStars.Runtime.Terrain;
using UnityEngine;
using UnityEngine.Rendering;

namespace ToTheStars.Runtime.Game
{
    /// <summary>
    /// Piasek niesiony wiatrem (w stylu Journey), trzy warstwy:
    /// <list type="bullet">
    /// <item><b>podmuchy</b> (SandGusts) — w losowych plamach przed statkiem wiatr podrywa piasek: plama narasta, kilka sekund
    /// wyrzuca ziarenka ciągnące długie, zwężające się wstęgi (moduł Trails), wyginane turbulencją (moduł Noise), i gaśnie;</item>
    /// <item><b>smugi wiatru</b> (WindStreaks) — długie cienkie linie przelatujące obok statku na różnych wysokościach;</item>
    /// <item><b>zasłony piasku</b> (SandVeils) — duże miękkie, prawie przezroczyste kłęby sunące tuż nad pustynią.</item>
    /// </list>
    /// Kolor = oświetlony piasek (z pyłu statku), rozjaśniony; całość skaluje <see cref="VisualSettings.windSandIntensity"/>.
    /// Ustawienia: preset → Oprawa → „Wiatr”. Systemy cząsteczek to zwykłe obiekty w scenie (dzieci obiektu WindSand),
    /// tworzone przez <see cref="BuildDefault"/> (Setup Visuals). Matematyka: <see cref="WindSand"/>.
    /// </summary>
    public class WindSandEffect : MonoBehaviour
    {
        [SerializeField] ParticleSystem sandGusts;
        [SerializeField] ParticleSystem windStreaks;
        [SerializeField] ParticleSystem sandVeils;
        [SerializeField] TerrainGenerator terrain;
        [SerializeField] PlayerController player;
        [Tooltip("Kolor piasku, gdy nie ma pyłu statku (ShipEffects) do odczytu oświetlonego koloru.")]
        [SerializeField] Color fallbackSand = new Color(0.81f, 0.55f, 0.26f);

        const float VeilLift = 0.25f; // środek kłębu nad ziemią = rozmiar × ten współczynnik
        const float StreakMinClearance = 0.3f;
        const float LeftoverFade = 0.6f;

        /// <summary>Plama, z której podmuch podrywa piasek: środek (x, z), promień, wiek i czas życia.</summary>
        public struct GustPatch
        {
            public Vector2 Center;
            public float Radius, Age, Lifetime, Budget;
        }

        [NonSerialized] readonly VisualSettings fallback = new VisualSettings();
        readonly List<GustPatch> patches = new List<GustPatch>();
        readonly System.Random rng = new System.Random(1234);
        ParticleSystem.Particle[] buffer = new ParticleSystem.Particle[0];
        TuningBinding tuning;
        ShipEffects shipEffects;
        bool patchesStarted;
        bool spawnAround;
        float streakBudget, veilBudget;

        public VisualSettings Settings => tuning?.Current != null ? tuning.Current.Visuals : fallback;
        public ParticleSystem SandGusts => sandGusts;
        public ParticleSystem WindStreaks => windStreaks;
        public ParticleSystem SandVeils => sandVeils;
        public IReadOnlyList<GustPatch> Patches => patches;
        /// <summary>Czas przejazdu do podglądu / testów zamiast czasu statku.</summary>
        public float? TimeOverride { get; set; }
        /// <summary>Bieżąca siła okna wiatru (0 = poza oknem, 1 = pełna). W menu 0 — tam są tylko rzadkie smugi.</summary>
        public float CurrentWindow { get; private set; }
        /// <summary>Ekran startowy (statek czeka): tylko rzadkie cienkie smugi w kierunku dziobu.</summary>
        public bool InMenu { get; private set; }
        /// <summary>Kolor piasku w powietrzu (rozjaśniony oświetlony piasek, bez przezroczystości warstwy).</summary>
        public Color CurrentColor { get; private set; }
        /// <summary>Oświetlony piasek, z którego liczony jest kolor.</summary>
        public Color LitSand { get; private set; }

        void Awake() => tuning = new TuningBinding(() => { });
        void OnDestroy() => tuning?.Dispose();

        public void Bind(TerrainGenerator generator, PlayerController ship)
        {
            terrain = generator;
            player = ship;
        }

        void LateUpdate()
        {
            if (terrain == null) terrain = FindFirstObjectByType<TerrainGenerator>();
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (terrain == null || terrain.Field == null || player == null || !player.IsReady) return;
            if (shipEffects == null) shipEffects = player.GetComponent<ShipEffects>();

            var s = Settings;
            // ekran startowy: tylko rzadkie cienkie smugi w kierunku dziobu; w trakcie przejazdu pełny wiatr w oknie czasu (2. drop)
            float runTime = TimeOverride ?? player.SimulationTime;
            InMenu = TimeOverride == null && player.IsHeld;
            spawnAround = InMenu; // w menu kamera patrzy na statek z boku — smugi wokół statku, nie daleko przed nim
            CurrentWindow = InMenu ? 0f : WindSand.Window(runTime, s.windStart, s.windEnd, s.windFadeIn, s.windFadeOut);
            float intensity = Mathf.Clamp01(s.windSandIntensity) * CurrentWindow;
            if (!InMenu && CurrentWindow <= 0f) DissolveLeftovers();
            LitSand = shipEffects != null ? shipEffects.CurrentDustColor : fallbackSand;
            CurrentColor = WindSand.SandColor(LitSand, s.windSandBrightness, 1f, s.windSandPale, s.windSandNightLift);
            var wind = InMenu ? WindSand.MenuWindDirection(player.transform.forward) : WindSand.WindDirection(s.windYaw);
            var ship = new Vector3(player.State.X, player.State.Y, player.State.Z);
            float dt = Mathf.Min(Time.deltaTime, 0.1f); // długa klatka (wczytanie sceny) nie wyrzuca całej porcji naraz

            ApplyTurbulence(s);
            if (sandGusts != null) EmitGusts(s, intensity, wind, ship, dt);
            if (windStreaks != null)
            {
                if (InMenu) EmitStreaks(s, s.windStreaksEnabled ? s.windMenuStreaksPerSecond : 0f, 1f, wind, ship, dt);
                else EmitStreaks(s, s.windStreaksEnabled ? WindSand.Amount(s.windStreaksPerSecond, intensity) : 0f,
                    WindSand.Visibility(intensity), wind, ship, dt);
                KeepStreaksAboveTheSand();
            }
            if (sandVeils != null)
            {
                EmitVeils(s, intensity, wind, ship, dt);
                KeepVeilsOverTheSand();
            }
        }

        void ApplyTurbulence(VisualSettings s)
        {
            foreach (var ps in new[] { sandGusts, windStreaks, sandVeils })
            {
                if (ps == null) continue;
                var noise = ps.noise;
                // smugi lecą szybko — żeby falowały jak podmuchy, potrzebują mocniejszej turbulencji niż wolne wstęgi
                noise.strength = s.windTurbulence * (ps == sandVeils ? 0.5f : ps == windStreaks ? 2.5f : 1f);
            }
        }

        static int Take(ref float budget, float perSecond, float dt)
        {
            budget += perSecond * dt;
            int count = (int)budget;
            budget -= count;
            return count;
        }

        Color Tint(float alpha) => new Color(CurrentColor.r, CurrentColor.g, CurrentColor.b, alpha);

        /// <summary>Punkt, od którego liczymy „przed statkiem”: w menu cofnięty o pół zasięgu — warstwa rodzi się wokół statku.</summary>
        Vector3 Origin(Vector3 ship, float range) => spawnAround ? ship - Vector3.forward * (range * 0.5f) : ship;

        /// <summary>
        /// Po końcu okna wiatru nie ma zostać nic: ziarenkom, które jeszcze żyją (zasłony nawet 8 s), skracamy życie do
        /// <see cref="LeftoverFade"/> — dogasają przez krzywą przezroczystości zamiast znikać skokiem.
        /// </summary>
        void DissolveLeftovers()
        {
            foreach (var ps in new[] { sandGusts, windStreaks, sandVeils })
            {
                if (ps == null || ps.particleCount == 0) continue;
                int max = ps.main.maxParticles;
                if (buffer.Length < max) buffer = new ParticleSystem.Particle[max];
                int n = ps.GetParticles(buffer);
                bool changed = false;
                for (int i = 0; i < n; i++)
                {
                    if (buffer[i].remainingLifetime <= LeftoverFade) continue;
                    buffer[i].remainingLifetime = LeftoverFade;
                    changed = true;
                }
                if (changed) ps.SetParticles(buffer, n);
            }
        }

        // ---------- podmuchy: wstęgi z losowych plam ----------

        void EmitGusts(VisualSettings s, float intensity, Vector3 wind, Vector3 ship, float dt)
        {
            if (!s.sandGustsEnabled || intensity <= 0f)
            {
                patches.Clear();
                patchesStarted = false;
                return;
            }
            UpdatePatches(s, ship, dt);

            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            var trails = sandGusts.trails;
            trails.widthOverTrail = new ParticleSystem.MinMaxCurve(s.gustRibbonWidth, WidthTaper());
            for (int k = 0; k < patches.Count; k++)
            {
                var patch = patches[k];
                float strength = WindSand.PatchStrength(patch.Age, patch.Lifetime);
                int count = Take(ref patch.Budget, WindSand.Amount(s.gustRibbonsPerSecond * strength, intensity), dt);
                for (int i = 0; i < count; i++)
                {
                    var xz = WindSand.PatchPoint(patch.Center, patch.Radius, rng);
                    float ground = terrain.Surface.Height(xz.x, xz.y);
                    p.position = new Vector3(xz.x, ground + 0.15f, xz.y);
                    p.velocity = WindSand.PlumeVelocity(wind, s.windSpeed, rng);
                    p.startLifetime = 1.8f + 1.4f * (float)rng.NextDouble();
                    p.startSize = 0.05f;
                    p.startColor = Tint(s.gustAlpha * WindSand.Visibility(intensity));
                    sandGusts.Emit(p, 1);
                }
                patches[k] = patch;
            }
        }

        /// <summary>Plamy starzeją się; zgasłe (i te, które statek minął) zastępuje nowa plama w losowym miejscu przed statkiem.</summary>
        void UpdatePatches(VisualSettings s, Vector3 ship, float dt)
        {
            for (int k = patches.Count - 1; k >= 0; k--)
            {
                var patch = patches[k];
                patch.Age += dt;
                if (patch.Age >= patch.Lifetime || patch.Center.y < ship.z - (spawnAround ? s.gustRange : 30f)) patches.RemoveAt(k);
                else patches[k] = patch;
            }
            int wanted = Mathf.Max(0, s.gustPatches);
            while (patches.Count > wanted) patches.RemoveAt(patches.Count - 1);
            while (patches.Count < wanted)
            {
                float lifetime = Mathf.Lerp(s.gustPatchLifetimeMin, s.gustPatchLifetimeMax, (float)rng.NextDouble());
                patches.Add(new GustPatch
                {
                    Center = WindSand.PatchSpawn(Origin(ship, s.gustRange), s.gustRange, 50f, rng),
                    Radius = Mathf.Lerp(s.gustPatchRadiusMin, s.gustPatchRadiusMax, (float)rng.NextDouble()),
                    Lifetime = lifetime,
                    // przy pierwszym wypełnieniu plamy w różnych fazach — nie wszystkie narastają naraz; potem nowe od zera
                    Age = patchesStarted ? 0f : (float)rng.NextDouble() * lifetime * 0.8f
                });
            }
            patchesStarted = true;
        }

        // ---------- smugi wiatru ----------

        void EmitStreaks(VisualSettings s, float perSecond, float visibility, Vector3 wind, Vector3 ship, float dt)
        {
            if (perSecond <= 0f) { streakBudget = 0f; return; }
            int count = Take(ref streakBudget, perSecond, dt);
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            var trails = windStreaks.trails;
            trails.widthOverTrail = new ParticleSystem.MinMaxCurve(s.windStreakWidth, WidthTaper());
            for (int i = 0; i < count; i++)
            {
                var spot = WindSand.StreakSpawn(Origin(ship, s.windStreakRange), s.windStreakRange, 45f, s.windStreakHeightMin, s.windStreakHeightMax, rng);
                float ground = terrain.Surface.Height(spot.x, spot.z);
                p.position = new Vector3(spot.x, ground + spot.y, spot.z);
                p.velocity = wind * (s.windSpeed * s.windStreakSpeedFactor * (0.8f + 0.4f * (float)rng.NextDouble()));
                p.startLifetime = 1.6f + 1.2f * (float)rng.NextDouble();
                p.startSize = 0.02f;
                p.startColor = Tint(s.windStreakAlpha * visibility * (0.6f + 0.4f * (float)rng.NextDouble()));
                windStreaks.Emit(p, 1);
            }
        }

        /// <summary>Turbulencja nie wpycha smug w wydmy: najniżej <see cref="StreakMinClearance"/> nad piaskiem (tylko podnosi).</summary>
        void KeepStreaksAboveTheSand()
        {
            int max = windStreaks.main.maxParticles;
            if (buffer.Length < max) buffer = new ParticleSystem.Particle[max];
            int n = windStreaks.GetParticles(buffer);
            if (n == 0) return;
            bool changed = false;
            for (int i = 0; i < n; i++)
            {
                var pos = buffer[i].position;
                float floor = terrain.Surface.Height(pos.x, pos.z) + StreakMinClearance;
                if (pos.y >= floor) continue;
                pos.y = floor;
                buffer[i].position = pos;
                changed = true;
            }
            if (changed) windStreaks.SetParticles(buffer, n);
        }

        // ---------- zasłony piasku ----------

        void EmitVeils(VisualSettings s, float intensity, Vector3 wind, Vector3 ship, float dt)
        {
            if (!s.sandVeilsEnabled || intensity <= 0f) { veilBudget = 0f; return; }
            int count = Take(ref veilBudget, WindSand.Amount(s.sandVeilsPerSecond, intensity), dt);
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                var xz = WindSand.VeilSpawn(Origin(ship, s.sandVeilRange), s.sandVeilRange, 70f, rng);
                float size = Mathf.Lerp(s.sandVeilSizeMin, s.sandVeilSizeMax, (float)rng.NextDouble());
                float ground = terrain.Surface.Height(xz.x, xz.y);
                p.position = new Vector3(xz.x, ground + size * VeilLift, xz.y);
                p.velocity = wind * (s.windSpeed * (0.6f + 0.4f * (float)rng.NextDouble()));
                p.startLifetime = 5f + 3f * (float)rng.NextDouble();
                p.startSize = size;
                p.rotation = (float)(rng.NextDouble() * 360.0);
                p.startColor = Tint(s.sandVeilAlpha * WindSand.Visibility(intensity));
                sandVeils.Emit(p, 1);
            }
        }

        /// <summary>Kłęby suną nad piaskiem: co klatkę środek = teren + rozmiar × <see cref="VeilLift"/> (przez wydmy w górę i w dół).</summary>
        void KeepVeilsOverTheSand()
        {
            int max = sandVeils.main.maxParticles;
            if (buffer.Length < max) buffer = new ParticleSystem.Particle[max];
            int n = sandVeils.GetParticles(buffer);
            if (n == 0) return;
            for (int i = 0; i < n; i++)
            {
                var pos = buffer[i].position;
                float target = terrain.Surface.Height(pos.x, pos.z) + buffer[i].startSize * VeilLift;
                pos.y = Mathf.Lerp(pos.y, target, 0.2f); // łagodnie — kłąb „przelewa się” przez grzbiet
                buffer[i].position = pos;
            }
            sandVeils.SetParticles(buffer, n);
        }

        // ---------- tworzenie obiektów ----------

        static AnimationCurve WidthTaper() =>
            new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.35f, 0.75f), new Keyframe(1f, 0f));

        /// <summary>Tworzy trzy systemy cząsteczek jako dzieci (SandGusts, WindStreaks, SandVeils). Używane przez Setup Visuals i testy.</summary>
        public void BuildDefault(Material sandMaterial)
        {
            var material = sandMaterial != null ? sandMaterial : FallbackMaterial();

            sandGusts = Create("SandGusts", material, 1500, gravity: -0.01f, noiseFrequency: 0.35f, sizeGrowth: 1f);
            AddTrails(sandGusts, material, lifetime: 0.35f, width: 2.5f);

            windStreaks = Create("WindStreaks", material, 600, gravity: 0f, noiseFrequency: 0.18f, sizeGrowth: 1f);
            AddTrails(windStreaks, material, lifetime: 0.22f, width: 0.14f);

            sandVeils = Create("SandVeils", material, 300, gravity: 0f, noiseFrequency: 0.08f, sizeGrowth: 1.8f);
            var veilRenderer = sandVeils.GetComponent<ParticleSystemRenderer>();
            veilRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            veilRenderer.maxParticleSize = 4f; // duże kłęby blisko kamery nie są ucinane do rozmiaru ekranu
            var rotation = sandVeils.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f); // powolne kłębienie
        }

        ParticleSystem Create(string objectName, Material material, int maxParticles, float gravity, float noiseFrequency, float sizeGrowth)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.playOnAwake = true;
            main.startSpeed = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.gravityModifier = gravity;
            // symulacja zawsze, także poza kadrem: inaczej niewidoczne ziarenka „zamarzają” (nie starzeją się) i wracają
            // po obróceniu kamery, a po końcu okna wiatru nie dogasają
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;

            // turbulencja: wiatr wygina tory (welony, faliste smugi), a nie proste kreski
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 1.6f;
            noise.frequency = noiseFrequency;
            noise.scrollSpeed = 0.35f;
            noise.octaveCount = 2;
            noise.damping = true;
            noise.quality = ParticleSystemNoiseQuality.Medium;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 0.7f * sizeGrowth + 0.3f));
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        static void AddTrails(ParticleSystem ps, Material material, float lifetime, float width)
        {
            var trails = ps.trails;
            trails.enabled = true;
            trails.mode = ParticleSystemTrailMode.PerParticle;
            trails.ratio = 1f;
            trails.lifetime = lifetime;              // × czas życia cząsteczki
            trails.minVertexDistance = 0.25f;
            trails.worldSpace = true;
            trails.dieWithParticles = false;         // wstęga dogasa po zniknięciu ziarenka — bez urwanych końców
            trails.textureMode = ParticleSystemTrailTextureMode.Stretch;
            trails.sizeAffectsWidth = false;
            trails.widthOverTrail = new ParticleSystem.MinMaxCurve(width, WidthTaper());
            trails.inheritParticleColor = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0f, 1f) });
            trails.colorOverTrail = fade;
            ps.GetComponent<ParticleSystemRenderer>().trailMaterial = material;
        }

        static Material FallbackMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            return new Material(shader) { name = "WindSand (runtime)" };
        }
    }
}
