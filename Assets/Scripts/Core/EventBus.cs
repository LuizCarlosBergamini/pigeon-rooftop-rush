using System;

namespace PigeonRush
{
    public enum GameState { Calibration, Playing, Paused, GameOver }

    public enum PowerupType { None, Shield, SuperGlider, GoldenFeather, MagneticCrumbs }

    public enum WindKind { Updraft, Tailwind, Turbulence }

    /// <summary>
    /// Barramento de eventos (padrão Observer) que desacopla a jogabilidade da UI.
    /// Os sistemas publicam eventos aqui e a HUD apenas escuta.
    /// </summary>
    public static class EventBus
    {
        public static event Action<GameState> GameStateChanged;
        public static event Action<int> ScoreChanged;
        public static event Action<float> DistanceChanged;
        public static event Action<float, float> EnergyChanged;
        public static event Action<string> ZoneChanged;
        public static event Action<PowerupType, float> PowerupChanged;
        public static event Action<string> PlayerHit;
        public static event Action FoodCollected;
        public static event Action<string> Toast;

        public static void RaiseGameState(GameState state) => GameStateChanged?.Invoke(state);
        public static void RaiseScore(int score) => ScoreChanged?.Invoke(score);
        public static void RaiseDistance(float meters) => DistanceChanged?.Invoke(meters);
        public static void RaiseEnergy(float current, float max) => EnergyChanged?.Invoke(current, max);
        public static void RaiseZone(string zoneName) => ZoneChanged?.Invoke(zoneName);
        public static void RaisePowerup(PowerupType type, float remaining) => PowerupChanged?.Invoke(type, remaining);
        public static void RaisePlayerHit(string obstacle) => PlayerHit?.Invoke(obstacle);
        public static void RaiseFoodCollected() => FoodCollected?.Invoke();
        public static void RaiseToast(string message) => Toast?.Invoke(message);

        /// <summary>Remove todos os ouvintes (usado ao recarregar a cena e nos testes).</summary>
        public static void ClearAll()
        {
            GameStateChanged = null;
            ScoreChanged = null;
            DistanceChanged = null;
            EnergyChanged = null;
            ZoneChanged = null;
            PowerupChanged = null;
            PlayerHit = null;
            FoodCollected = null;
            Toast = null;
        }
    }
}
