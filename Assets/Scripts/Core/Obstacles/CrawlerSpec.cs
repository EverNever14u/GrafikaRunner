using System;

namespace ToTheStars.Core.Obstacles
{
    /// <summary>Crawler — ruchomy przeciwnik na ziemi, patroluje prawo–lewo (wahadło w czasie). Można go przeskoczyć.</summary>
    public readonly struct CrawlerSpec : IObstacle
    {
        public readonly float Z;
        public readonly float CenterX;
        public readonly float Amplitude;
        public readonly float Period;
        public readonly float Phase;
        public readonly float Radius;
        public readonly float Height;
        /// <summary>Wysokość terenu w pasie patrolu (pas jest wybierany na płaskim terenie).</summary>
        public readonly float BaseY;

        public float MinZ => Z - Radius;
        public float MaxZ => Z + Radius;
        public float TopY => BaseY + Height;

        public CrawlerSpec(float z, float centerX, float amplitude, float period, float phase, float radius, float height, float baseY)
        {
            Z = z; CenterX = centerX; Amplitude = amplitude; Period = period; Phase = phase;
            Radius = radius; Height = height; BaseY = baseY;
        }

        public float XAt(float time)
        {
            float omega = Period > 0f ? 2f * (float)Math.PI / Period : 0f;
            return CenterX + Amplitude * (float)Math.Sin(omega * time + Phase);
        }

        public bool IsHit(in ShipSweep s)
        {
            if (s.BottomY >= TopY) return false;
            float reach = Radius + s.Radius;
            return Geometry.DistanceSqToSegment(XAt(s.Time), Z, s.X0, s.Z0, s.X1, s.Z1) < reach * reach;
        }
    }
}
