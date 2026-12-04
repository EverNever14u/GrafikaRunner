using ToTheStars.Runtime.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ToTheStars.EditorTools
{
    /// <summary>
    /// Tworzy w otwartej scenie interfejs gry jako zwykłe obiekty: Canvas „UI” z panelami StartMenu, Hud i Credits
    /// (przyciski, TextMeshPro, paski, przełącznik) oraz EventSystem, i podpina je do komponentów na obiekcie GameFlow.
    /// Potem wygląd i teksty ustawia się w edytorze. Sekcje, które już istnieją, nie są nadpisywane.
    /// </summary>
    public static class GameUiBaker
    {
        [MenuItem("Tools/To The Stars/Create Game UI")]
        public static void Create()
        {
            var director = Object.FindFirstObjectByType<FinaleDirector>();
            if (director == null)
            {
                Debug.LogError("Create Game UI: no FinaleDirector (GameFlow) in the open scene.");
                return;
            }

            var flow = director.gameObject;
            var menu = Ensure<StartMenu>(flow);
            var hud = Ensure<GameHud>(flow);
            var credits = Ensure<CreditsRoller>(flow);

            var canvas = Ui.SharedCanvas();
            Undo.RegisterCreatedObjectUndo(canvas.gameObject, "Create Game UI");
            Ui.EnsureEventSystem();

            // kolejność rysowania = kolejność w hierarchii: HUD, ekran startowy, napisy na wierzchu
            if (!hud.HasUi) hud.BuildDefaultUi(canvas.transform);
            if (!menu.HasUi) menu.BuildDefaultUi(canvas.transform);
            if (!credits.HasUi) credits.BuildDefaultUi(canvas.transform);
            credits.AddMissingUi(); // podziękowanie z czasem dokładane do istniejących napisów
            if (menu.HasUi) menu.AddMissingUi(); // nowe elementy menu (Jak grać, Wyjdź, Wyczyść rekord) dokładane do istniejącej sceny
            if (hud.HasUi) hud.AddMissingUi();   // napis „Wynik nie liczy się do rekordu” pod „Nieśmiertelność”
            var fader = Ensure<ScreenFader>(flow);
            if (!fader.HasUi) fader.BuildDefaultUi(canvas.transform); // czarna zasłona przejść — ostatnia, na wierzchu wszystkiego

            var so = new SerializedObject(director);
            so.FindProperty("startMenu").objectReferenceValue = menu;
            so.FindProperty("hud").objectReferenceValue = hud;
            so.FindProperty("credits").objectReferenceValue = credits;
            so.FindProperty("fader").objectReferenceValue = fader;
            so.ApplyModifiedProperties();

            foreach (var c in new Component[] { menu, hud, credits, fader }) EditorUtility.SetDirty(c);
            EditorSceneManager.MarkSceneDirty(flow.scene);
            Selection.activeGameObject = canvas.gameObject;
            Debug.Log("Game UI created: UI → Hud / StartMenu / Credits. Panels are inactive until the game shows them.");
        }

        static T Ensure<T>(GameObject go) where T : Component =>
            go.TryGetComponent(out T component) ? component : go.AddComponent<T>();
    }
}
