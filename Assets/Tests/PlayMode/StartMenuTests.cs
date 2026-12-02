using System.Collections;
using NUnit.Framework;
using ToTheStars.Core.Game;
using ToTheStars.Core.Obstacles;
using ToTheStars.Core.Player;
using ToTheStars.Runtime.Game;
using ToTheStars.Runtime.Obstacles;
using ToTheStars.Runtime.Player;
using ToTheStars.Runtime.Terrain;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace ToTheStars.Tests.PlayMode
{
    public class StartMenuTests
    {
        class NoInput : IPlayerInputSource
        {
            public PlayerInput Read() => new PlayerInput(0f);
        }

        GameObject terrainGo, playerGo, flowGo, obstaclesGo;
        TerrainGenerator terrain;
        PlayerController player;
        FinaleDirector director;
        FinaleTests.MemoryStore store;

        void Create(bool menu)
        {
            terrainGo = new GameObject("Terrain");
            terrain = terrainGo.AddComponent<TerrainGenerator>();
            terrain.Generate(8);

            playerGo = new GameObject("PlayerShip");
            player = playerGo.AddComponent<PlayerController>();
            player.SetInputSource(new NoInput());
            player.Initialize(terrain);

            flowGo = new GameObject("GameFlow");
            flowGo.SetActive(false);
            director = flowGo.AddComponent<FinaleDirector>();
            director.Store = store;
            director.UseStartMenu(menu);
            flowGo.SetActive(true);
        }

        [SetUp]
        public void SetUp() => store = new FinaleTests.MemoryStore();

        [TearDown]
        public void TearDown()
        {
            foreach (var go in new[] { flowGo, playerGo, obstaclesGo, terrainGo, GameObject.Find("UI") })
                if (go != null) Object.Destroy(go);
            var es = Object.FindFirstObjectByType<EventSystem>();
            if (es != null) Object.Destroy(es.gameObject);
        }

        [UnityTest]
        public IEnumerator Game_StartsOnTheStartScreen_ShipWaits()
        {
            Create(menu: true);
            yield return null;
            float z = player.State.Z;
            for (int i = 0; i < 30; i++) yield return new WaitForFixedUpdate();

            Assert.AreEqual(GameState.Menu, director.State);
            Assert.IsTrue(player.IsHeld);
            Assert.AreEqual(z, player.State.Z, 1e-4f, "ship waits at the start");
            Assert.AreEqual(0f, player.SimulationTime, 1e-5f, "run time does not tick in the menu");
            Assert.IsTrue(director.Menu.IsVisible);
            Assert.IsFalse(director.Hud.IsVisible);
        }

        [UnityTest]
        public IEnumerator StartScreen_ShowsTheLastResult()
        {
            new ScoreKeeper(store).Record(RunResult.Crashed(0.42f, 20f));
            Create(menu: true);
            yield return null;

            StringAssert.Contains("Rozbity na 42% trasy", director.Menu.ResultText);
        }

        [UnityTest]
        public IEnumerator Crash_SavesTheResult()
        {
            Create(menu: false);
            obstaclesGo = new GameObject("Obstacles");
            var spawner = obstaclesGo.AddComponent<ObstacleSpawner>();
            spawner.Initialize(terrain);
            spawner.UseRocks(new[] { new RockSpec(0f, 40f, terrain.Field.Height(0f, 40f), 2f, 3f, 0, 0f) });
            player.SetObstacles(spawner);
            yield return null;

            for (int i = 0; i < 300 && !player.IsCrashed; i++) yield return new WaitForFixedUpdate();
            yield return null;

            var last = new ScoreKeeper(store).LastResult;
            Assert.IsTrue(last.HasValue);
            Assert.IsFalse(last.Value.Won);
            Assert.Greater(last.Value.Progress, 0f);
        }

        [UnityTest]
        public IEnumerator Finale_SavesTheEscapeTime_AsRecord()
        {
            Create(menu: false);
            yield return null;
            for (int i = 0; i < 10; i++) yield return new WaitForFixedUpdate();

            director.BeginFinale();

            var keeper = new ScoreKeeper(store);
            Assert.IsTrue(keeper.LastResult.Value.Won);
            Assert.IsTrue(keeper.LastWasRecord);
            Assert.AreEqual(player.SimulationTime, keeper.BestTime.Value, 1e-4f);
        }

        [UnityTest]
        public IEnumerator Cheat_CanBeTurnedOff_InOptions()
        {
            Create(menu: true);
            yield return null;

            director.Menu.OpenOptions();
            Assert.IsTrue(director.Menu.CheatToggle.isOn);
            director.Menu.CheatToggle.isOn = false;
            director.Menu.CloseOptions();
            Assert.IsFalse(new GameOptions(store).CheatEnabled, "saved");

            director.Menu.PressStart();
            yield return null;
            Assert.IsFalse(director.ActivateCheat());
            Assert.IsFalse(player.Invincible);
        }

        [UnityTest]
        public IEnumerator HelpButton_ShowsTheGoalAndControls_AndBackReturnsToTheMenu()
        {
            Create(menu: true);
            yield return null;

            Assert.IsTrue(director.Menu.HasHelpUi, "how-to-play panel exists");
            director.Menu.OpenHelp();
            Assert.IsTrue(director.Menu.HelpOpen);
            StringAssert.Contains("gwiazdy", director.Menu.HelpText, "goal of the game");
            StringAssert.Contains("SHIFT", director.Menu.HelpText, "controls: teleport");
            StringAssert.Contains("SPACJA", director.Menu.HelpText, "controls: dive");

            director.Menu.CloseHelp();
            Assert.IsFalse(director.Menu.HelpOpen);
            Assert.IsTrue(director.Menu.IsVisible);
        }

        [UnityTest]
        public IEnumerator ExitButton_QuitsTheGame()
        {
            Create(menu: true);
            yield return null;
            bool quit = false;
            director.QuitAction = () => quit = true; // w teście nie zamykamy edytora

            Assert.IsTrue(director.Menu.HasExitButton, "exit button in the menu");
            director.Menu.PressExit();
            Assert.IsTrue(quit);
        }

        [UnityTest]
        public IEnumerator ExitButton_IsIgnored_WhileAPanelIsOpen()
        {
            Create(menu: true);
            yield return null;
            bool quit = false;
            director.QuitAction = () => quit = true;

            director.Menu.OpenHelp();
            director.Menu.PressExit();
            Assert.IsFalse(quit, "no accidental quit from the controls screen");
        }

        [UnityTest]
        public IEnumerator StartButton_IsIgnored_WhileHelpIsOpen()
        {
            Create(menu: true);
            yield return null;
            director.Menu.OpenHelp();
            director.Menu.PressStart();
            yield return null;
            Assert.AreEqual(GameState.Menu, director.State, "reading the controls does not start the run");
        }

        [UnityTest]
        public IEnumerator StartButton_IsIgnored_WhileOptionsAreOpen()
        {
            Create(menu: true);
            yield return null;
            director.Menu.OpenOptions();
            director.Menu.PressStart();
            yield return null;
            Assert.AreEqual(GameState.Menu, director.State);
        }
    }
}
