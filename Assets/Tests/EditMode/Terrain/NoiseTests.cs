using System;
using NUnit.Framework;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Tests.EditMode.Terrain
{
    public class NoiseTests
    {
        static FractalNoise2D Detail(int seed = 1) => new FractalNoise2D(seed,
            amplitude: 1.5f, baseScale: 0.03f, octaves: 4, lacunarity: 2.1f, gain: 0.45f);

        [Test]
        public void Noise1D_GradientMatchesNumericalDerivative()
        {
            const double h = 1e-4;
            for (double x = -20; x < 20; x += 0.37)
            {
                ValueNoise.Noise1D(7, x, out _, out double d);
                ValueNoise.Noise1D(7, x + h, out double a, out _);
                ValueNoise.Noise1D(7, x - h, out double b, out _);
                Assert.AreEqual((a - b) / (2 * h), d, 1e-4, $"x={x}");
            }
        }

        [Test]
        public void Noise1D_StaysInRange()
        {
            for (double x = -50; x < 50; x += 0.11)
            {
                ValueNoise.Noise1D(3, x, out double n, out _);
                Assert.That(n, Is.InRange(-1.0, 1.0));
            }
        }

        [Test]
        public void Fractal_GradientMatchesNumericalDerivative()
        {
            const float h = 0.01f;
            var noise = Detail();
            var rng = new Random(2);
            for (int i = 0; i < 500; i++)
            {
                float x = (float)(rng.NextDouble() * 400 - 200);
                float z = (float)(rng.NextDouble() * 400);
                var s = noise.Sample(x, z);
                float nx = (noise.Sample(x + h, z).Height - noise.Sample(x - h, z).Height) / (2 * h);
                float nz = (noise.Sample(x, z + h).Height - noise.Sample(x, z - h).Height) / (2 * h);
                Assert.AreEqual(nx, s.DhDx, 2e-3f, $"dx ({x},{z})");
                Assert.AreEqual(nz, s.DhDz, 2e-3f, $"dz ({x},{z})");
            }
        }

        [Test]
        public void Fractal_HeightBoundedByAmplitude_AndSlopeBoundedByMaxSlope()
        {
            var noise = Detail();
            for (float x = -100f; x < 100f; x += 0.73f)
            for (float z = 0f; z < 200f; z += 0.91f)
            {
                var s = noise.Sample(x, z);
                Assert.LessOrEqual(Math.Abs(s.Height), 1.5f + 1e-4f);
                Assert.LessOrEqual(Math.Abs(s.DhDx), noise.MaxSlope + 1e-4f);
                Assert.LessOrEqual(Math.Abs(s.DhDz), noise.MaxSlope + 1e-4f);
            }
        }

        [Test]
        public void Fractal_SameSeedSame_DifferentSeedDifferent()
        {
            var a = Detail(5); var b = Detail(5); var c = Detail(6);
            float diff = 0f;
            for (float x = 0f; x < 100f; x += 3.3f)
            {
                Assert.AreEqual(a.Sample(x, 17f).Height, b.Sample(x, 17f).Height, 1e-6f);
                diff += Math.Abs(a.Sample(x, 17f).Height - c.Sample(x, 17f).Height);
            }
            Assert.Greater(diff, 0.5f);
        }

        [Test]
        public void Fractal_HasDetailAtSeveralScales()
        {
            // drobne oktawy: wysokość zmienia się zauważalnie na odcinku kilku metrów
            var noise = Detail();
            float maxLocalChange = 0f;
            for (float x = 0f; x < 300f; x += 1f)
                maxLocalChange = Math.Max(maxLocalChange, Math.Abs(noise.Sample(x + 4f, 50f).Height - noise.Sample(x, 50f).Height));

            Assert.Greater(maxLocalChange, 0.1f);
        }

        [Test]
        public void Fractal_InvalidArguments_Throw()
        {
            Assert.Throws<ArgumentException>(() => new FractalNoise2D(1, 1f, 0f, 3, 2f, 0.5f));
            Assert.Throws<ArgumentException>(() => new FractalNoise2D(1, 1f, 0.1f, 0, 2f, 0.5f));
            Assert.Throws<ArgumentException>(() => new FractalNoise2D(1, -1f, 0.1f, 3, 2f, 0.5f));
        }
    }
}
