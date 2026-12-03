using UnityEngine;

namespace ToTheStars.Core.Game
{
    /// <summary>Kolor i wykończenie materiału modelu (sRGB; emisja w HDR).</summary>
    public readonly struct ModelMaterial
    {
        public readonly Color Base;
        public readonly float Smoothness;
        public readonly Color Emission;

        public ModelMaterial(Color baseColor, float smoothness, Color emission = default)
        {
            Base = baseColor;
            Smoothness = smoothness;
            Emission = emission;
        }

        public bool Emissive => Emission.maxColorComponent > 0f;
    }

    /// <summary>
    /// Jeden język materiałów modeli — minimalistyczny, elegancki low poly:
    /// <b>gracz = światło</b> (kość słoniowa, przyciemniona kabina, turkus tylko w dyszach),
    /// <b>przeciwnicy = ciemność</b> (matowy grafit i jedno ciepłe czerwone światło — sygnał zagrożenia),
    /// <b>skały = pustynia</b> (piaskowiec wyprowadzony z koloru piasku). Bez konkurujących, nasyconych kolorów.
    /// Wypiekacze modeli i Tools → To The Stars → Apply Model Palette biorą kolory stąd.
    /// </summary>
    public static class ModelPalette
    {
        public static readonly ModelMaterial ShipHull = new ModelMaterial(new Color(0.93f, 0.91f, 0.86f), 0.35f);
        public static readonly ModelMaterial ShipAccent = new ModelMaterial(new Color(0.72f, 0.68f, 0.62f), 0.3f);
        public static readonly ModelMaterial ShipCanopy = new ModelMaterial(new Color(0.05f, 0.07f, 0.09f), 0.9f);
        public static readonly ModelMaterial ShipEngine =
            new ModelMaterial(new Color(0.1f, 0.5f, 0.6f), 0.5f, new Color(0.8f, 3.6f, 4f));

        public static readonly ModelMaterial EnemyBody = new ModelMaterial(new Color(0.07f, 0.07f, 0.08f), 0.25f);
        public static readonly ModelMaterial EnemyAccent = new ModelMaterial(new Color(0.12f, 0.11f, 0.11f), 0.3f);
        public static readonly ModelMaterial DroneBody = new ModelMaterial(new Color(0.09f, 0.09f, 0.1f), 0.25f);
        /// <summary>Jedno światło zagrożenia dla wszystkich przeciwników (drony i crawlery).</summary>
        public static readonly ModelMaterial EnemyLight =
            new ModelMaterial(new Color(0.5f, 0.09f, 0.03f), 0.5f, new Color(4f, 0.7f, 0.25f));
        /// <summary>Kolor pulsowania światła przeciwników (HDR).</summary>
        public static readonly Color EnemyBlink = new Color(1f, 0.18f, 0.06f) * 6f;
        /// <summary>Najniższa jasność pulsowania — światło „oddycha”, nigdy nie gaśnie (czytelność nocą).</summary>
        public const float EnemyBlinkMinimum = 0.55f;

        /// <summary>Piaskowiec: kolor piasku, ciemniejszy i spokojniejszy — skały należą do pustyni.</summary>
        public static Color Sandstone(Color sand)
        {
            Color.RGBToHSV(sand, out float h, out float s, out float v);
            return Color.HSVToRGB(h, s * 0.74f, v * 0.77f);
        }

        public const float SandstoneSmoothness = 0.1f;
    }
}
