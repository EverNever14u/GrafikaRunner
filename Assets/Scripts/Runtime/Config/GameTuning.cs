using System;
using ToTheStars.Core.CameraRig;
using ToTheStars.Core.Game;
using ToTheStars.Core.Obstacles;
using ToTheStars.Core.Player;
using ToTheStars.Core.Ship;
using ToTheStars.Core.Terrain;
using UnityEngine;

namespace ToTheStars.Runtime.Config
{
    /// <summary>
    /// Jeden plik ze strojeniem rozgrywki (preset): tor i wydmy, skarpy, ruch, boost, kamera.
    /// Komponenty w scenie czytają ustawienia stąd (przez <see cref="GameConfig"/>), więc:
    /// <list type="bullet">
    /// <item>całe strojenie jest w jednym miejscu,</item>
    /// <item>zmiany w trybie Play zostają po jego wyłączeniu (to asset, nie scena),</item>
    /// <item>można mieć kilka presetów i przełączać je jednym polem w <see cref="GameConfig"/>.</item>
    /// </list>
    /// </summary>
    [CreateAssetMenu(menuName = "To The Stars/Game Tuning", fileName = "GameTuning")]
    public class GameTuning : ScriptableObject
    {
        [Header("Tor i wydmy")]
        [SerializeField] DuneFieldSettings terrain = new DuneFieldSettings();
        [SerializeField] BankSettings banks = new BankSettings();

        [Header("Przeszkody (skały)")]
        [SerializeField] ObstacleSettings obstacles = new ObstacleSettings();

        [Header("Sekcje i przeciwnicy (ściany, drony, crawlery)")]
        [SerializeField] EncounterSettings encounters = new EncounterSettings();

        [Header("Ruch statku")]
        [SerializeField] MotionSettings motion = new MotionSettings();
        [Tooltip("Progressive = prędkość rośnie z postępem gry (domyślnie); Continuous = boost na podjazdach; Realistic = zwykła fizyka.")]
        [SerializeField] BoostType boostType = BoostFactory.DefaultType;
        [SerializeField] ProgressionSettings progression = new ProgressionSettings();
        [Tooltip("Używane tylko przez typ Continuous.")]
        [SerializeField] BoostSettings boost = new BoostSettings();

        [Header("Kamera")]
        [SerializeField] CameraRigSettings cameraRig = new CameraRigSettings();

        [Header("Statek (wygląd)")]
        [SerializeField] ShipVisualSettings shipVisual = new ShipVisualSettings();

        [Header("Oprawa (noc → wschód słońca, niebo, mgła, cienie, pył)")]
        [SerializeField] VisualSettings visuals = new VisualSettings();

        [Header("Finał (góra → gwiazdy → napisy)")]
        [SerializeField] FinaleSettings finale = new FinaleSettings();

        [Header("Debug / testy")]
        [SerializeField] DebugSettings debug = new DebugSettings();

        public DuneFieldSettings Terrain => terrain;
        public BankSettings Banks => banks;
        public ObstacleSettings Obstacles => obstacles;
        public EncounterSettings Encounters => encounters;
        public MotionSettings Motion => motion;
        public BoostType BoostType => boostType;
        public BoostSettings Boost => boost;
        public ProgressionSettings Progression => progression;
        public CameraRigSettings Camera => cameraRig;
        public ShipVisualSettings ShipVisual => shipVisual;
        public VisualSettings Visuals => visuals;
        public FinaleSettings Finale => finale;
        public DebugSettings Debug => debug;

        /// <summary>Wywoływane po każdej zmianie wartości (Inspector lub <see cref="NotifyChanged"/>).</summary>
        public event Action<GameTuning> Changed;

        public void NotifyChanged() => Changed?.Invoke(this);

        public bool IsValid(out string error)
        {
            try
            {
                terrain.Validate();
                obstacles.Validate(terrain.trackHalfWidth);
                encounters.Validate(terrain.trackHalfWidth, obstacles);
                error = null;
                return true;
            }
            catch (ArgumentException e)
            {
                error = e.Message;
                return false;
            }
        }

        void OnValidate()
        {
            if (!IsValid(out string error))
            {
                UnityEngine.Debug.LogWarning($"{name}: {error}", this);
                return; // nie przebudowujemy gry na nieprawidłowych ustawieniach
            }
            NotifyChanged();
        }
    }
}
