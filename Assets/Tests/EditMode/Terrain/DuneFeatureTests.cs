using System;
using NUnit.Framework;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Tests.EditMode.Terrain
{
    public class DuneFeatureTests
    {
        static DuneFeature Single(float horn = 3f) => DuneFeature.Single(
            centerX: 5f, crestZ: 100f, halfWidth: 10f, height: 6f,
            windward: 30f, slip: 10f, hornAmplitude: horn);

        static DuneFeature Ridge(float curve = 5f) => DuneFeature.Ridge(
            crestZ: 200f, halfWidth: 90f, edgeFade: 20f, height: 7f,
            windward: 45f, slip: 14f, curveAmplitude: curve, curveWavelength: 70f, curvePhase: 0f);

        static void AssertGradientMatchesNumeric(DuneFeature f, float x, float z)
        {
            const float h = 0.01f;
            var s = f.Sample(x, z);
            float nx = (f.Sample(x + h, z).Height - f.Sample(x - h, z).Height) / (2f * h);
            float nz = (f.Sample(x, z + h).Height - f.Sample(x, z - h).Height) / (2f * h);
            Assert.AreEqual(nx, s.DhDx, 1e-2f, $"dh/dx at ({x},{z})");
            Assert.AreEqual(nz, s.DhDz, 1e-2f, $"dh/dz at ({x},{z})");
        }

        [Test]
        public void Single_HeightOutsideFootprint_IsZero()
        {
            var f = Single();

            Assert.AreEqual(0f, f.Sample(f.MinX - 0.1f, 100f).Height, 1e-6f);
            Assert.AreEqual(0f, f.Sample(f.MaxX + 0.1f, 100f).Height, 1e-6f);
            Assert.AreEqual(0f, f.Sample(5f, f.MinZ - 0.1f).Height, 1e-6f);
            Assert.AreEqual(0f, f.Sample(5f, f.MaxZ + 0.1f).Height, 1e-6f);
        }

        [Test]
        public void Single_HeightAtCrestCenter_EqualsHeight()
        {
            Assert.AreEqual(6f, Single().Sample(5f, 100f).Height, 1e-4f);
        }

        [Test]
        public void Ridge_SpansFullWidthAtFullHeight()
        {
            var f = Ridge(curve: 0f);

            for (float x = -69f; x <= 69f; x += 7f)
                Assert.AreEqual(7f, f.Sample(x, 200f).Height, 1e-4f, $"x={x}");
        }

        [Test]
        public void Ridge_CurvedCrest_ShiftsAlongX()
        {
            var f = Ridge(curve: 5f);
            // grzbiet w x przesunięty o curve·sin(2πx/λ) — w x = λ/4 o +5 m
            Assert.AreEqual(7f, f.Sample(17.5f, 205f).Height, 1e-3f);
            Assert.Less(f.Sample(17.5f, 200f).Height, 7f);
        }

        [Test]
        public void Gradient_MatchesNumericalDerivative()
        {
            var single = Single();
            var ridge = Ridge();
            var rng = new Random(3);
            for (int i = 0; i < 300; i++)
            {
                AssertGradientMatchesNumeric(single,
                    (float)(rng.NextDouble() * 24 - 7), (float)(60 + rng.NextDouble() * 60));
                AssertGradientMatchesNumeric(ridge,
                    (float)(rng.NextDouble() * 200 - 100), (float)(150 + rng.NextDouble() * 80));
            }
        }

        [Test]
        public void WindwardSlope_IsGentlerThanSlipFace()
        {
            foreach (var f in new[] { Single(), Ridge() })
            {
                float maxUp = 0f, maxDown = 0f;
                for (float z = f.MinZ; z <= f.MaxZ; z += 0.1f)
                {
                    float dz = f.Sample(0f, z).DhDz;
                    maxUp = Math.Max(maxUp, dz);
                    maxDown = Math.Max(maxDown, -dz);
                }
                Assert.Greater(maxDown, maxUp);
                Assert.Greater(maxUp, 0f);
            }
        }

        [Test]
        public void MaxWindwardSlope_BoundsSampledSlope()
        {
            foreach (var f in new[] { Single(), Ridge() })
                for (float x = f.MinX; x <= f.MaxX; x += 1f)
                for (float z = f.MinZ; z <= f.MaxZ; z += 0.25f)
                    Assert.LessOrEqual(f.Sample(x, z).DhDz, f.MaxWindwardSlope + 1e-4f, $"({x},{z})");
        }

        [Test]
        public void Factories_InvalidArguments_Throw()
        {
            Assert.Throws<ArgumentException>(() => DuneFeature.Single(0f, 0f, 0f, 5f, 20f, 8f, 0f));
            Assert.Throws<ArgumentException>(() => DuneFeature.Single(0f, 0f, 10f, -1f, 20f, 8f, 0f));
            Assert.Throws<ArgumentException>(() => DuneFeature.Single(0f, 0f, 10f, 5f, 0f, 8f, 0f));
            Assert.Throws<ArgumentException>(() => DuneFeature.Ridge(0f, 50f, 60f, 5f, 20f, 8f, 0f, 50f, 0f)); // edgeFade > halfWidth
            Assert.Throws<ArgumentException>(() => DuneFeature.Ridge(0f, 50f, 20f, 5f, 20f, 8f, 3f, 0f, 0f));  // curveWavelength = 0
        }
    }
}
