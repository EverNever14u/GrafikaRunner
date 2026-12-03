using System;
using UnityEngine;

namespace ToTheStars.Core.Game
{
    /// <summary>Oprawa: noc → wschód słońca, niebo, mgła, cienie, pył spod statku.</summary>
    [Serializable]
    public class VisualSettings
    {
        [Header("Noc → wschód słońca (czas od startu przejazdu)")]
        [Tooltip("Sekunda jazdy, w której środek słońca staje na horyzoncie (drop w muzyce). 0 = wyłączone, wtedy liczy się nightDuration.")]
        public float sunHorizonTime = 0f;
        [Tooltip("Ile sekund jazdy trwa noc (ekran startowy też jest nocą) — używane, gdy sunHorizonTime = 0.")]
        public float nightDuration = 6f;
        [Tooltip("Ile sekund trwa wschód słońca.")]
        public float sunriseDuration = 14f;
        [Tooltip("Wysokość słońca w nocy [°] (ujemna = pod horyzontem).")]
        public float sunPitchNight = -10f;
        [Tooltip("Wysokość słońca w dzień [°].")]
        public float sunPitchDay = 38f;
        [Tooltip("Kierunek, z którego świeci słońce [°] (180 = słońce wschodzi przed statkiem).")]
        public float sunYaw = 180f;
        public float sunIntensityNight = 0.45f;
        public float sunIntensityDay = 1.2f;
        [Tooltip("Światło księżyca w nocy (gaśnie podczas wschodu) — rzeźba wydm w ciemności.")]
        public float moonIntensity = 0.55f;
        public float moonPitch = 35f;
        public float moonYaw = -40f;
        public Color moonColor = new Color(0.55f, 0.65f, 1f);

        [Header("Kolory")]
        public Color sunColorNight = new Color(0.45f, 0.55f, 0.95f);
        public Color sunColorSunrise = new Color(1f, 0.5f, 0.25f);
        public Color sunColorGolden = new Color(1f, 0.78f, 0.55f);
        public Color sunColorDay = new Color(1f, 0.96f, 0.88f);
        public Color ambientNight = new Color(0.16f, 0.18f, 0.3f);
        public Color ambientDay = new Color(0.62f, 0.56f, 0.5f);

        [Header("Niebo (shader ToTheStars/Sky) — horyzont = kolor mgły")]
        [Tooltip("Kolor nieba w zenicie w nocy.")]
        public Color skyZenithNight = new Color(0.012f, 0.016f, 0.05f);
        [Tooltip("Kolor horyzontu w nocy (i mgły).")]
        public Color skyHorizonNight = new Color(0.05f, 0.06f, 0.13f);
        [Tooltip("Zenit o wschodzie — chłodny fiolet.")]
        public Color skyZenithSunrise = new Color(0.2f, 0.17f, 0.4f);
        [Tooltip("Horyzont o wschodzie — brzoskwiniowy róż (nie żółty).")]
        public Color skyHorizonSunrise = new Color(0.95f, 0.58f, 0.52f);
        [Tooltip("Zenit w dzień — turkusowy błękit.")]
        public Color skyZenithDay = new Color(0.3f, 0.6f, 0.78f);
        [Tooltip("Horyzont w dzień — blady, chłodny, prawie biały.")]
        public Color skyHorizonDay = new Color(0.82f, 0.9f, 0.92f);
        [Tooltip("Promień tarczy słońca [°] (prawdziwe słońce ma 0.27°).")]
        public float sunDiscSize = 3.5f;
        [Tooltip("Promień poświaty wokół słońca [°].")]
        public float sunHaloSize = 28f;
        [Tooltip("Jasność tarczy słońca (HDR, > 1 = bloom).")]
        public float sunDiscIntensity = 6f;
        [Tooltip("Siła poświaty wokół słońca (0–1).")]
        [Range(0f, 1f)] public float sunHaloStrength = 0.6f;

        [Header("Mgła")]
        [Tooltip("Mgła (liniowa) od tej odległości [m]...")]
        public float fogStart = 220f;
        [Tooltip("...do tej — ukrywa krawędź świata.")]
        public float fogEnd = 650f;
        [Tooltip("Koniec mgły w chwili wschodu (sunHorizonTime) — gęstsza mgła o wschodzie [m]. 0 albo ≥ fogEnd = brak efektu (mgła tylko gęstnieje).")]
        public float fogSunriseEnd = 0f;
        [Tooltip("Ile sekund przed wschodem mgła zaczyna gęstnieć.")]
        public float fogSunriseBuild = 10f;
        [Tooltip("Ile sekund po wschodzie mgła się rozwiewa.")]
        public float fogSunriseClear = 12f;

        [Header("Cienie")]
        [Tooltip("Cienie sięgają tak daleko jak mgła (długie cienie wydm o wschodzie), ale nie dalej niż ta wartość [m] — wydajność.")]
        public float shadowMaxDistance = 300f;
        [Tooltip("Zasięg najostrzejszej kaskady cieni [m] — daleko, żeby zmiana ostrości nie była widoczna tuż za statkiem.")]
        public float shadowNearCascade = 40f;

        [Header("Pył spod statku")]
        public float dustPerSecondAtFullSpeed = 120f;
        [Tooltip("Prędkość, przy której pyłu jest najwięcej [m/s].")]
        public float dustFullSpeed = 60f;
        [Tooltip("Powyżej tej wysokości nad terenem pył znika [m].")]
        public float dustMaxHeight = 1.5f;
    }
}
