using System.Collections;
using ToTheStars.Core.Obstacles;
using ToTheStars.Runtime.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ToTheStars.Runtime.Game
{
    /// <summary>
    /// Koniec przejazdu po uderzeniu w skałę: zapisuje wynik (dystans) i po chwili ładuje scenę końca gry.
    /// Rozwiązanie przejściowe — w Etapie 8 zastąpi je panel wyniku w tej samej scenie (menu w grze).
    /// </summary>
    public class CrashHandler : MonoBehaviour
    {
        /// <summary>Klucz używany przez istniejącą scenę EndGame (skrypt TheEnd).</summary>
        public const string ScoreKey = "Wynik gry";

        [SerializeField] PlayerController player;
        [SerializeField] string endSceneName = "EndGame";
        [SerializeField] float delay = 1.5f;
        [SerializeField] bool loadEndScene = true;

        void Start()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (player != null) player.Crashed += OnCrashed;
        }

        void OnDestroy()
        {
            if (player != null) player.Crashed -= OnCrashed;
        }

        void OnCrashed(IObstacle obstacle)
        {
            PlayerPrefs.SetInt(ScoreKey, Mathf.RoundToInt(player.State.Z));
            PlayerPrefs.Save();
            if (loadEndScene) StartCoroutine(LoadEndSceneAfterDelay());
        }

        IEnumerator LoadEndSceneAfterDelay()
        {
            yield return new WaitForSeconds(delay);
            SceneManager.LoadScene(endSceneName);
        }
    }
}
