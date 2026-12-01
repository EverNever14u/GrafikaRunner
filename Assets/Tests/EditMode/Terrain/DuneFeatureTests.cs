using System;
using NUnit.Framework;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Tests.EditMode.Terrain
{
    public class DuneFeatureTests
    {
        static DuneFeature Single(float horn = 3f, float curve = 1.5f) => DuneFeature.Single(
            centerX: 5f, crestZ: 100f, halfWidth: 10f, height: 6f,
            windward: 30f, slip: 10f, hornAmplitude: horn,
            curveAmplitude: curve, curveWavelength: 12f, noiseSeed: 11);

        static DuneFeature Ridge(float curve = 5f, float heightVariation = 0.35f) => DuneFeature.Ridge(
            crestZ: 200f, halfWidth: 90f, edgeFade: 20f, height: 7f,
            windward: 45f, slip: 14f, curveAmplitude: curve, curveWavelength: 60f,
            heightVariation: heightVariation, noiseSeed: 21);

        static void AssertGradientMatchesNumeric(DuneFeature f, float x, float z)
        {
            const float h = 0.01f;
            var s = f.Sample(x, z);
            float nx = (f.Sample(x + h, z).Height - f.Sample(x - h, z).Height) / (2f * h);
            float nz = (f.Sample(x, z + h).Height - f.Sample(x, z - h).Height) / (2f * h);
            Assert.AreEqual(nx, s.DhDx, 1e-2f, $"dh/dx at ({x},{z})");
            Assert.AreEqual(nz, s.DhDz, 1e-2f, $"dh/dz at ({x},{z})");
        }

        /// <summary>Najwyższy punkt przekroju wzdłuż z dla danego x: (wysokość, z).</summary>
        static (float h, float z) CrestAt(DuneFeature f, float x)
        {
            float best = 0f, bestZ = 0f;
            for (float z = f.MinZ; z <= f.MaxZ; z += 0.05f)
            {
                float h = f.Sample(x, z).Height;
                if (h > best) { best = h; bestZ = z; }
            }
            return (best, bestZ);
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
        public void Single_PeakEqualsHeight()
        {
            Assert.AreEqual(6f, CrestAt(Single(), 5f).h, 1e-3f);
        }

        [Test]
        public void Ridge_WithoutVariation_SpansFullWidthAtConstantHeight()
        {
            var f = Ridge(curve: 0f, heightVariation: 0f);

            for (float x = -69f; x <= 69f; x += 7f)
                Assert.AreEqual(7f, f.Sample(x, 200f).Height, 1e-4f, $"x={x}");
        }

        [Test]
        public void Ridge_HeightVariesAlongCrest()
        {
            var f = Ridge(curve: 0f, heightVariation: 0.35f);
            float min = float.MaxValue, max = float.MinValue;
            for (float x = -60f; x <= 60f; x += 2f)
            {
                float h = CrestAt(f, x).h;
                min = Math.Min(min, h);
                max = Math.Max(max, h);
            }

            Assert.Greater(max - min, 0.15f * 7f);
            Assert.LessOrEqual(max, 7f * 1.35f + 1e-3f);
            Assert.GreaterOrEqual(min, 7f * 0.65f - 1e-3f);
        }

        [Test]
        public void Ridge_CrestIsNotStraight()
        {
            var f = Ridge(curve: 5f, heightVariation: 0f);
            float min = float.MaxValue, max = float.MinValue;
            for (float x = -60f; x <= 60f; x += 2f)
            {
                float z = CrestAt(f, x).z;
                min = Math.Min(min, z);
                max = Math.Max(max, z);
            }

            Assert.Greater(max - min, 1f);
            Assert.LessOrEqual(max - min, 2f * 5f + 0.1f);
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
                    float dz = f.Sample(f.CenterX, z).DhDz;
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
            Assert.Throws<ArgumentException>(() => DuneFeature.Single(0f, 0f, 0f, 5f, 20f, 8f, 0f, 0f, 10f, 1));
            Assert.Throws<ArgumentException>(() => DuneFeature.Single(0f, 0f, 10f, -1f, 20f, 8f, 0f, 0f, 10f, 1));
            Assert.Throws<ArgumentException>(() => DuneFeature.Single(0f, 0f, 10f, 5f, 0f, 8f, 0f, 0f, 10f, 1));
            Assert.Throws<ArgumentException>(() => DuneFeature.Ridge(0f, 50f, 60f, 5f, 20f, 8f, 0f, 50f, 0f, 1)); // edgeFade > halfWidth
            Assert.Throws<ArgumentException>(() => DuneFeature.Ridge(0f, 50f, 20f, 5f, 20f, 8f, 3f, 0f, 0f, 1));  // curveWavelength = 0
            Assert.Throws<ArgumentException>(() => DuneFeature.Ridge(0f, 50f, 20f, 5f, 20f, 8f, 0f, 50f, 1f, 1)); // heightVariation ≥ 1
        }
    }
}
