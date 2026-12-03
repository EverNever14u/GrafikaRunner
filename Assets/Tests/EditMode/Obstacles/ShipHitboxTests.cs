using NUnit.Framework;
using ToTheStars.Core.Obstacles;

namespace ToTheStars.Tests.EditMode.Obstacles
{
    /// <summary>
    /// Kolizja statku (Etap 10b): szeroka jak statek, ale bardzo płytka i niska — otarcia przodem/tyłem i o wierzch przeszkody
    /// wybaczane (zręcznościowo), a unik w bok wymaga zmieszczenia całej szerokości.
    /// </summary>
    public class ShipHitboxTests
    {
        const float HalfWidth = 1.1f, Depth = 0.15f;

        static ShipSweep Ship(float x0, float z0, float x1, float z1, float bottom = 0.5f, float height = 0.2f) =>
            new ShipSweep(x0, z0, x1, z1, bottom, height, Depth, 0f, HalfWidth);

        // okrągła skała r = 2 w (0, 100), wysoka na 3 m
        static readonly ObstacleField Field = new ObstacleField(new[] { new RockSpec(0f, 100f, 0f, 2f, 3f, 0, 0f) });

        [Test]
        public void Width_IsKept_SideGrazeStillHits()
        {
            // środek statku 3 m obok osi skały: 3 − 2 = 1 m < półszerokość 1.1 → bok statku zahacza
            Assert.GreaterOrEqual(Field.FirstHit(Ship(3f, 90f, 3f, 110f)), 0, "the full ship width collides");
            Assert.Less(Field.FirstHit(Ship(3.2f, 90f, 3.2f, 110f)), 0, "clear when the whole width passes");
        }

        [Test]
        public void Depth_IsTiny_NoseStopsJustShortOfTheRock()
        {
            // przód skały na z = 98; statek kończy krok 0.5 m przed nią — stary promień 1.1 by trafił, płytki kadłub nie
            Assert.Less(Field.FirstHit(Ship(0f, 90f, 0f, 97.5f)), 0, "shallow hitbox — no hit from the nose radius");
            var oldRound = new ShipSweep(0f, 90f, 0f, 97.5f, 0.5f, 0.2f, HalfWidth, 0f);
            Assert.GreaterOrEqual(Field.FirstHit(oldRound), 0, "the old round hitbox would have hit");
            Assert.GreaterOrEqual(Field.FirstHit(Ship(0f, 90f, 0f, 98.2f)), 0, "touching the rock still crashes");
        }

        [Test]
        public void Height_IsTiny_DroneJustAboveThePlateMisses()
        {
            // dron (blok) bez dryfu, spód na 5 − 1.6 = 3.4 m; płytka statku od 3.0 do 3.2 m przelatuje pod nim
            var drone = new DroneSpec(200f, 0f, 5f, 0f, 0f, 3f, 0f, 1.6f);
            var field = new ObstacleField(new RockSpec[0], new[] { drone });
            Assert.Less(field.FirstHit(Ship(0f, 190f, 0f, 210f, bottom: 3.0f)), 0, "thin plate passes under the block");
            Assert.GreaterOrEqual(field.FirstHit(Ship(0f, 190f, 0f, 210f, bottom: 3.3f)), 0, "plate inside the block crashes");
        }

        [Test]
        public void DefaultSettings_WideButShallowAndLow()
        {
            var s = new ObstacleSettings();
            Assert.AreEqual(1.1f, s.shipRadius, 1e-4f, "half-width unchanged");
            Assert.LessOrEqual(s.shipDepth, 0.2f, "very shallow");
            Assert.LessOrEqual(s.shipHeight, 0.25f, "very low");
            // płytka w połowie dawnego kadłuba (0.3 + 0.9/2) — tak samo wybaczająca od góry i od dołu
            Assert.AreEqual(0.75f, s.shipClearance + 0.5f * s.shipHeight, 0.02f);
        }
    }
}
