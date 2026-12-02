using System;
using UnityEngine;

namespace ToTheStars.Core.Game
{
    /// <summary>Oprawa: noc → wschód słońca, mgła, pył spod statku, planeta na niebie.</summary>
    [Serializable]
    public class VisualSettings
    {
        [Header("Noc → wschód słońca (czas od startu przejazdu)")]
        [Tooltip("Ile sekund jazdy trwa noc (ekran startowy też jest nocą).")]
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
        public Color fogNight = new Color(0.08f, 0.09f, 0.18f);
        public Color fogSunrise = new Color(0.85f, 0.52f, 0.38f);
        public Color fogDay = new Color(0.86f, 0.76f, 0.62f);

        [Header("Niebo i mgła")]
        public float skyExposureNight = 0.12f;
        public float skyExposureDay = 1.3f;
        public float atmosphereNight = 0.5f;
        public float atmosphereDay = 1f;
        [Tooltip("Mgła (liniowa) od tej odległości [m]...")]
        public float fogStart = 220f;
        [Tooltip("...do tej — ukrywa krawędź świata.")]
        public float fogEnd = 650f;

        [Header("Pył spod statku")]
        public float dustPerSecondAtFullSpeed = 120f;
        [Tooltip("Prędkość, przy której pyłu jest najwięcej [m/s].")]
        public float dustFullSpeed = 60f;
        [Tooltip("Powyżej tej wysokości nad terenem pył znika [m].")]
        public float dustMaxHeight = 1.5f;

        [Header("Planeta na niebie")]
        public bool planetEnabled = true;
        public float planetDistance = 1250f;
        public float planetRadius = 110f;
        [Tooltip("Wysokość planety nad horyzontem [°].")]
        public float planetElevation = 9f;
        [Tooltip("Kierunek planety względem kierunku jazdy [°] (ujemny = w lewo).")]
        public float planetAzimuth = -38f;
        public Color planetColor = new Color(0.55f, 0.42f, 0.75f);
        public Color planetRingColor = new Color(0.85f, 0.75f, 0.6f, 0.55f);
    }
}
