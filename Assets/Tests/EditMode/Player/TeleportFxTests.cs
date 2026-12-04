using NUnit.Framework;
using ToTheStars.Core.Player;
using UnityEngine;

namespace ToTheStars.Tests.EditMode.Player
{
    public class TeleportFxTests
    {
        [Test]
        public void Afterimage_StartsVisible_FadesOut_AndIsGoneAfterItsDuration()
        {
            Assert.AreEqual(0.5f, TeleportFx.AfterimageAlpha(0f, 0.35f, 0.5f), 1e-5f);
            float mid = TeleportFx.AfterimageAlpha(0.175f, 0.35f, 0.5f);
            Assert.That(mid, Is.GreaterThan(0f).And.LessThan(0.25f), "fades quickly (ease-out)");
            Assert.AreEqual(0f, TeleportFx.AfterimageAlpha(0.35f, 0.35f, 0.5f), 1e-5f);
            Assert.AreEqual(0f, TeleportFx.AfterimageAlpha(1f, 0.35f, 0.5f));
        }

        [Test]
        public void Afterimage_GrowsSlightly_AsItDissolves()
        {
            Assert.AreEqual(1f, TeleportFx.AfterimageScale(0f, 0.35f), 1e-5f);
            Assert.Greater(TeleportFx.AfterimageScale(0.35f, 0.35f), 1.05f);
            Assert.Less(TeleportFx.AfterimageScale(0.35f, 0.35f), 1.3f, "subtle, not a balloon");
        }

        [Test]
        public void Streak_FillsThePath_BetweenDepartureAndArrival()
        {
            var from = new Vector3(0f, 1f, 10f);
            var to = new Vector3(6.6f, 1f, 10.5f);
            var points = TeleportFx.StreakPoints(from, to, 0.4f);

            Assert.GreaterOrEqual(points.Length, 15, "dense enough to read as a line");
            foreach (var p in points)
            {
                Assert.That(p.x, Is.InRange(0f, 6.6f));
                Assert.AreEqual(1f, p.y, 1e-4f);
            }
            Assert.Less(Vector3.Distance(points[0], from), 0.5f);
            Assert.Less(Vector3.Distance(points[points.Length - 1], to), 0.5f);
        }

        [Test]
        public void Streak_IsEmpty_ForNoMovement()
        {
            Assert.AreEqual(0, TeleportFx.StreakPoints(Vector3.one, Vector3.one, 0.4f).Length);
        }

        [Test]
        public void DepartureSparks_BurstOutwards_FromTheShip()
        {
            var center = new Vector3(3f, 2f, 50f);
            var sparks = TeleportFx.Sparks(center, 40, 1.2f, 0.4f, seed: 7, inward: false);

            Assert.AreEqual(40, sparks.Length);
            foreach (var s in sparks)
            {
                Assert.LessOrEqual(Vector3.Distance(s.Position, center), 1.2f + 1e-4f, "start on the ship");
                Assert.Greater(Vector3.Dot(s.Velocity, s.Position - center), 0f, "fly away from the centre");
            }
        }

        [Test]
        public void ArrivalSparks_Converge_OnTheArrivalPoint()
        {
            var center = new Vector3(-3f, 2f, 50f);
            const float lifetime = 0.3f;
            var sparks = TeleportFx.Sparks(center, 30, 2f, lifetime, seed: 3, inward: true);

            foreach (var s in sparks)
            {
                Assert.Greater(Vector3.Distance(s.Position, center), 0.5f, "start around the target");
                Assert.Less(Vector3.Distance(s.Position + s.Velocity * lifetime, center), 1e-3f, "meet in the middle when they die");
            }
        }

        [Test]
        public void Sparks_AreDeterministic_ForASeed()
        {
            var a = TeleportFx.Sparks(Vector3.zero, 10, 1f, 0.3f, 5, false);
            var b = TeleportFx.Sparks(Vector3.zero, 10, 1f, 0.3f, 5, false);
            for (int i = 0; i < a.Length; i++) Assert.AreEqual(a[i].Position, b[i].Position);
        }
    }
}
