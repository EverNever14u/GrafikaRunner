using NUnit.Framework;
using ToTheStars.Core.Player;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Tests.EditMode.Player
{
    /// <summary>Przewidywanie lotu za grzbietem (Etap 10c) — ta sama reguła oderwania co w grze, rzut ukośny do lądowania.</summary>
    public class JumpPredictorTests
    {
        const float Gravity = 20f;

        // jeden grzbiet: szczyt w z = 300, wysokość 8 m, podjazd 40 m, stromy zjazd 12 m; bez szumu
        static DuneField Ridge(float height = 8f, float windward = 40f, float slip = 12f)
        {
            var s = new DuneFieldSettings { detailAmplitude = 0f };
            var ridge = DuneFeature.Ridge(300f, s.RidgeHalfWidth, s.ridgeEdgeFade, height, windward, slip, 0f, 60f, 0f, 1);
            return new DuneField(s, 1, new[] { ridge });
        }

        [Test]
        public void FastShip_LeavesTheGroundNearTheCrest_AndLandsBeyondIt()
        {
            var field = Ridge();
            Assert.IsTrue(JumpPredictor.TryFind(field, 0f, 200f, 500f, 40f, Gravity, out var jump));
            Assert.That(jump.LaunchZ, Is.InRange(260f, 312f), "takes off on the upper slope or the crest edge");
            Assert.Greater(jump.LandZ, 312f, "lands beyond the slip face");
            Assert.Greater(jump.LandZ - jump.LaunchZ, 20f, "a real jump at 40 m/s");
        }

        [Test]
        public void FlightPath_IsAboveTheGround_AndFollowsTheParabola()
        {
            var field = Ridge();
            JumpPredictor.TryFind(field, 0f, 200f, 500f, 40f, Gravity, out var jump);
            for (float z = jump.LaunchZ + 1f; z < jump.LandZ - 1f; z += 2f)
                Assert.Greater(jump.HeightAt(z), field.Height(0f, z) - 1e-3f, $"z={z}");

            // parabola: y(t) = y0 + vy·t − ½gt², t = (z − z0) / v
            float t = (jump.ApexZ - jump.LaunchZ) / jump.Speed;
            Assert.AreEqual(jump.LaunchY + jump.LaunchVY * t - 0.5f * Gravity * t * t, jump.HeightAt(jump.ApexZ), 1e-3f);
            Assert.AreEqual(jump.LaunchVY / Gravity * jump.Speed, jump.ApexZ - jump.LaunchZ, 0.5f, "apex where vy = 0");
        }

        [Test]
        public void FasterShip_JumpsFurther()
        {
            var field = Ridge();
            JumpPredictor.TryFind(field, 0f, 200f, 500f, 30f, Gravity, out var slow);
            JumpPredictor.TryFind(field, 0f, 200f, 500f, 60f, Gravity, out var fast);
            Assert.Greater(fast.LandZ - fast.LaunchZ, slow.LandZ - slow.LaunchZ);
        }

        [Test]
        public void ShortHops_OnBumpyApproach_AreSkipped_WithMinFlight()
        {
            // z drobnymi nierównościami statek przy dużej prędkości podskakuje już na podjeździe — to nie jest skok z grzbietu
            var s = new DuneFieldSettings();
            var ridge = DuneFeature.Ridge(300f, s.RidgeHalfWidth, s.ridgeEdgeFade, 8f, 40f, 12f, 0f, 60f, 0f, 1);
            var field = new DuneField(s, 3, new[] { ridge });
            Assert.IsTrue(JumpPredictor.TryFind(field, 0f, 240f, 600f, 45f, Gravity, out var jump, launchNotBefore: 260f, minFlight: 8f));
            Assert.GreaterOrEqual(jump.LandZ - jump.LaunchZ, 8f);
            Assert.GreaterOrEqual(jump.LaunchZ, 260f);
        }

        [Test]
        public void SlowShip_OnAGentleHill_StaysOnTheGround()
        {
            // łagodne wzgórze: krzywizna ≪ g / v² → brak oderwania (h'' > −g/v²)
            var field = Ridge(height: 2f, windward: 60f, slip: 60f);
            Assert.IsFalse(JumpPredictor.TryFind(field, 0f, 200f, 500f, 8f, Gravity, out _));
        }
    }
}
