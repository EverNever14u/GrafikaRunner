using System;

namespace ToTheStars.Core.Player
{
    /// <summary>Wszystko, czego strategia boostu może potrzebować w danym kroku symulacji.</summary>
    public readonly struct BoostContext
    {
        /// <summary>sin kąta nachylenia w kierunku jazdy (&gt; 0 = podjazd, &lt; 0 = zjazd).</summary>
        public readonly float SinSlope;
        /// <summary>Prędkość wzdłuż zbocza.</summary>
        public readonly float Speed;
        /// <summary>Bazowa grawitacja (bez mnożnika docisku).</summary>
        public readonly float Gravity;
        public readonly PlayerInput Input;
        public readonly bool Airborne;
        /// <summary>Pozycja wzdłuż trasy [m] (np. do prędkości rosnącej z postępem).</summary>
        public readonly float Z;
        /// <summary>Opóźnienie od oporu, które model ruchu odejmie w tym kroku [m/s²] (≥ 0).</summary>
        public readonly float Drag;

        public BoostContext(float sinSlope, float speed, float gravity, PlayerInput input, bool airborne,
            float z = 0f, float drag = 0f)
        {
            SinSlope = sinSlope;
            Speed = speed;
            Gravity = gravity;
            Input = input;
            Airborne = airborne;
            Z = z;
            Drag = drag;
        }
    }

    /// <summary>
    /// Strategia przyspieszenia wzdłuż zbocza (grawitacja + ewentualny boost).
    /// <see cref="PlayerMotionModel"/> nie wie, która jest używana — można ją podmienić bez zmian w modelu ruchu
    /// (np. boost ładowany: implementacja może trzymać własny stan, np. poziom energii, i reagować na wejście).
    /// </summary>
    public interface IBoostModel
    {
        /// <summary>Przyspieszenie wzdłuż zbocza [m/s²] w tym kroku (opór liczy model ruchu).</summary>
        float Acceleration(in BoostContext context, float dt);
    }

    [Serializable]
    public class BoostSettings
    {
        [UnityEngine.Tooltip("Mnożnik g·sinθ na podjeździe (> 0 = podjazd przyspiesza).")]
        public float uphillBoost = 1.4f;
        [UnityEngine.Tooltip("Mnożnik g·|sinθ| na zjeździe (mniejszy niż uphillBoost).")]
        public float downhillFactor = 0.6f;
    }

    /// <summary>Boost ciągły: podjazd przyspiesza mocno, zjazd słabiej, płasko i w powietrzu — brak.</summary>
    public class ContinuousSlopeBoost : IBoostModel
    {
        readonly BoostSettings settings;

        public ContinuousSlopeBoost(BoostSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public float Acceleration(in BoostContext c, float dt)
        {
            if (c.Airborne) return 0f;
            return c.SinSlope > 0f
                ? settings.uphillBoost * c.Gravity * c.SinSlope
                : settings.downhillFactor * c.Gravity * -c.SinSlope;
        }
    }

    /// <summary>Zwykła fizyka bez boostu: a = −g·sinθ (podjazd zwalnia, zjazd przyspiesza). Punkt odniesienia i testy.</summary>
    public class RealisticSlope : IBoostModel
    {
        public float Acceleration(in BoostContext c, float dt) => c.Airborne ? 0f : -c.Gravity * c.SinSlope;
    }

    [Serializable]
    public class ProgressionSettings
    {
        [UnityEngine.Tooltip("Prędkość docelowa na starcie [m/s].")]
        public float speedAtStart = 30f;
        [UnityEngine.Tooltip("Prędkość docelowa na końcu trasy [m/s] — rośnie liniowo z postępem.")]
        public float speedAtEnd = 75f;
        [UnityEngine.Tooltip("Jak szybko statek dochodzi do prędkości docelowej [1/s].")]
        public float responsiveness = 1.5f;
        [UnityEngine.Tooltip("Spowolnienie na podjeździe jako ułamek prawdziwej grawitacji (0 = brak).")]
        [UnityEngine.Range(0f, 1f)] public float uphillSlowdown = 0.25f;
        [UnityEngine.Tooltip("Przyspieszenie na zjeździe jako ułamek prawdziwej grawitacji.")]
        [UnityEngine.Range(0f, 1f)] public float downhillPush = 0.25f;
    }

    /// <summary>
    /// Prędkość rosnąca z postępem gry: statek dąży do prędkości docelowej, która rośnie liniowo od startu do końca trasy.
    /// Górki tylko lekko spowalniają, zjazdy lekko przyspieszają — potem prędkość wraca do docelowej.
    /// Wyrównuje opór, żeby na płaskim prędkość docelowa była faktycznie osiągana.
    /// </summary>
    public class ProgressiveSpeed : IBoostModel
    {
        readonly ProgressionSettings settings;
        readonly float trackLength;

        public ProgressiveSpeed(ProgressionSettings settings, float trackLength)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            if (trackLength <= 0f) throw new ArgumentException("trackLength must be > 0");
            this.trackLength = trackLength;
        }

        public float TargetSpeed(float z)
        {
            float t = Math.Min(Math.Max(z / trackLength, 0f), 1f);
            return settings.speedAtStart + (settings.speedAtEnd - settings.speedAtStart) * t;
        }

        public float Acceleration(in BoostContext c, float dt)
        {
            if (c.Airborne) return 0f;
            float governor = settings.responsiveness * (TargetSpeed(c.Z) - c.Speed);
            float slope = c.SinSlope > 0f
                ? -settings.uphillSlowdown * c.Gravity * c.SinSlope
                : settings.downhillPush * c.Gravity * -c.SinSlope;
            return governor + slope + c.Drag;
        }
    }

    public enum BoostType
    {
        // wartości liczbowe zapisane w presetach — nie zmieniać kolejności
        Continuous = 0,
        Realistic = 1,
        Progressive = 2
    }

    public static class BoostFactory
    {
        public const BoostType DefaultType = BoostType.Progressive;

        public static IBoostModel Create(BoostType type, BoostSettings boost, ProgressionSettings progression, float trackLength) =>
            type switch
            {
                BoostType.Continuous => new ContinuousSlopeBoost(boost),
                BoostType.Realistic => new RealisticSlope(),
                BoostType.Progressive => new ProgressiveSpeed(progression, trackLength),
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
            };
    }
}
