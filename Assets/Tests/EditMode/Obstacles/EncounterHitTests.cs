using NUnit.Framework;
using ToTheStars.Core.Obstacles;

namespace ToTheStars.Tests.EditMode.Obstacles
{
    public class EncounterHitTests
    {
        const float ShipRadius = 1f;
        const float ShipHeight = 0.9f;

        static ShipSweep Sweep(float x0, float z0, float x1, float z1, float bottom, float time = 0f) =>
            new ShipSweep(x0, z0, x1, z1, bottom, ShipHeight, ShipRadius, time);

        // ---------- szeroka (eliptyczna) skała ----------

        static readonly RockSpec WideRock = new RockSpec(0f, 100f, 0f, radius: 6f, height: 3f, variant: 0, yaw: 0f, radiusZ: 2f);

        [Test]
        public void WideRock_HitAlongItsWidth_MissedBeyondIt()
        {
            Assert.IsTrue(WideRock.IsHit(Sweep(5.5f, 95f, 5.5f, 105f, 0.3f)), "inside the long axis");
            Assert.IsFalse(WideRock.IsHit(Sweep(7.2f, 95f, 7.2f, 105f, 0.3f)), "beyond the long axis + ship");
        }

        [Test]
        public void WideRock_IsShortAlongTrack()
        {
            Assert.IsTrue(WideRock.IsHit(Sweep(0f, 97.2f, 0f, 97.3f, 0.3f)), "within radiusZ + ship");
            Assert.IsFalse(WideRock.IsHit(Sweep(0f, 96.5f, 0f, 96.6f, 0.3f)), "in front of it");
            Assert.AreEqual(98f, WideRock.MinZ, 1e-4f);
            Assert.AreEqual(102f, WideRock.MaxZ, 1e-4f);
        }

        [Test]
        public void Rock_JumpingOver_IsNotHit()
        {
            Assert.IsFalse(WideRock.IsHit(Sweep(0f, 95f, 0f, 105f, 3.2f)));
        }

        // ---------- dron ----------

        static readonly DroneSpec Drone = new DroneSpec(z: 200f, centerX: 0f, baseAltitude: 5f, driftX: 3f, driftY: 0.4f,
            period: 4f, phase: 0f, radius: 0.9f);

        [Test]
        public void Drone_Drifts_Deterministically()
        {
            Assert.AreEqual(0f, Drone.XAt(0f), 1e-4f);
            Assert.AreEqual(3f, Drone.XAt(1f), 1e-4f, "quarter period → max drift");
            Assert.AreEqual(Drone.XAt(1.3f), Drone.XAt(1.3f + 4f), 1e-4f, "periodic");
            Assert.AreEqual(5f, Drone.YAt(0f), 1e-4f);
        }

        [Test]
        public void Drone_GroundedShip_PassesUnder()
        {
            Assert.IsFalse(Drone.IsHit(Sweep(0f, 195f, 0f, 205f, 0.3f)));
        }

        [Test]
        public void Drone_FlyingShipAtItsHeight_IsHit()
        {
            Assert.IsTrue(Drone.IsHit(Sweep(0f, 195f, 0f, 205f, 4.6f)));
        }

        [Test]
        public void Drone_FlyingAboveIt_IsNotHit()
        {
            Assert.IsFalse(Drone.IsHit(Sweep(0f, 195f, 0f, 205f, 6.5f)));
        }

        [Test]
        public void Drone_HitUsesPositionAtSweepTime()
        {
            // w t = 1 s dron jest przesunięty o 3 m w prawo
            Assert.IsFalse(Drone.IsHit(Sweep(0f, 195f, 0f, 205f, 4.6f, time: 1f)) &&
                           !Drone.IsHit(Sweep(3f, 195f, 3f, 205f, 4.6f, time: 1f)));
            Assert.IsTrue(Drone.IsHit(Sweep(3f, 195f, 3f, 205f, 4.6f, time: 1f)));
            Assert.IsFalse(Drone.IsHit(Sweep(-2.5f, 195f, -2.5f, 205f, 4.6f, time: 1f)));
        }

        // ---------- crawler ----------

        static readonly CrawlerSpec Crawler = new CrawlerSpec(z: 300f, centerX: 0f, amplitude: 10f, period: 4f, phase: 0f,
            radius: 1.6f, height: 1.5f, baseY: 0f);

        [Test]
        public void Crawler_Patrols_LeftRight()
        {
            Assert.AreEqual(0f, Crawler.XAt(0f), 1e-4f);
            Assert.AreEqual(10f, Crawler.XAt(1f), 1e-4f);
            Assert.AreEqual(-10f, Crawler.XAt(3f), 1e-4f);
        }

        [Test]
        public void Crawler_HitOnlyWhereItIsAtThatTime()
        {
            Assert.IsTrue(Crawler.IsHit(Sweep(10f, 295f, 10f, 305f, 0.3f, time: 1f)));
            Assert.IsFalse(Crawler.IsHit(Sweep(10f, 295f, 10f, 305f, 0.3f, time: 3f)));
        }

        [Test]
        public void Crawler_JumpingOver_IsNotHit()
        {
            Assert.IsFalse(Crawler.IsHit(Sweep(0f, 295f, 0f, 305f, 1.7f, time: 0f)));
        }

        // ---------- pole przeszkód różnych typów ----------

        [Test]
        public void Field_FindsHitsAcrossTypes()
        {
            var field = new ObstacleField(new[] { WideRock }, new[] { Drone }, new[] { Crawler });

            Assert.AreEqual(3, field.Count);
            Assert.AreEqual(0, field.FirstHit(Sweep(0f, 95f, 0f, 99f, 0.3f)));
            Assert.AreEqual(1, field.FirstHit(Sweep(0f, 195f, 0f, 205f, 4.6f)));
            Assert.AreEqual(2, field.FirstHit(Sweep(0f, 295f, 0f, 305f, 0.3f)));
            Assert.AreEqual(-1, field.FirstHit(Sweep(20f, 0f, 20f, 400f, 0.3f, time: 1.5f)));
        }
    }
}
