using ToTheStars.Core.Obstacles;

namespace ToTheStars.Core.Player
{
    /// <summary>Wynik podglądu dasha: gdzie statek się pojawi i czy tuż potem uderzy w przeszkodę.</summary>
    public readonly struct DashPrediction
    {
        public readonly PlayerState End;
        public readonly bool Blocked;

        public DashPrediction(PlayerState end, bool blocked)
        {
            End = end;
            Blocked = blocked;
        }
    }

    /// <summary>
    /// Podgląd dasha (hologramy). Dash to natychmiastowy teleport w bok — miejsce docelowe liczy ten sam model ruchu,
    /// co gra (<see cref="PlayerMotionModel.ApplyEvents"/>), więc zawsze zgadza się z prawdziwym teleportem (krawędź toru, teren, lot).
    /// Cooldown jest pomijany. „Zablokowany” = statek w miejscu docelowym zderzy się z przeszkodą w ciągu <see cref="LookAhead"/> s
    /// (przeszkody po drodze nie mają znaczenia; ruchome — sprawdzane w czasie, w którym statek tam będzie).
    /// </summary>
    public static class DashPredictor
    {
        /// <summary>Jak daleko w przód (w czasie) sprawdzamy przeszkody za miejscem docelowym [s].</summary>
        public const float LookAhead = 0.15f;
        public const int Segments = 6;

        /// <param name="time">Czas symulacji w chwili teleportu (dla przeszkód ruchomych).</param>
        /// <param name="obstacles">Przeszkody (null = bez sprawdzania).</param>
        public static DashPrediction Predict(PlayerMotionModel model, PlayerState state, int direction, float time,
            ObstacleField obstacles, ObstacleSettings ship)
        {
            var end = model.ApplyEvents(state.WithDashCooldown(0f), new PlayerInput(0f, false, direction));
            if (obstacles == null || ship == null) return new DashPrediction(end, false);

            // tak jak w grze: po teleporcie statek leci dalej prosto (bez skrętu); sprawdzamy zderzenia od miejsca docelowego
            float dt = LookAhead / Segments;
            var s = end;
            for (int i = 0; i < Segments; i++)
            {
                var next = model.Step(s, new PlayerInput(0f), dt);
                var sweep = new ShipSweep(s.X, s.Z, next.X, next.Z, next.Y + ship.shipClearance, ship.shipHeight,
                    ship.shipDepth, time + (i + 1) * dt, ship.shipRadius);
                if (obstacles.FirstHit(sweep) >= 0) return new DashPrediction(end, true);
                s = next;
            }
            return new DashPrediction(end, false);
        }
    }
}
