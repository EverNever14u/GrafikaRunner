using System;

namespace ToTheStars.Core.Obstacles
{
    /// <summary>
    /// Zderzenie statku ze skałą. Sprawdzamy cały odcinek ruchu w poziomie z poprzedniego do bieżącego kroku
    /// (przy dużej prędkości statek nie „przeskoczy” przez skałę między krokami) i wysokość spodu statku
    /// (przeskok nad skałą nie jest zderzeniem). Skała jest elipsą; statek (okrąg) jest „doliczany” do jej półosi.
    /// </summary>
    public static class ObstacleHitRule
    {
        public static bool IsHit(float x0, float z0, float x1, float z1, float shipBottomY, float shipRadius, RockSpec rock) =>
            IsHitEllipse(x0, z0, x1, z1, shipBottomY, shipRadius, rock.X, rock.Z, rock.Radius, rock.RadiusZ, rock.TopY);

        public static bool IsHitEllipse(float x0, float z0, float x1, float z1, float shipBottomY, float shipRadius,
            float cx, float cz, float radiusX, float radiusZ, float topY)
        {
            if (shipBottomY >= topY) return false;
            float ex = radiusX + shipRadius, ez = radiusZ + shipRadius;
            // w przestrzeni, w której elipsa jest kołem jednostkowym
            return Geometry.DistanceSqToSegment(0f, 0f, (x0 - cx) / ex, (z0 - cz) / ez, (x1 - cx) / ex, (z1 - cz) / ez) < 1f;
        }
    }
}
