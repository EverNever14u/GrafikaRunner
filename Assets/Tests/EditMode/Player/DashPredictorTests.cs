using NUnit.Framework;
using ToTheStars.Core.Obstacles;
using ToTheStars.Core.Player;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Tests.EditMode.Player
{
    public class DashPredictorTests
    {
        static MotionSettings Settings(float halfWidth = 40f) => new MotionSettings
        {
            gravity = 20f,
            dashDistance = 6f,
            dashCooldown = 3f,
            startSpeed = 20f,
            minForwardSpeed = 4f,
            maxSpeed = 100f,
            lateralAcceleration = 60f,
            lateralDamping = 4f,
            maxLateralSpeed = 15f,
            airControl = 0.5f,
            trackHalfWidth = halfWidth
        };

        static PlayerMotionModel Model(IHeightProfile p, MotionSettings s) =>
            new PlayerMotionModel(new ProfileField(p, s.trackHalfWidth), s, new RealisticSlope());

        static readonly ObstacleSettings Ship = new ObstacleSettings();

        [Test]
        public void Prediction_MatchesTheRealTeleport()
        {
            var p = new SineProfile(2f, 60f);
            var s = Settings();
            var m = Model(p, s);
            var start = new PlayerState(3f, p.Height(10f), 10f, 30f, 0f, false, vx: 4f);

            foreach (int dir in new[] { -1, 1 })
            {
                var predicted = DashPredictor.Predict(m, start, dir, 0f, null, Ship);
                var real = m.ApplyEvents(start, new PlayerInput(0f, false, dir));

                Assert.AreEqual(real.X, predicted.End.X, 1e-5f, $"dir={dir}");
                Assert.AreEqual(real.Y, predicted.End.Y, 1e-5f);
                Assert.AreEqual(real.Z, predicted.End.Z, 1e-5f);
                Assert.IsFalse(predicted.Blocked);
            }
        }

        [Test]
        public void Prediction_IsSymmetric_AndInstant()
        {
            var p = new LinearProfile(0f);
            var m = Model(p, Settings());
            var start = new PlayerState(0f, 0f, 0f, 30f, 0f, false);

            var left = DashPredictor.Predict(m, start, -1, 0f, null, Ship).End;
            var right = DashPredictor.Predict(m, start, 1, 0f, null, Ship).End;

            Assert.AreEqual(-6f, left.X, 1e-5f);
            Assert.AreEqual(6f, right.X, 1e-5f);
            Assert.AreEqual(0f, right.Z, 1e-5f, "teleport is instant — right beside the ship");
        }

        [Test]
        public void Prediction_StopsAtTrackEdge()
        {
            var p = new LinearProfile(0f);
            var m = Model(p, Settings(halfWidth: 12f));
            var start = new PlayerState(10f, 0f, 0f, 30f, 0f, false);

            Assert.AreEqual(12f, DashPredictor.Predict(m, start, 1, 0f, null, Ship).End.X, 1e-4f);
        }

        [Test]
        public void Prediction_IgnoresCooldown_AndDoesNotChangeTheShip()
        {
            var p = new LinearProfile(0f);
            var m = Model(p, Settings());
            var cooling = new PlayerState(0f, 0f, 0f, 30f, 0f, false).WithDashCooldown(2f);

            var prediction = DashPredictor.Predict(m, cooling, 1, 0f, null, Ship);
            Assert.AreEqual(6f, prediction.End.X, 1e-5f, "preview shows where the teleport would land once it is ready");
            Assert.AreEqual(2f, cooling.DashCooldownLeft, "input state untouched");
        }

        [Test]
        public void Prediction_IsBlocked_WhenTheTargetRunsIntoAnObstacle()
        {
            var p = new LinearProfile(0f);
            var m = Model(p, Settings());
            var start = new PlayerState(0f, 0f, 0f, 30f, 0f, false);
            // skała tuż przed miejscem docelowym po prawej (x = 6, z = 2)
            var field = new ObstacleField(new[] { new RockSpec(6f, 2f, 0f, 1.2f, 3f, 0, 0f) });

            Assert.IsTrue(DashPredictor.Predict(m, start, 1, 0f, field, Ship).Blocked, "rock on the right");
            Assert.IsFalse(DashPredictor.Predict(m, start, -1, 0f, field, Ship).Blocked, "left is clear");
        }

        [Test]
        public void Teleport_PassesThroughObstaclesInBetween()
        {
            var p = new LinearProfile(0f);
            var m = Model(p, Settings());
            var start = new PlayerState(0f, 0f, 0f, 30f, 0f, false);
            // wąska skała dokładnie między statkiem a celem — teleport ją „przeskakuje”
            var field = new ObstacleField(new[] { new RockSpec(3f, 0.5f, 0f, 0.6f, 3f, 0, 0f, radiusZ: 0.6f) });

            Assert.IsFalse(DashPredictor.Predict(m, start, 1, 0f, field, Ship).Blocked);
        }

        [Test]
        public void Prediction_UsesObstacleTime_ForMovingObstacles()
        {
            var p = new LinearProfile(0f);
            var m = Model(p, Settings());
            var start = new PlayerState(0f, 0f, 0f, 30f, 0f, false);
            // crawler patroluje x = 6·sin(2π t / 4): w t = 1 jest po prawej (x = 6), w t = 3 po lewej (x = −6)
            var crawler = new CrawlerSpec(z: 2f, centerX: 0f, amplitude: 6f, period: 4f, phase: 0f, radius: 1f, height: 1.5f, baseY: 0f);
            var field = new ObstacleField(new RockSpec[0], null, new[] { crawler });

            Assert.IsTrue(DashPredictor.Predict(m, start, 1, 1f, field, Ship).Blocked);
            Assert.IsFalse(DashPredictor.Predict(m, start, 1, 3f, field, Ship).Blocked);
        }
    }
}
