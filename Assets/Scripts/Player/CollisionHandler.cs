using UnityEngine;

namespace PigeonRush
{
    /// <summary>
    /// Trata os gatilhos que o pombo atravessa: obstáculos, comida e power-ups.
    /// (Evolução do ObstacleBehaviour da Aula 3, agora com escudo e haptics.)
    /// </summary>
    [RequireComponent(typeof(PigeonFlightController))]
    public class CollisionHandler : MonoBehaviour
    {
        [SerializeField] private PigeonFlightController flight;
        [SerializeField] private PowerupManager powerups;
        [SerializeField] private ScoreManager score;
        [Tooltip("Tempo de invulnerabilidade após o escudo absorver um impacto.")]
        [SerializeField] private float invulnerableAfterShield = 1f;

        private float invulnerableUntil;

        private void Awake()
        {
            if (flight == null) flight = GetComponent<PigeonFlightController>();
            if (powerups == null) powerups = FindAnyObjectByType<PowerupManager>();
            if (score == null) score = FindAnyObjectByType<ScoreManager>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (flight.IsCrashed) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            var obstacle = other.GetComponentInParent<ObstacleBehaviour>();
            if (obstacle != null)
            {
                HitObstacle(obstacle);
                return;
            }

            var collectible = other.GetComponentInParent<Collectible>();
            if (collectible != null && collectible.isActiveAndEnabled)
            {
                Collect(collectible);
            }
        }

        public void HitObstacle(ObstacleBehaviour obstacle)
        {
            if (Time.time < invulnerableUntil) return;

            EventBus.RaisePlayerHit(obstacle.DisplayName);

            if (powerups != null && powerups.ConsumeShield())
            {
                invulnerableUntil = Time.time + invulnerableAfterShield;
                obstacle.Disarm();
                Haptics.Medium();
                EventBus.RaiseToast("O escudo te salvou de: " + obstacle.DisplayName);
                return;
            }

            flight.Crash("Bateu em: " + obstacle.DisplayName);
        }

        public void Collect(Collectible collectible)
        {
            switch (collectible.Kind)
            {
                case CollectibleKind.Food:
                    if (flight.Energy != null) flight.Energy.Restore(collectible.EnergyValue);
                    if (score != null) score.AddFood();
                    EventBus.RaiseFoodCollected();
                    Haptics.Light();
                    break;
                case CollectibleKind.Powerup:
                    if (powerups != null) powerups.Activate(collectible.Powerup);
                    Haptics.Medium();
                    break;
            }
            collectible.Consume();
        }
    }
}
