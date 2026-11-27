using UnityEngine;

namespace PigeonRush
{
    /// <summary>
    /// Pontuação: 1 ponto por metro voado + 10 por migalha.
    /// A Pena Dourada dobra tudo enquanto está ativa. O recorde fica em PlayerPrefs.
    /// </summary>
    public class ScoreManager : MonoBehaviour
    {
        public const string HighScoreKey = "PRR_HighScore";

        [SerializeField] private PigeonFlightController pigeon;
        [SerializeField] private PowerupManager powerups;
        public int pointsPerFood = 10;

        private float score;
        private float lastDistance;
        private int lastRaisedScore = -1;

        public int Score => Mathf.FloorToInt(score);
        public int FoodCollected { get; private set; }
        public float Distance => pigeon != null ? pigeon.DistanceTravelled : 0f;
        public int HighScore => PlayerPrefs.GetInt(HighScoreKey, 0);
        public bool IsNewRecord { get; private set; }

        public int Multiplier => powerups != null && powerups.IsActive(PowerupType.GoldenFeather) ? 2 : 1;

        private void Awake()
        {
            if (pigeon == null) pigeon = FindAnyObjectByType<PigeonFlightController>();
            if (powerups == null) powerups = FindAnyObjectByType<PowerupManager>();
        }

        private void Start()
        {
            lastDistance = Distance;
            EventBus.RaiseScore(0);
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            float d = Distance;
            float delta = Mathf.Max(0f, d - lastDistance);
            lastDistance = d;
            AddPoints(delta * Multiplier);
            EventBus.RaiseDistance(d);
        }

        public void AddFood()
        {
            FoodCollected++;
            AddPoints(pointsPerFood * Multiplier);
        }

        public void AddPoints(float points)
        {
            score += Mathf.Max(0f, points);
            if (Score != lastRaisedScore)
            {
                lastRaisedScore = Score;
                EventBus.RaiseScore(Score);
            }
        }

        /// <summary>Salva o recorde se a pontuação atual for maior.</summary>
        public void CommitHighScore()
        {
            if (Score > HighScore)
            {
                IsNewRecord = true;
                PlayerPrefs.SetInt(HighScoreKey, Score);
                PlayerPrefs.Save();
            }
        }
    }
}
