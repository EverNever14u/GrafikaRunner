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

        public BoostContext(float sinSlope, float speed, float gravity, PlayerInput input, bool airborne)
        {
            SinSlope = sinSlope;
            Speed = speed;
            Gravity = gravity;
            Input = input;
            Airborne = airborne;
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

    public enum BoostType
    {
        Continuous,
        Realistic
    }

    public static class BoostFactory
    {
        public static IBoostModel Create(BoostType type, BoostSettings settings) => type switch
        {
            BoostType.Continuous => new ContinuousSlopeBoost(settings),
            BoostType.Realistic => new RealisticSlope(),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };
    }
}
