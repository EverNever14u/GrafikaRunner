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
using UnityEngine.TestTools;

namespace ToTheStars.Tests.PlayMode
{
    public class FinaleTests
    {
        public class MemoryStore : IKeyValueStore
        {
            readonly System.Collections.Generic.Dictionary<string, float> values = new System.Collections.Generic.Dictionary<string, float>();
            public bool HasKey(string key) => values.ContainsKey(key);
            public float GetFloat(string key, float fallback) => values.TryGetValue(key, out var v) ? v : fallback;
            public void SetFloat(string key, float value) => values[key] = value;
            public void DeleteKey(string key) => values.Remove(key);
            public void Save() { }
        }

        class NoInput : IPlayerInputSource
        {
            public PlayerInput Read() => new PlayerInput(0f);
        }

        GameObject terrainGo, playerGo, flowGo, obstaclesGo;
        TerrainGenerator terrain;
        PlayerController player;
        FinaleDirector director;

        [SetUp]
        public void SetUp()
        {
            terrainGo = new GameObject("Terrain");
            terrain = terrainGo.AddComponent<TerrainGenerator>();
            terrain.Generate(5);

            playerGo = new GameObject("PlayerShip");
            player = playerGo.AddComponent<PlayerController>();
            player.SetInputSource(new NoInput());
            player.Initialize(terrain);

            flowGo = new GameObject("GameFlow");
            flowGo.SetActive(false);
            director = flowGo.AddComponent<FinaleDirector>();
            director.Store = new MemoryStore();
            flowGo.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in new[] { flowGo, playerGo, obstaclesGo, terrainGo, GameObject.Find("UI") })
                if (go != null) Object.Destroy(go);
            var stars = GameObject.Find("Stars");
            if (stars != null) Object.Destroy(stars);
        }

        float TrackLength => terrain.FieldSettings.trackLength;

        [UnityTest]
        public IEnumerator ReachingTheTop_StartsTheFinale_ShipFliesIntoTheSky()
        {
            yield return null;
            player.WarpTo(TrackLength - 40f);

            for (int i = 0; i < 300 && director.State == GameState.Playing; i++) yield return new WaitForFixedUpdate();
            Assert.AreEqual(GameState.Launching, director.State);
            Assert.IsTrue(player.IsFrozen);

            float y0 = playerGo.transform.position.y;
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(playerGo.transform.position.y, y0 + 30f, "ship climbs into the sky");
            Assert.Greater(playerGo.transform.eulerAngles.x, 180f, "nose pitched up (negative x rotation)");
        }

        [UnityTest]
        public IEnumerator Finale_ShipFliesStraight_CameraFollowsFirst_ThenLetsGo()
        {
            yield return null;
            director.BeginFinale();
            Assert.IsFalse(director.CameraReleased, "right after the launch the camera still follows the ship");
            float pitch0 = playerGo.transform.eulerAngles.x;

            yield return new WaitForSeconds(director.FinaleOptions.cameraFollowTime + 0.3f);
            Assert.IsTrue(director.CameraReleased, "once away from the ground the camera stands still");
            Assert.AreEqual(pitch0, playerGo.transform.eulerAngles.x, 1e-3f, "the nose does not turn — straight flight");
        }

        [UnityTest]
        public IEnumerator Finale_AlwaysWins_EvenWhenSlow()
        {
            yield return null;
            // statek wjeżdża na szczyt powoli — i tak zaczyna się finał (brak „prędkości ucieczki”)
            player.WarpTo(TrackLength - 10f);
            for (int i = 0; i < 400 && director.State == GameState.Playing; i++) yield return new WaitForFixedUpdate();
            Assert.AreEqual(GameState.Launching, director.State);
        }

        [UnityTest]
        public IEnumerator Credits_RollIn_AndEndWithThanks()
        {
            director.FinaleOptions.creditsDelay = 0.2f;
            director.FinaleOptions.creditsSpeed = 20000f;
            yield return null;
            director.BeginFinale();

            // czekamy czas (do 5 s), a nie liczbę klatek — tempo klatek w testach bywa różne (wcześniej test bywał czerwony)
            float until = Time.time + 5f;
            while (director.State != GameState.Finished && Time.time < until) yield return null;

            Assert.AreEqual(GameState.Finished, director.State);
            Assert.IsTrue(director.Credits.IsRunning);
            StringAssert.Contains("TO THE STARS", director.Credits.FullText);
            StringAssert.Contains("Kamil Lewandowski", director.Credits.FullText);
            StringAssert.Contains("Unity", director.Credits.FullText);
            StringAssert.DoesNotContain("URP", director.Credits.FullText);
            StringAssert.DoesNotContain("Unity 6", director.Credits.FullText);
            StringAssert.Contains("Dziękuję za grę!", director.Credits.ThanksText);
            StringAssert.StartsWith(GameTexts.YourTime(player.SimulationTime), director.Credits.TimeText, "escape time under the thanks");
            StringAssert.Contains("Nowy rekord!", director.Credits.TimeText, "first fair escape = new record");

            // podziękowanie stoi na środku ekranu, napisy pojechały dalej — za górną krawędź
            Assert.AreEqual(Ui.ReferenceHeight * 0.5f, director.Credits.ThanksCentreY, 1f, "thanks centred");
            Assert.GreaterOrEqual(director.Credits.RollBottomY, Ui.ReferenceHeight, "rest of the credits left the screen");

            // najpierw sam czas (z komunikatem), a „Naciśnij dowolny klawisz” dopiero po chwili
            Assert.AreEqual(0f, director.Credits.HintAlpha, 1e-4f, "hint waits while the time appears");
            float shown = Time.time + 1.5f;
            while (Time.time < shown) yield return null;
            Assert.Greater(director.Credits.TimeAlpha, 0.9f, "time shown first");
            Assert.AreEqual(0f, director.Credits.HintAlpha, 1e-4f, "hint not yet");
            float hint = Time.time + 1.5f;
            while (Time.time < hint) yield return null;
            Assert.Greater(director.Credits.HintAlpha, 0f, "then the press-any-key hint");
        }

        [UnityTest]
        public IEnumerator Credits_TimeIsHidden_WhileTheCreditsRoll()
        {
            director.FinaleOptions.creditsDelay = 0.2f;
            yield return null;
            director.BeginFinale();

            float until = Time.time + 5f;
            while (!director.Credits.IsRunning && Time.time < until) yield return null;
            yield return null;

            Assert.IsTrue(director.Credits.IsRunning);
            Assert.IsFalse(director.Credits.IsFinished);
            Assert.AreEqual(0f, director.Credits.TimeAlpha, 1e-4f, "time waits for the end of the credits");
        }

        [UnityTest]
        public IEnumerator Stars_AppearDuringTheFinale()
        {
            director.FinaleOptions.skyDelay = 0f;
            director.FinaleOptions.skyDuration = 0.3f;
            yield return null;
            director.BeginFinale();
            yield return new WaitForSeconds(0.6f);

            Assert.IsNotNull(StarDome.Instance);
            Assert.IsTrue(StarDome.Instance.IsVisible);
        }

        [UnityTest]
        public IEnumerator InvincibilityCheat_MakesInvincible_WithoutWarp()
        {
            yield return null;
            float z = player.State.Z;
            float x = player.State.X;

            Assert.IsTrue(director.ActivateInvincibility());

            Assert.IsTrue(player.Invincible);
            Assert.AreEqual(z, player.State.Z, 1e-3f, "no warp");
            Assert.AreEqual(x, player.State.X, 1e-3f);
        }

        [UnityTest]
        public IEnumerator InvincibilityCheat_DoesNothing_WhenDisabledInOptions()
        {
            director.DebugOptions.cheatsEnabled = false;
            yield return null;

            Assert.IsFalse(director.ActivateInvincibility());
            Assert.IsFalse(player.Invincible);
        }


        [UnityTest]
        public IEnumerator Invincible_ShipPassesThroughRocks()
        {
            obstaclesGo = new GameObject("Obstacles");
            var spawner = obstaclesGo.AddComponent<ObstacleSpawner>();
            spawner.Initialize(terrain);
            spawner.UseRocks(new[] { new RockSpec(0f, 30f, terrain.Field.Height(0f, 30f), 2f, 3f, 0, 0f) });
            player.SetObstacles(spawner);
            player.SetInvincible(true);

            for (int i = 0; i < 150; i++) yield return new WaitForFixedUpdate();

            Assert.IsFalse(player.IsCrashed);
            Assert.Greater(player.State.Z, 35f);
        }

        [UnityTest]
        public IEnumerator Crash_EndsTheRun_WithoutFinale()
        {
            obstaclesGo = new GameObject("Obstacles");
            var spawner = obstaclesGo.AddComponent<ObstacleSpawner>();
            spawner.Initialize(terrain);
            spawner.UseRocks(new[] { new RockSpec(0f, 30f, terrain.Field.Height(0f, 30f), 2f, 3f, 0, 0f) });
            player.SetObstacles(spawner);

            for (int i = 0; i < 300 && !player.IsCrashed; i++) yield return new WaitForFixedUpdate();
            yield return null;

            Assert.AreEqual(GameState.Crashed, director.State);
        }

        [UnityTest]
        public IEnumerator InvincibilityCheat_SecondO_TurnsItOff()
        {
            yield return null;
            Assert.IsTrue(director.ActivateInvincibility());
            Assert.IsTrue(player.Invincible);
            Assert.IsTrue(director.ActivateInvincibility());
            Assert.IsFalse(player.Invincible, "second O switches immortality off");
            Assert.IsTrue(director.ActivateInvincibility());
            Assert.IsTrue(player.Invincible, "and on again");
        }

        [UnityTest]
        public IEnumerator Immortality_UsedOnce_TheRunDoesNotCountAsRecord()
        {
            director.FinaleOptions.creditsDelay = 0.2f;
            director.FinaleOptions.creditsSpeed = 20000f;
            yield return null;
            director.ActivateInvincibility();
            director.ActivateInvincibility(); // wyłączona — ale była włączona
            Assert.IsFalse(player.Invincible);

            director.BeginFinale();
            var keeper = new ScoreKeeper(director.Store);
            Assert.IsNull(keeper.BestTime, "assisted escape is not a record");
            Assert.IsTrue(keeper.LastWasAssisted);

            float until = Time.time + 5f;
            while (!director.Credits.IsRunning && Time.time < until) yield return null;
            StringAssert.Contains("nie wlicza się do rekordu", director.Credits.TimeText, "message at the end of the game");
        }

        [UnityTest]
        public IEnumerator Hud_ImmortalityLabel_WithAWhiteNoteBelow_ThatStaysAfterSwitchingOff()
        {
            yield return null;
            Assert.IsFalse(director.Hud.CheatVisible);
            Assert.IsFalse(director.Hud.RecordNoteVisible);

            director.ActivateInvincibility();
            yield return null;
            Assert.IsTrue(director.Hud.CheatVisible, "turquoise 'immortality' label");
            Assert.IsTrue(director.Hud.RecordNoteVisible);
            StringAssert.Contains("nie liczy się do rekordu", director.Hud.RecordNoteText);
            Assert.AreEqual(Ui.Ink, director.Hud.RecordNoteColor, "white note");
            Assert.Less(director.Hud.RecordNoteY, director.Hud.CheatY, "note below the immortality label");
            float y = director.Hud.CheatY;

            director.ActivateInvincibility(); // wyłączona
            yield return null;
            Assert.IsFalse(director.Hud.CheatVisible);
            Assert.IsTrue(director.Hud.RecordNoteVisible, "the note stays");
            Assert.AreEqual(y, director.Hud.CheatY, 1e-3f, "labels do not move");
        }

        [UnityTest]
        public IEnumerator Music_KeepsPlaying_AfterTheLaunch()
        {
            var clip = AudioClip.Create("run", 44100 * 60, 1, 44100, false);
            var musicGo = new GameObject("Music");
            try
            {
                var music = musicGo.AddComponent<MusicDirector>();
                music.Configure(director, player, null, new[] { clip }, volume: 0.5f, fadeTime: 0.2f);
                for (int i = 0; i < 20; i++) yield return new WaitForFixedUpdate();
                director.BeginFinale(); // statek zamrożony — czas jazdy stoi
                yield return null;
                float t0 = music.RunTime;
                float until = Time.unscaledTime + 1f;
                while (Time.unscaledTime < until) yield return null;
                Assert.IsTrue(music.RunPlaying);
                Assert.Greater(music.RunTime - t0, 0.6f, "music runs on — no jumping back to the frozen run time");
            }
            finally { Object.Destroy(musicGo); }
        }
    }
}
