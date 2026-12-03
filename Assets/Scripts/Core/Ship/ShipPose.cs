using System;
using UnityEngine;

namespace ToTheStars.Core.Ship
{
    [Serializable]
    public class ShipVisualSettings
    {
        [Header("Unoszenie")]
        [Tooltip("Wysokość statku nad piaskiem [m].")]
        public float hoverHeight = 0.6f;
        public float bobAmplitude = 0.08f;
        [Tooltip("Częstotliwość bujania [Hz].")]
        public float bobFrequency = 1.5f;
        [Tooltip("Częstotliwość bujania na ekranie startowym [Hz] — wolniej, spokojnie czekający statek.")]
        public float menuBobFrequency = 0.45f;

        [Header("Przechył")]
        [Tooltip("Maks. przechył przy pełnej prędkości bocznej [°].")]
        public float maxBankAngle = 18f;
        [Tooltip("Jak szybko statek dochodzi do docelowego przechyłu.")]
        public float bankSharpness = 6f;

        [Header("Pochylenie dziobu")]
        [Tooltip("Maks. pochylenie dziobu w dół [°] (np. przy nurkowaniu) — żeby statek nie wyglądał dziwnie.")]
        public float maxPitchDown = 22f;
        [Tooltip("Maks. uniesienie dziobu [°].")]
        public float maxPitchUp = 30f;
        public float pitchSharpness = 8f;

        [Header("Silniki")]
        [Range(0f, 1f)] public float engineIdle = 0.35f;
        [Tooltip("Prędkość, przy której silniki świecą pełną mocą [m/s].")]
        public float engineFullSpeed = 80f;
        [ColorUsage(false, true)] public Color engineColor = new Color(0.2f, 0.9f, 1f) * 4f;
    }

    /// <summary>Czysta logika wyglądu statku (bez sceny) — przechył, unoszenie, moc silników.</summary>
    public static class ShipPose
    {
        /// <summary>
        /// Docelowy przechył wokół osi z [°]. W skręcie w prawo (vx &gt; 0) prawe skrzydło idzie w dół → kąt ujemny.
        /// </summary>
        public static float TargetRoll(float lateralSpeed, float maxLateralSpeed, ShipVisualSettings s)
        {
            if (maxLateralSpeed <= 0f) return 0f;
            float t = Mathf.Clamp(lateralSpeed / maxLateralSpeed, -1f, 1f);
            return -t * s.maxBankAngle;
        }

        /// <summary>
        /// Docelowe pochylenie wokół osi x [°] wg toru lotu (w Unity dodatni kąt = dziób w dół),
        /// ograniczone do [-maxPitchUp, maxPitchDown].
        /// </summary>
        public static float TargetPitch(float verticalSpeed, float forwardSpeed, ShipVisualSettings s)
        {
            float angle = Mathf.Atan2(-verticalSpeed, Mathf.Max(0.01f, forwardSpeed)) * Mathf.Rad2Deg;
            return Mathf.Clamp(angle, -s.maxPitchUp, s.maxPitchDown);
        }

        /// <summary>Częstotliwość bujania: wolniej w menu (statek czeka), normalnie w trakcie jazdy [Hz].</summary>
        public static float BobFrequency(bool inMenu, ShipVisualSettings s) => inMenu ? s.menuBobFrequency : s.bobFrequency;

        /// <summary>Faza bujania rośnie o 2π·f·dt — przy zmianie częstotliwości (menu → jazda) wysokość nie przeskakuje.</summary>
        public static float AdvanceBob(float phase, float dt, float frequency) =>
            (phase + 2f * Mathf.PI * frequency * dt) % (2f * Mathf.PI * 1000f);

        /// <summary>Wysokość statku nad terenem dla danej fazy bujania; w powietrzu bez bujania.</summary>
        public static float HoverOffsetAtPhase(float phase, bool airborne, ShipVisualSettings s) =>
            airborne ? s.hoverHeight : s.hoverHeight + s.bobAmplitude * Mathf.Sin(phase);

        /// <summary>Wysokość statku nad punktem kontaktu z terenem; w powietrzu bez bujania.</summary>
        public static float HoverOffset(float time, bool airborne, ShipVisualSettings s)
        {
            if (airborne) return s.hoverHeight;
            return s.hoverHeight + s.bobAmplitude * Mathf.Sin(2f * Mathf.PI * s.bobFrequency * time);
        }

        /// <summary>Moc świecenia silników w [engineIdle, 1].</summary>
        public static float EngineIntensity(float speed, ShipVisualSettings s)
        {
            float t = s.engineFullSpeed > 0f ? Mathf.Clamp01(speed / s.engineFullSpeed) : 1f;
            return Mathf.Lerp(s.engineIdle, 1f, t);
        }
    }
}
