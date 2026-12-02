using System;
using UnityEngine;

namespace ToTheStars.Core.Game
{
    /// <summary>Finał: start ze szczytu góry w gwiazdy i napisy końcowe. Dojechanie do góry = zawsze wygrana.</summary>
    [Serializable]
    public class FinaleSettings
    {
        [Tooltip("Finał zaczyna się tyle metrów przed szczytem góry (koniec rampy).")]
        public float triggerBeforePeak = 5f;

        [Header("Start w gwiazdy — lot po prostej, pod kątem wybicia z rampy")]
        [Tooltip("Przyspieszenie wzdłuż kierunku lotu po odpaleniu silników [m/s²].")]
        public float launchAcceleration = 40f;
        [Tooltip("Najmniejszy kąt lotu [°] (gdyby statek zjechał z rampy prawie poziomo).")]
        public float minLaunchPitch = 15f;
        [Tooltip("Największy kąt lotu [°].")]
        public float maxPitch = 75f;

        [Header("Kamera w finale")]
        [Tooltip("Kamera jedzie za statkiem najwyżej tyle sekund po wystrzale...")]
        public float cameraFollowTime = 2f;
        [Tooltip("...albo aż statek wzniesie się tyle metrów — potem zatrzymuje się i tylko patrzy, jak odlatuje.")]
        public float cameraReleaseHeight = 40f;

        [Header("Niebo → kosmos")]
        [Tooltip("Po ilu sekundach od startu niebo zaczyna ciemnieć.")]
        public float skyDelay = 0.8f;
        [Tooltip("Ile sekund trwa przejście nieba w kosmos.")]
        public float skyDuration = 4f;

        [Header("Napisy końcowe")]
        [Tooltip("Po ilu sekundach od startu wjeżdżają napisy.")]
        public float creditsDelay = 5.5f;
        [Tooltip("Prędkość przewijania napisów [px/s przy wysokości ekranu 1080].")]
        public float creditsSpeed = 90f;

        public bool IsFinishReached(float z, float trackLength) => z >= trackLength - triggerBeforePeak;

        /// <summary>Czy kamera ma już przestać jechać za statkiem (oddalił się od powierzchni lub minął czas).</summary>
        public bool ShouldReleaseCamera(float timeSinceLaunch, float heightGained) =>
            timeSinceLaunch >= cameraFollowTime || heightGained >= cameraReleaseHeight;
    }

    /// <summary>Opcje do testowania gry.</summary>
    [Serializable]
    public class DebugSettings
    {
        [Tooltip("Klawisz P: nieśmiertelność + przeniesienie tuż przed górę końcową (test finału). Wyłącz w wersji dla graczy.")]
        public bool cheatsEnabled = true;
        [Tooltip("Ile metrów przed początkiem góry przenosi klawisz P.")]
        public float warpDistanceBeforeMountain = 250f;

        public float WarpZ(float mountainStart, float minZ = 0f) => Math.Max(minZ, mountainStart - warpDistanceBeforeMountain);
    }
}
