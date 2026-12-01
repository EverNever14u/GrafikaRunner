using System;
using System.Collections.Generic;
using NUnit.Framework;
using ToTheStars.Core.Obstacles;

namespace ToTheStars.Tests.EditMode.Obstacles
{
    public class ObstacleHitTests
    {
        // skała w (0, 50), promień 2, wysokość 3, stoi na wysokości 1
        static readonly RockSpec Rock = new RockSpec(x: 0f, z: 50f, baseY: 1f, radius: 2f, height: 3f, variant: 0, yaw: 0f);
        const float ShipRadius = 1f;

        [Test]
        public void Overlapping_IsHit()
        {
            Assert.IsTrue(ObstacleHitRule.IsHit(0f, 49f, 0f, 49.5f, 1.2f, ShipRadius, Rock));
        }

        [Test]
        public void PassingBeside_IsNotHit()
        {
            Assert.IsFalse(ObstacleHitRule.IsHit(3.2f, 45f, 3.2f, 55f, 1.2f, ShipRadius, Rock));
        }

        [Test]
        public void JumpingOver_IsNotHit()
        {
            Assert.IsFalse(ObstacleHitRule.IsHit(0f, 49f, 0f, 51f, 4.5f, ShipRadius, Rock));
        }

        [Test]
        public void FastShip_CrossingRockBetweenSteps_IsHit()
        {
            // przed i po kroku statek jest poza skałą, ale przeleciał przez nią — bez testu odcinka byłby „tunel”
            Assert.IsTrue(ObstacleHitRule.IsHit(0f, 44f, 0f, 56f, 1.2f, ShipRadius, Rock));
        }

        [Test]
        public void JustTouchingFromTheSide_IsHit_JustMissing_IsNot()
        {
            Assert.IsTrue(ObstacleHitRule.IsHit(2.95f, 49f, 2.95f, 51f, 1.2f, ShipRadius, Rock));
            Assert.IsFalse(ObstacleHitRule.IsHit(3.05f, 49f, 3.05f, 51f, 1.2f, ShipRadius, Rock));
        }

        [Test]
        public void Field_FirstHit_FindsRock_UsingSpatialIndex()
        {
            var rocks = new List<RockSpec>();
            for (int i = 0; i < 50; i++) rocks.Add(new RockSpec((i % 5) * 10f - 20f, 40f + i * 15f, 0f, 1.5f, 2f, 0, 0f));
            var field = new ObstacleField(rocks);

            int hit = field.FirstHit(rocks[23].X, rocks[23].Z - 5f, rocks[23].X, rocks[23].Z + 5f, 0.5f, ShipRadius);
            int miss = field.FirstHit(-30f, 0f, -30f, 900f, 0.5f, ShipRadius);

            Assert.AreEqual(23, hit);
            Assert.AreEqual(-1, miss);
        }

        [Test]
        public void Field_MatchesBruteForce()
        {
            var rng = new Random(1);
            var rocks = new List<RockSpec>();
            for (int i = 0; i < 80; i++)
                rocks.Add(new RockSpec((float)(rng.NextDouble() * 60 - 30), (float)(rng.NextDouble() * 900), 0f,
                    (float)(1 + rng.NextDouble() * 2), 2f, 0, 0f));
            var field = new ObstacleField(rocks);

            for (int i = 0; i < 2000; i++)
            {
                float x = (float)(rng.NextDouble() * 70 - 35), z = (float)(rng.NextDouble() * 900);
                float x1 = x + (float)(rng.NextDouble() * 4 - 2), z1 = z + (float)(rng.NextDouble() * 3);
                bool brute = false;
                foreach (var r in rocks) brute |= ObstacleHitRule.IsHit(x, z, x1, z1, 0.5f, ShipRadius, r);
                Assert.AreEqual(brute, field.FirstHit(x, z, x1, z1, 0.5f, ShipRadius) >= 0, $"({x},{z})→({x1},{z1})");
            }
        }

        [Test]
        public void EmptyField_NeverHits()
        {
            Assert.AreEqual(-1, new ObstacleField(new RockSpec[0]).FirstHit(0f, 0f, 0f, 100f, 0f, ShipRadius));
        }
    }
}
