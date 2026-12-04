using System.Linq;
using NUnit.Framework;
using ToTheStars.Core.Game;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Game
{
    public class WindSandTests
    {
        [Test]
        public void GustPatch_AppearsAtARandomSpot_AheadOfTheShip()
        {
            var rng = new System.Random(8);
            var ship = new Vector3(2f, 0f, 800f);
            var spots = Enumerable.Range(0, 200).Select(_ => WindSand.PatchSpawn(ship, range: 140f, halfWidth: 50f, rng)).ToList();

            Assert.That(spots.All(p => p.y >= ship.z + 20f && p.y <= ship.z + 140f), "ahead, where the camera looks");
            Assert.That(spots.All(p => p.x >= ship.x - 50f && p.x <= ship.x + 50f));
            Assert.Greater(spots.Select(p => Mathf.Round(p.x / 10f)).Distinct().Count(), 6, "spread across the desert, not in a line");
        }

        [Test]
        public void GustPatch_SwellsAndDiesOut()
        {
            Assert.AreEqual(0f, WindSand.PatchStrength(0f, 4f), 1e-5f, "starts gently");
            Assert.AreEqual(1f, WindSand.PatchStrength(2f, 4f), 1e-5f, "full in the middle");
            Assert.AreEqual(0f, WindSand.PatchStrength(4f, 4f), 1e-4f, "dies out");
            Assert.AreEqual(0f, WindSand.PatchStrength(5f, 4f));
            Assert.That(WindSand.PatchStrength(1f, 4f), Is.InRange(0.2f, 0.95f));
        }

        [Test]
        public void GustPatch_EmitsFromInsideItsArea()
        {
            var rng = new System.Random(3);
            var center = new Vector2(5f, 300f);
            for (int i = 0; i < 100; i++)
            {
                var p = WindSand.PatchPoint(center, 6f, rng);
                Assert.LessOrEqual(Vector2.Distance(p, center), 6f + 1e-4f);
            }
        }

        [Test]
        public void WindDirection_FromYaw_IsHorizontalAndNormalized()
        {
            var forward = WindSand.WindDirection(0f);
            Assert.AreEqual(1f, forward.z, 1e-4f, "0° = along the track (the way the dunes were shaped)");
            var side = WindSand.WindDirection(90f);
            Assert.AreEqual(1f, side.x, 1e-4f);
            Assert.AreEqual(0f, side.y);
        }

        [Test]
        public void Plume_BlowsDownwind_AndLiftsOffTheSand()
        {
            var wind = WindSand.WindDirection(20f);
            var rng = new System.Random(4);
            for (int i = 0; i < 50; i++)
            {
                var v = WindSand.PlumeVelocity(wind, speed: 9f, rng);
                Assert.Greater(Vector3.Dot(new Vector3(v.x, 0f, v.z), wind), 0f, "downwind");
                Assert.Greater(v.y, 0f, "lifts off the sand");
                Assert.Less(v.y, new Vector2(v.x, v.z).magnitude, "mostly sideways — a thin sheet, not a fountain");
            }
        }

        [Test]
        public void HugGround_KeepsAFixedHeightAboveTheSand()
        {
            Assert.AreEqual(5.15f, WindSand.HugGround(ground: 5f, offset: 0.15f), 1e-5f);
        }

        [Test]
        public void Streaks_SpawnAheadOfTheShip_InAHeightBandAboveTheSand()
        {
            var rng = new System.Random(9);
            var ship = new Vector3(3f, 0f, 1000f);
            for (int i = 0; i < 200; i++)
            {
                var s = WindSand.StreakSpawn(ship, range: 70f, halfWidth: 40f, heightMin: 0.5f, heightMax: 10f, rng);
                Assert.That(s.z, Is.InRange(ship.z + 5f, ship.z + 70f), "ahead — they fly past the camera");
                Assert.That(s.x, Is.InRange(ship.x - 40f, ship.x + 40f));
                Assert.That(s.y, Is.InRange(0.5f, 10f), "height above the ground");
            }
        }

        [Test]
        public void Streaks_AreMostlyLow_LikeWindOverTheGround()
        {
            var rng = new System.Random(2);
            int low = 0;
            for (int i = 0; i < 400; i++)
                if (WindSand.StreakSpawn(Vector3.zero, 70f, 40f, 0.5f, 10f, rng).y < 4f) low++;
            Assert.Greater(low, 240, "denser near the sand, a few higher up");
        }

        [Test]
        public void Veils_SpawnFurtherAhead_OverAWiderArea()
        {
            var rng = new System.Random(5);
            var ship = new Vector3(0f, 0f, 500f);
            for (int i = 0; i < 100; i++)
            {
                var v = WindSand.VeilSpawn(ship, range: 140f, halfWidth: 60f, rng);
                Assert.That(v.y, Is.InRange(ship.z + 15f, ship.z + 140f));
                Assert.That(v.x, Is.InRange(-60f, 60f));
            }
        }

        [Test]
        public void Intensity_ScalesTheAmount_AndZeroMeansNothing()
        {
            Assert.AreEqual(0f, WindSand.Amount(30f, 0f));
            Assert.AreEqual(15f, WindSand.Amount(30f, 0.5f), 1e-5f);
            Assert.AreEqual(30f, WindSand.Amount(30f, 1f), 1e-5f);
            Assert.AreEqual(30f, WindSand.Amount(30f, 3f), 1e-5f, "clamped to full");
        }

        [Test]
        public void Color_Pale_GoesTowardsWarmWhite_NotYellow()
        {
            var lit = new Color(0.75f, 0.46f, 0.19f);
            var plain = WindSand.SandColor(lit, 1.3f, 1f, pale: 0f);
            var pale = WindSand.SandColor(lit, 1.3f, 1f, pale: 0.6f);

            float Saturation(Color c) => Mathf.Max(c.r, Mathf.Max(c.g, c.b)) - Mathf.Min(c.r, Mathf.Min(c.g, c.b));
            Assert.Less(Saturation(pale), Saturation(plain), "paler — reads like lit dust, not orange paint");
            Assert.Greater(pale.b, plain.b);
            Assert.GreaterOrEqual(pale.r, pale.g, "still warm");
            Assert.GreaterOrEqual(pale.g, pale.b, "still warm");
            var white = WindSand.SandColor(lit, 1.3f, 1f, pale: 1f);
            Assert.Greater(white.b, 0.8f, "fully pale = warm white");
        }

        [Test]
        public void Color_AtNight_CatchesTheMoonlight_PaleAndCool()
        {
            var nightSand = new Color(0.2f, 0.17f, 0.14f);
            var plain = WindSand.SandColor(nightSand, 1.3f, 1f, 0.65f, nightLift: 0f);
            var lifted = WindSand.SandColor(nightSand, 1.3f, 1f, 0.65f, nightLift: 0.4f);

            Assert.Greater(lifted.r + lifted.g + lifted.b, plain.r + plain.g + plain.b + 0.3f, "visible on a dark desert");
            Assert.Greater(lifted.b, lifted.r, "cool moonlit tint, not warm");
        }

        [Test]
        public void Color_ByDay_IsNotChangedByTheNightLift()
        {
            var daySand = new Color(0.75f, 0.46f, 0.19f);
            var plain = WindSand.SandColor(daySand, 1.3f, 1f, 0.65f, nightLift: 0f);
            var lifted = WindSand.SandColor(daySand, 1.3f, 1f, 0.65f, nightLift: 0.4f);
            Assert.AreEqual(plain.r, lifted.r, 0.02f);
            Assert.AreEqual(plain.b, lifted.b, 0.02f);
        }

        [Test]
        public void LowIntensity_FewerGrains_ButEachStillVisible()
        {
            Assert.AreEqual(0f, WindSand.Visibility(0f));
            Assert.AreEqual(1f, WindSand.Visibility(1f), 1e-5f);
            Assert.Greater(WindSand.Visibility(0.2f), 0.4f, "faint wind = few grains, not invisible ones");
            Assert.Less(WindSand.Visibility(0.2f), 0.5f);
        }

        [Test]
        public void Color_IsBrighterThanTheLitSand_SoItReadsOnTheDunes()
        {
            var lit = new Color(0.5f, 0.35f, 0.2f);
            var c = WindSand.SandColor(lit, brightness: 1.35f, alpha: 0.3f);
            Assert.Greater(c.r, lit.r);
            Assert.Greater(c.g, lit.g);
            Assert.AreEqual(0.3f, c.a, 1e-5f);
            Assert.LessOrEqual(c.r, 1f);
        }
    }
}
