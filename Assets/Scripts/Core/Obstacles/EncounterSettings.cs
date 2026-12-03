using System;
using UnityEngine;

namespace ToTheStars.Core.Obstacles
{
    public enum SectionType
    {
        Calm,
        RockField,
        DroneZone,
        CrawlerCanyon,
        Mixed
    }

    /// <summary>Mnożniki zawartości sekcji danego typu (0 = brak danego zagrożenia).</summary>
    [Serializable]
    public class SectionMix
    {
        public float rocks;
        [Tooltip("Oczekiwana liczba ścian skalnych w sekcji.")]
        public float walls;
        public float drones;
        public float crawlers;

        public SectionMix() { }

        public SectionMix(float rocks, float walls, float drones, float crawlers)
        {
            this.rocks = rocks; this.walls = walls; this.drones = drones; this.crawlers = crawlers;
        }
    }

    /// <summary>Wagi losowania typów sekcji (interpolowane między startem a końcem trasy).</summary>
    [Serializable]
    public class SectionWeights
    {
        public float calm, rockField, droneZone, crawlerCanyon, mixed;

        public SectionWeights() { }

        public SectionWeights(float calm, float rockField, float droneZone, float crawlerCanyon, float mixed)
        {
            this.calm = calm; this.rockField = rockField; this.droneZone = droneZone;
            this.crawlerCanyon = crawlerCanyon; this.mixed = mixed;
        }

        public float Get(SectionType type) => type switch
        {
            SectionType.Calm => calm,
            SectionType.RockField => rockField,
            SectionType.DroneZone => droneZone,
            SectionType.CrawlerCanyon => crawlerCanyon,
            _ => mixed
        };
    }

    [Serializable]
    public class SectionSettings
    {
        [Tooltip("Długość pierwszej (spokojnej) sekcji — krótka rozgrzewka, potem od razu akcja [m].")]
        public float firstSectionLength = 150f;
        public float sectionLengthMin = 250f;
        public float sectionLengthMax = 450f;
        [Tooltip("Wagi typów sekcji na początku trasy.")]
        public SectionWeights weightsAtStart = new SectionWeights(0.4f, 3f, 2.5f, 2.5f, 1.5f);
        [Tooltip("Wagi typów sekcji na końcu trasy (pomiędzy — interpolacja wg postępu).")]
        public SectionWeights weightsAtEnd = new SectionWeights(0.1f, 2f, 2.5f, 2.5f, 5f);

        [Header("Zawartość sekcji")]
        public SectionMix calm = new SectionMix(0.4f, 0f, 0f, 0f);
        public SectionMix rockField = new SectionMix(1.2f, 1.5f, 0f, 0f);
        public SectionMix droneZone = new SectionMix(0.5f, 0f, 1f, 0f);
        public SectionMix crawlerCanyon = new SectionMix(0.5f, 0f, 0f, 1f);
        public SectionMix mixed = new SectionMix(0.7f, 0.6f, 0.7f, 0.7f);

        public SectionMix MixFor(SectionType type) => type switch
        {
            SectionType.Calm => calm,
            SectionType.RockField => rockField,
            SectionType.DroneZone => droneZone,
            SectionType.CrawlerCanyon => crawlerCanyon,
            _ => mixed
        };

        public float WeightAt(SectionType type, float progress)
        {
            float t = Math.Min(Math.Max(progress, 0f), 1f);
            return weightsAtStart.Get(type) + (weightsAtEnd.Get(type) - weightsAtStart.Get(type)) * t;
        }
    }

    [Serializable]
    public class WallSettings
    {
        [Tooltip("Szerokość przerwy w ścianie [m] (co najmniej minPassGap).")]
        public float gapWidth = 12f;
        [Tooltip("Liczba przerw w ścianie — po jednej w każdym pasie toru (2 = zawsze jest przerwa w zasięgu skrętu).")]
        [Min(1)] public int gapCount = 2;
        [Tooltip("Losowe przesunięcie przerwy w jej pasie (0 = na środku pasa, 1 = do krawędzi pasa).")]
        [Range(0f, 1f)] public float gapJitter = 0.6f;
        public float pieceRadiusMin = 4f;
        public float pieceRadiusMax = 7f;
        public float radiusZMin = 2f;
        public float radiusZMax = 3.2f;
        public float heightMin = 3.5f;
        public float heightMax = 5.5f;
        [Tooltip("Pas bez innych przeszkód przed i za ścianą [m].")]
        public float clearance = 25f;
        public float maxSlope = 0.3f;
        [Tooltip("Ściana nie może stać bliżej niż tyle metrów za grzbietem nieomijalnej wydmy (byłaby niewidoczna do ostatniej chwili).")]
        public float minDistanceAfterRidge = 45f;
    }

    [Serializable]
    public class DroneSettings
    {
        [Tooltip("Drony na 100 m sekcji (przy mnożniku sekcji = 1) — na początku i na końcu trasy.")]
        public float per100mStart = 2.2f;
        public float per100mEnd = 6f;
        [Tooltip("Promień zderzenia [m].")]
        public float radius = 1.6f;
        [Tooltip("Model jest o tyle większy od strefy zderzenia (zderzenie mniejsze niż model).")]
        public float visualScale = 1.5f;
        [Tooltip("Wysokość spodu drona nad najwyższym terenem pod nim [m] — powyżej statku jadącego po ziemi, w zasięgu skoku.")]
        public float altitudeMin = 3.2f;
        public float altitudeMax = 5.5f;
        public float driftX = 3f;
        public float driftY = 0.4f;
        public float periodMin = 2f;
        public float periodMax = 4f;
        public float minSpacing = 14f;
        [Tooltip("Długość bloku wiszącego pod dronem [m] — razem z liną i dronem tworzy wysoką kolumnę, nad którą nie da się przeskoczyć (0 = sam dron).")]
        public float blockLength = 14f;
        [Tooltip("Długość liny między blokiem a dronem [m] (lina też jest częścią strefy zderzenia).")]
        public float cableLength = 2.5f;

        [Header("Drony na torze lotu (za wydmą, przez którą statek przeskakuje)")]
        [Tooltip("Skok przewidujemy dla dwóch prędkości (ułamki prędkości docelowej): dron stoi w części lotu wspólnej dla obu, " +
                 "więc trafia w niego i wolniejszy (np. po uderzeniu w zbocze), i szybszy statek.")]
        [Range(0.5f, 1f)] public float flightSpeedMin = 0.8f;
        [Range(0.5f, 1.2f)] public float flightSpeedMax = 1f;
        [Tooltip("Szansa, że dron „nad wydmą” trafi za grzbiet (nieomijalny — przeskakuje go każdy), a nie za pojedynczą wydmę.")]
        [Range(0f, 1f)] public float ridgeShare = 0.8f;
        [Tooltip("O ile płytka zderzenia statku wchodzi w kolumnę drona od spodu [m] — min i max.")]
        public float flightOverlapMin = 0.5f;
        public float flightOverlapMax = 2f;
        [Tooltip("Spód drona na torze lotu co najmniej tyle nad terenem [m] — da się zanurkować pod niego.")]
        public float flightGroundClearance = 2f;

        /// <summary>Wysokość kolumny zderzenia: blok + lina + dron.</summary>
        public float ColumnHeight => blockLength > 0f ? blockLength + cableLength + radius : 2f * radius;
    }

    [Serializable]
    public class CrawlerSettings
    {
        public float per100mStart = 1.8f;
        public float per100mEnd = 5f;
        [Tooltip("Promień zderzenia [m].")]
        public float radius = 2f;
        [Tooltip("Wysokość strefy zderzenia [m].")]
        public float height = 1.8f;
        [Tooltip("Model jest o tyle większy od strefy zderzenia (zderzenie mniejsze niż model).")]
        public float visualScale = 1.5f;
        public float amplitudeMin = 8f;
        public float amplitudeMax = 20f;
        public float periodMin = 2.5f;
        public float periodMax = 5f;
        [Tooltip("Minimalny odstęp między crawlerami wzdłuż toru [m] (jeden crawler w danym miejscu → przejazd zawsze istnieje).")]
        public float minSpacingZ = 22f;
        [Tooltip("Odstęp crawlera od skał wzdłuż toru [m].")]
        public float rockClearance = 4f;
        public float maxSlope = 0.3f;
    }

    /// <summary>Sekcje tematyczne i nowe przeszkody (ściany, drony, crawlery).</summary>
    [Serializable]
    public class EncounterSettings
    {
        public SectionSettings sections = new SectionSettings();
        public WallSettings walls = new WallSettings();
        public DroneSettings drones = new DroneSettings();
        public CrawlerSettings crawlers = new CrawlerSettings();

        public void Validate(float trackHalfWidth, ObstacleSettings rocks)
        {
            Require(sections.sectionLengthMin > 0f && sections.sectionLengthMin <= sections.sectionLengthMax, "invalid section lengths");
            Require(walls.gapWidth >= rocks.minPassGap, "wall gap must be at least minPassGap");
            Require(walls.gapCount >= 1 && walls.gapCount * (walls.gapWidth + 2f * walls.pieceRadiusMin) <= 2f * trackHalfWidth,
                "too many wall gaps for the track width");
            Require(walls.pieceRadiusMin > 0f && walls.pieceRadiusMin <= walls.pieceRadiusMax, "invalid wall piece radius");
            Require(walls.heightMin > 0f && walls.heightMin <= walls.heightMax && walls.radiusZMin > 0f && walls.radiusZMin <= walls.radiusZMax,
                "invalid wall sizes");
            Require(drones.radius > 0f && drones.altitudeMin <= drones.altitudeMax && drones.periodMin > 0f && drones.periodMin <= drones.periodMax,
                "invalid drone settings");
            Require(drones.altitudeMin - drones.driftY > rocks.shipClearance + rocks.shipHeight + 0.5f,
                "drones must fly above a ship riding on the ground (altitudeMin − driftY > shipClearance + shipHeight + 0.5)");
            Require(drones.driftX + drones.radius < trackHalfWidth, "drone drift is wider than the track");
            Require(drones.flightOverlapMin >= 0f && drones.flightOverlapMin <= drones.flightOverlapMax, "invalid drone flight overlap");
            Require(drones.flightSpeedMin > 0f && drones.flightSpeedMin <= drones.flightSpeedMax, "invalid drone flight speeds");
            Require(drones.flightGroundClearance > rocks.shipClearance + rocks.shipHeight + 0.5f,
                "drones in the flight path must leave room to dive under (flightGroundClearance > shipClearance + shipHeight + 0.5)");
            Require(crawlers.radius > 0f && crawlers.height > 0f && crawlers.amplitudeMin >= 0f && crawlers.amplitudeMin <= crawlers.amplitudeMax,
                "invalid crawler settings");
            Require(crawlers.amplitudeMax + crawlers.radius <= trackHalfWidth, "crawler patrol is wider than the track");
            Require(2f * crawlers.radius + rocks.minPassGap <= 2f * trackHalfWidth, "track too narrow for a crawler plus minPassGap");
            Require(crawlers.periodMin > 0f && crawlers.periodMin <= crawlers.periodMax && crawlers.minSpacingZ > 2f * crawlers.radius,
                "invalid crawler timing / spacing");
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new ArgumentException($"{nameof(EncounterSettings)}: {message}");
        }
    }
}
