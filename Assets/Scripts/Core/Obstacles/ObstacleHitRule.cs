using System;

namespace ToTheStars.Core.Obstacles
{
    /// <summary>
    /// Zderzenie statku ze skałą. Sprawdzamy cały odcinek ruchu w poziomie z poprzedniego do bieżącego kroku
    /// (przy dużej prędkości statek nie „przeskoczy” przez skałę między krokami) i wysokość spodu statku
    /// (przeskok nad skałą nie jest zderzeniem).
    /// </summary>
    public static class ObstacleHitRule
    {
        public static bool IsHit(float x0, float z0, float x1, float z1, float shipBottomY, float shipRadius, RockSpec rock)
        {
            if (shipBottomY >= rock.TopY) return false;
            float reach = rock.Radius + shipRadius;
            return DistanceSqToSegment(rock.X, rock.Z, x0, z0, x1, z1) < reach * reach;
        }

        static float DistanceSqToSegment(float px, float pz, float ax, float az, float bx, float bz)
        {
            float abx = bx - ax, abz = bz - az;
            float lengthSq = abx * abx + abz * abz;
            float t = lengthSq > 1e-12f ? ((px - ax) * abx + (pz - az) * abz) / lengthSq : 0f;
            t = Math.Min(Math.Max(t, 0f), 1f);
            float cx = ax + abx * t - px, cz = az + abz * t - pz;
            return cx * cx + cz * cz;
        }
    }
}
