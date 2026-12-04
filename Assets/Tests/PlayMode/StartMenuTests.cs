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

        GameObject terrainGo, playerGo, flowGo, obstaclesGo, musicGo;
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
        public void SetUp()
        {
            store = new FinaleTests.MemoryStore();
            ScreenFader.FadeInOnNextLoad = false;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in new[] { flowGo, playerGo, obstaclesGo, terrainGo, musicGo, GameObject.Find("UI") })
                if (go != null) Object.Destroy(go);
            var es = Object.FindFirstObjectByType<EventSystem>();
            if (es != null) Object.Destroy(es.gameObject);
            ScreenFader.FadeInOnNextLoad = false;
        }

        // ---------- przejście do ekranu startowego po rozbiciu ----------

        IEnumerator CrashIntoARock()
        {
            obstaclesGo = new GameObject("Obstacles");
            var spawner = obstaclesGo.AddComponent<ObstacleSpawner>();
            spawner.Initialize(terrain);
            spawner.UseRocks(new[] { new RockSpec(0f, 40f, terrain.Field.Height(0f, 40f), 2f, 3f, 0, 0f) });
            player.SetObstacles(spawner);
            yield return null;
            for (int i = 0; i < 300 && !player.IsCrashed; i++) yield return new WaitForFixedUpdate();
        }

        [UnityTest]
        public IEnumerator Crash_FirstShowsTheCrash_ThenFadesToBlack_ThenReloads()
        {
            Create(menu: false);
            director.ReturnToMenuAfterCrash = true;
            director.CrashReturnDelay = 0.3f;
            int reloads = 0;
            float alphaAtReload = -1f;
            director.ReloadAction = () => { reloads++; alphaAtReload = director.Fader.Alpha; };

            yield return CrashIntoARock();
            Assert.IsTrue(player.IsCrashed);
            Assert.AreEqual(0f, director.Fader.Alpha, 1e-3f, "the crash itself is visible first");

            float waited = 0f;
            bool sawHalfway = false;
            while (reloads == 0 && waited < 4f)
            {
                if (director.Fader.Alpha > 0.2f && director.Fader.Alpha < 0.8f) sawHalfway = true;
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.AreEqual(1, reloads, "the scene reloads once");
            Assert.IsTrue(sawHalfway, "a gradual fade, not a cut");
            Assert.GreaterOrEqual(alphaAtReload, 0.99f, "reload happens behind a black screen");
            Assert.IsTrue(ScreenFader.FadeInOnNextLoad, "the next scene starts black and fades in");

            for (int i = 0; i < 30; i++) yield return null;
            Assert.AreEqual(1, reloads, "no second reload");
        }

        [UnityTest]
        public IEnumerator AfterACrash_TheStartScreen_FadesInFromBlack()
        {
            ScreenFader.FadeInOnNextLoad = true;
            Create(menu: true);
            yield return null;

            Assert.IsTrue(director.Menu.IsVisible);
            Assert.Greater(director.Fader.Alpha, 0.9f, "starts black — no flash of the menu");
            Assert.IsFalse(ScreenFader.FadeInOnNextLoad, "used once");

            float waited = 0f;
            while (director.Fader.Alpha > 0f && waited < 4f) { waited += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(0f, director.Fader.Alpha, 1e-3f, "fully faded in");
            Assert.Greater(waited, 0.5f, "a smooth fade, not a cut");
            Assert.IsFalse(director.Fader.BlocksInput, "clicks reach the menu once it is visible");
        }

        [UnityTest]
        public IEnumerator FirstLaunch_StartScreen_HasNoFade()
        {
            Create(menu: true);
            yield return null;
            Assert.AreEqual(0f, director.Fader.Alpha, 1e-3f);
            Assert.IsFalse(director.Fader.BlocksInput);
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

            Assert.AreEqual("42%", director.Menu.ResultText, "just the value — minimal");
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
            Assert.IsFalse(director.ActivateInvincibility());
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

        [UnityTest]
        public IEnumerator Buttons_SecondaryHaveNoLineAtRest_PrimaryHasATurquoiseMarker()
        {
            Create(menu: true);
            yield return null;

            var hovers = Object.FindObjectsByType<UiHover>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.Greater(hovers.Length, 2);
            foreach (var h in hovers)
            {
                var line = h.transform.Find("Line").GetComponent<UnityEngine.UI.Image>();
                if (h.name == "StartButton")
                {
                    Assert.AreEqual(UiPalette.PrimaryMarkerWidth, line.rectTransform.sizeDelta.x, 0.5f, "primary marker");
                    Assert.AreEqual(UiPalette.Accent, line.color, "the one accent — engine turquoise");
                }
                else
                {
                    Assert.AreEqual(0f, line.rectTransform.sizeDelta.x, 0.5f, h.name + " no line at rest");
                    Assert.AreEqual(UiPalette.ButtonLine, line.color, h.name + " neutral line");
                }
            }

            var options = System.Array.Find(hovers, h => h.name == "OptionsButton");
            options.OnPointerEnter(null);
            float t0 = Time.unscaledTime;
            while (Time.unscaledTime - t0 < 0.6f) yield return null;
            Assert.Greater(options.transform.Find("Line").GetComponent<RectTransform>().sizeDelta.x, 40f, "line draws in on hover");
        }

        [UnityTest]
        public IEnumerator MenuLight_LightsTheShipInTheMenu_AndFadesAfterStart()
        {
            Create(menu: true);
            var lightGo = new GameObject("MenuShipLight");
            lightGo.transform.SetParent(playerGo.transform, false);
            var light = lightGo.AddComponent<Light>();
            var menuLight = lightGo.AddComponent<MenuShipLight>();
            menuLight.Configure(director, fullIntensity: 4f, fadeTime: 0.5f);
            yield return null;

            Assert.AreEqual(4f, light.intensity, 1e-3f, "full in the menu");
            Assert.IsTrue(light.enabled);

            director.Menu.PressStart();
            float t0 = Time.unscaledTime;
            while (Time.unscaledTime - t0 < 0.8f) yield return null;
            Assert.AreEqual(0f, light.intensity, 1e-3f, "off during the run");
            Assert.IsFalse(light.enabled, "disabled — no cost during the run");
        }

        [UnityTest]
        public IEnumerator Music_MenuTrackInTheMenu_RunTrackFollowsTheRunClock()
        {
            Create(menu: true);
            var menuClip = AudioClip.Create("menu", 44100 * 20, 1, 44100, false);
            var runClip = AudioClip.Create("run", 44100 * 120, 1, 44100, false);
            musicGo = new GameObject("Music");
            var music = musicGo.AddComponent<MusicDirector>();
            music.Configure(director, player, menuClip, new[] { runClip }, volume: 0.5f, fadeTime: 0.2f);
            yield return null;
            yield return null;

            Assert.IsTrue(music.MenuPlaying, "menu track in the menu");
            Assert.IsFalse(music.RunPlaying);

            director.Menu.PressStart();
            float until = Time.unscaledTime + 10f;
            while (player.SimulationTime < 1f && Time.unscaledTime < until) yield return null;
            yield return null;

            Assert.IsTrue(music.RunPlaying, "run track once the run clock ticks");
            Assert.AreEqual(player.SimulationTime, music.RunTime, 0.25f, "track time = run time (drop = sunrise)");
            Assert.IsFalse(music.MenuPlaying, "menu track faded out");
        }

        [UnityTest]
        public IEnumerator StartScreen_BeforeTheFirstEscape_TheRecordIsAPercent()
        {
            new ScoreKeeper(store).Record(RunResult.Crashed(0.42f, 20f));
            Create(menu: true);
            yield return null;
            Assert.AreEqual("42%", director.Menu.BestText);
        }

        [UnityTest]
        public IEnumerator StartScreen_AssistedRun_IsShown_ButNotTheRecord()
        {
            new ScoreKeeper(store).Record(RunResult.Escaped(100f), assisted: true);
            Create(menu: true);
            yield return null;
            Assert.AreEqual(GameTexts.Time(100f), director.Menu.ResultText);
            Assert.AreEqual("—", director.Menu.BestText);
        }

        [UnityTest]
        public IEnumerator Options_ResetRecordButton_ClearsTheRecord()
        {
            new ScoreKeeper(store).Record(RunResult.Escaped(150f));
            Create(menu: true);
            yield return null;
            Assert.AreEqual(GameTexts.Time(150f), director.Menu.BestText);

            director.Menu.OpenOptions();
            Assert.IsTrue(director.Menu.HasResetRecordsButton, "button in the options");
            director.Menu.PressResetRecords();
            Assert.IsNotNull(new ScoreKeeper(store).BestTime, "first press only asks for confirmation");
            Assert.IsTrue(director.Menu.ResetRecordsConfirmPending);
            director.Menu.PressResetRecords(); // potwierdzenie

            Assert.IsNull(new ScoreKeeper(store).BestTime, "record cleared");
            Assert.AreEqual("—", director.Menu.BestText);
        }

        [UnityTest]
        public IEnumerator Help_GoalIsShort_AndSetApartFromTheControls()
        {
            Create(menu: true);
            yield return null;
            director.Menu.OpenHelp();
            Assert.LessOrEqual(director.Menu.HelpGoalText.Length, 110, "a very short goal");
            StringAssert.Contains("gwiazd", director.Menu.HelpGoalText);
            Assert.GreaterOrEqual(director.Menu.HelpColumnsGap, 120f, "goal and controls clearly apart");
        }

        [UnityTest]
        public IEnumerator Options_ResetRecord_ConfirmationIsCancelled_WhenOptionsAreReopened()
        {
            new ScoreKeeper(store).Record(RunResult.Escaped(150f));
            Create(menu: true);
            yield return null;
            director.Menu.OpenOptions();
            director.Menu.PressResetRecords();
            director.Menu.CloseOptions();
            director.Menu.OpenOptions();
            Assert.IsFalse(director.Menu.ResetRecordsConfirmPending, "confirmation does not survive closing the options");
            director.Menu.PressResetRecords();
            Assert.IsNotNull(new ScoreKeeper(store).BestTime, "still needs a confirmation");
        }

        [UnityTest]
        public IEnumerator Music_SecondRunTrack_FollowsTheFirst()
        {
            Create(menu: false);
            var first = AudioClip.Create("run1", 44100 * 1, 1, 44100, false);   // 1 s
            var second = AudioClip.Create("run2", 44100 * 60, 1, 44100, false);
            musicGo = new GameObject("Music");
            var music = musicGo.AddComponent<MusicDirector>();
            music.Configure(director, player, null, new[] { first, second }, volume: 0.5f, fadeTime: 0.2f);

            float until = Time.unscaledTime + 10f;
            while (player.SimulationTime < 2f && Time.unscaledTime < until) yield return null;
            yield return null;

            Assert.AreEqual(1, music.RunTrackIndex, "second track after the first ended");
            Assert.IsTrue(music.RunPlaying);
            Assert.AreEqual(player.SimulationTime - 1f, music.RunTime, 0.3f, "second track time = run time − first track length");
        }

        [UnityTest]
        public IEnumerator Options_ResetRecord_IsDisabled_WhenThereIsNoRecord()
        {
            Create(menu: true);
            yield return null;
            director.Menu.OpenOptions();
            Assert.IsFalse(director.Menu.ResetRecordsInteractable, "nothing to clear");
            director.Menu.PressResetRecords();
            Assert.IsFalse(director.Menu.ResetRecordsConfirmPending, "no confirmation for an empty record");
        }

        [UnityTest]
        public IEnumerator Options_ResetRecord_IsDisabled_RightAfterClearing()
        {
            new ScoreKeeper(store).Record(RunResult.Crashed(0.3f, 10f));
            Create(menu: true);
            yield return null;
            director.Menu.OpenOptions();
            Assert.IsTrue(director.Menu.ResetRecordsInteractable);
            director.Menu.PressResetRecords();
            director.Menu.PressResetRecords();
            director.Menu.CloseOptions();
            director.Menu.OpenOptions();
            Assert.IsFalse(director.Menu.ResetRecordsInteractable, "already cleared — cannot clear again");
        }

        [UnityTest]
        public IEnumerator Options_MusicVolumeSlider_SavesAndShowsTheVolume()
        {
            Create(menu: true);
            yield return null;
            director.Menu.OpenOptions();
            Assert.IsTrue(director.Menu.HasMusicSlider);
            Assert.AreEqual(1f, director.Menu.MusicSlider.value, 1e-4f, "full volume by default");

            director.Menu.MusicSlider.value = 0.3f;
            Assert.AreEqual(0.3f, new GameOptions(store).MusicVolume, 1e-4f, "saved");
            Assert.AreEqual("30%", director.Menu.MusicVolumeText);
        }

        [UnityTest]
        public IEnumerator Options_MusicVolume_IsAppliedToTheMusic()
        {
            Create(menu: true);
            var menuClip = AudioClip.Create("menu", 44100 * 20, 1, 44100, false);
            musicGo = new GameObject("Music");
            var music = musicGo.AddComponent<MusicDirector>();
            music.Configure(director, player, menuClip, new AudioClip[0], volume: 0.8f, fadeTime: 0f);
            yield return null;
            Assert.AreEqual(0.8f, music.VolumeScale, 1e-4f);

            director.Menu.OpenOptions();
            director.Menu.MusicSlider.value = 0.5f;
            yield return null;
            Assert.AreEqual(0.4f, music.VolumeScale, 1e-4f, "master × option");
        }


        [UnityTest]
        public IEnumerator Options_AreCentred_ControlsLeft_NamesRight()
        {
            Create(menu: true);
            yield return null;
            director.Menu.OpenOptions();
            var rows = director.Menu.OptionRows;
            Assert.AreEqual(2, rows.Length, "music and immortality");
            foreach (var (controlRight, labelLeft) in rows)
            {
                Assert.That(controlRight, Is.InRange(-80f, -10f), "control ends just left of the centre");
                Assert.That(labelLeft, Is.InRange(10f, 80f), "name to the right of the control");
            }
        }


        [UnityTest]
        public IEnumerator Options_ImmortalityToggle_ThinRingWhenOff_TurquoiseDotWhenOn()
        {
            Create(menu: true);
            yield return null;
            director.Menu.OpenOptions();
            Assert.IsTrue(director.Menu.CheatIsSwitch);
            Assert.AreEqual("Nieśmiertelność (K)", director.Menu.CheatDescription, "a short name, no description");
            StringAssert.DoesNotContain("—", director.Menu.CheatDescription);
            Assert.IsTrue(director.Menu.CheatUsesCircles, "a circle, not a square box");

            director.Menu.CheatToggle.isOn = false;
            float t = Time.unscaledTime + 0.5f;
            while (Time.unscaledTime < t) yield return null;
            Assert.Less(director.Menu.CheatDotFill, 0.05f, "off — just the thin ring");

            director.Menu.CheatToggle.isOn = true;
            t = Time.unscaledTime + 0.5f;
            while (Time.unscaledTime < t) yield return null;
            Assert.Greater(director.Menu.CheatDotFill, 0.95f, "on — a turquoise dot");
        }

        [UnityTest]
        public IEnumerator Options_MusicSlider_IsAThinLine_LikeTheHudBars_WithAThinIndicator()
        {
            Create(menu: true);
            yield return null;
            director.Menu.OpenOptions();
            var style = director.Menu.MusicSliderStyle;
            Assert.AreEqual(2f, style.lineHeight, 1e-3f, "same 2-unit line as the progress and teleport bars");
            Assert.AreEqual(Ui.Accent, style.fillColor, "turquoise fill");
            Assert.LessOrEqual(style.indicatorWidth, 3f, "a thin vertical indicator");
            Assert.That(style.indicatorHeight, Is.InRange(style.lineHeight * 3f, 10f), "a short indicator");

            director.Menu.MusicSlider.value = 0.25f;
            yield return null;
            float w = director.Menu.MusicSliderWidth;
            Assert.AreEqual(-0.25f * w, director.Menu.MusicIndicatorX, 3f, "indicator at 25% of the line");
        }
    }
}
