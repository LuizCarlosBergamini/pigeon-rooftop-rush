using UnityEngine;
using UnityEngine.UI;

namespace PigeonRush
{
    /// <summary>
    /// HUD de jogo: pontos, distância, energia, zona, power-ups, mensagens,
    /// pausa e tela de fim de voo. Apenas escuta o EventBus.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class HUD : MonoBehaviour
    {
        [SerializeField] private ScoreManager score;
        [SerializeField] private PowerupManager powerups;

        private GameObject hudRoot;
        private Text scoreText;
        private Text statsText;
        private Text bestText;
        private Text zoneText;
        private Text powerText;
        private Text toastText;
        private Image energyFill;
        private Text energyLabel;
        private GameObject pausePanel;
        private GameObject gameOverPanel;
        private Text gameOverReason;
        private Text gameOverScore;
        private float toastTimer;
        private float energyNormalized = 1f;

        private const float EnergyBarWidth = 520f;

        private void Awake()
        {
            if (score == null) score = FindAnyObjectByType<ScoreManager>();
            if (powerups == null) powerups = FindAnyObjectByType<PowerupManager>();
            UIKit.EnsureEventSystem();
            Build();
        }

        private void OnEnable()
        {
            EventBus.GameStateChanged += OnState;
            EventBus.ScoreChanged += OnScore;
            EventBus.EnergyChanged += OnEnergy;
            EventBus.ZoneChanged += OnZone;
            EventBus.Toast += OnToast;
            EventBus.FoodCollected += OnFood;
        }

        private void OnDisable()
        {
            EventBus.GameStateChanged -= OnState;
            EventBus.ScoreChanged -= OnScore;
            EventBus.EnergyChanged -= OnEnergy;
            EventBus.ZoneChanged -= OnZone;
            EventBus.Toast -= OnToast;
            EventBus.FoodCollected -= OnFood;
        }

        private void Build()
        {
            hudRoot = UIKit.Stretch("HUD", transform).gameObject;
            Transform t = hudRoot.transform;
            Vector2 topLeft = new Vector2(0f, 1f);
            Vector2 topCenter = new Vector2(0.5f, 1f);
            Vector2 topRight = new Vector2(1f, 1f);

            scoreText = UIKit.Text("Score", t, "0", 64, TextAnchor.UpperLeft, topLeft, topLeft, new Vector2(40f, -24f), new Vector2(700f, 80f));
            scoreText.fontStyle = FontStyle.Bold;
            statsText = UIKit.Text("Stats", t, "0 m", 34, TextAnchor.UpperLeft, topLeft, topLeft, new Vector2(42f, -100f), new Vector2(800f, 50f));
            bestText = UIKit.Text("Best", t, "", 28, TextAnchor.UpperLeft, topLeft, topLeft, new Vector2(42f, -145f), new Vector2(800f, 40f), new Color(1f, 1f, 1f, 0.75f));

            zoneText = UIKit.Text("Zone", t, "", 38, TextAnchor.UpperCenter, topCenter, topCenter, new Vector2(0f, -24f), new Vector2(900f, 50f));
            powerText = UIKit.Text("Powerups", t, "", 32, TextAnchor.UpperCenter, topCenter, topCenter, new Vector2(0f, -76f), new Vector2(1100f, 50f), UIKit.Accent);

            toastText = UIKit.Text("Toast", t, "", 46, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 140f));
            toastText.fontStyle = FontStyle.Bold;

            // Barra de energia
            Vector2 bottomLeft = new Vector2(0f, 0f);
            energyLabel = UIKit.Text("EnergyLabel", t, "ENERGIA", 30, TextAnchor.LowerLeft, bottomLeft, bottomLeft, new Vector2(42f, 84f), new Vector2(520f, 40f));
            UIKit.Image("EnergyBack", t, new Color(0f, 0f, 0f, 0.55f), bottomLeft, bottomLeft, new Vector2(40f, 36f), new Vector2(EnergyBarWidth + 8f, 44f));
            energyFill = UIKit.Image("EnergyFill", t, new Color(0.3f, 0.9f, 0.4f), bottomLeft, bottomLeft, new Vector2(44f, 40f), new Vector2(EnergyBarWidth, 36f));

            UIKit.Button("PauseButton", t, "II", topRight, new Vector2(-90f, -90f), new Vector2(120f, 120f), () => GameManager.Instance?.Pause(), new Color(0f, 0f, 0f, 0.45f), 54);

            // Pausa
            pausePanel = UIKit.FullPanel("PausePanel", transform, UIKit.Panel).gameObject;
            Vector2 c = new Vector2(0.5f, 0.5f);
            UIKit.Text("Title", pausePanel.transform, "Pausado", 80, TextAnchor.MiddleCenter, c, c, new Vector2(0f, 260f), new Vector2(1000f, 120f)).fontStyle = FontStyle.Bold;
            UIKit.Button("Resume", pausePanel.transform, "Continuar", c, new Vector2(0f, 90f), new Vector2(520f, 120f), () => GameManager.Instance?.Resume());
            UIKit.Button("Recalibrate", pausePanel.transform, "Recalibrar sensor", c, new Vector2(0f, -50f), new Vector2(520f, 120f), () => GameManager.Instance?.OpenCalibration());
            UIKit.Button("Restart", pausePanel.transform, "Reiniciar", c, new Vector2(0f, -190f), new Vector2(520f, 120f), () => GameManager.Instance?.Restart(true), new Color(0.6f, 0.25f, 0.2f, 0.95f));

            // Fim de voo
            gameOverPanel = UIKit.FullPanel("GameOverPanel", transform, UIKit.Panel).gameObject;
            UIKit.Text("Title", gameOverPanel.transform, "Fim de voo!", 90, TextAnchor.MiddleCenter, c, c, new Vector2(0f, 320f), new Vector2(1200f, 130f), UIKit.Accent).fontStyle = FontStyle.Bold;
            gameOverReason = UIKit.Text("Reason", gameOverPanel.transform, "", 42, TextAnchor.MiddleCenter, c, c, new Vector2(0f, 210f), new Vector2(1400f, 70f));
            gameOverScore = UIKit.Text("Score", gameOverPanel.transform, "", 46, TextAnchor.MiddleCenter, c, c, new Vector2(0f, 70f), new Vector2(1400f, 200f));
            UIKit.Button("Again", gameOverPanel.transform, "Voar de novo", c, new Vector2(-290f, -170f), new Vector2(520f, 130f), () => GameManager.Instance?.Restart(true), new Color(0.2f, 0.65f, 0.3f, 0.95f));
            UIKit.Button("Calibrate", gameOverPanel.transform, "Recalibrar", c, new Vector2(290f, -170f), new Vector2(520f, 130f), () => GameManager.Instance?.Restart(false));

            hudRoot.SetActive(false);
            pausePanel.SetActive(false);
            gameOverPanel.SetActive(false);
            toastText.text = "";
            UpdateBest();
        }

        private void Update()
        {
            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                var col = toastText.color;
                col.a = Mathf.Clamp01(toastTimer / 0.5f);
                toastText.color = col;
                if (toastTimer <= 0f) toastText.text = "";
            }

            if (powerups != null && powerText != null)
                powerText.text = powerups.ActiveSummary();

            if (score != null && statsText != null)
                statsText.text = $"{Mathf.FloorToInt(score.Distance)} m   ·   Migalhas {score.FoodCollected}";

            // Barra pisca quando a energia está acabando.
            if (energyFill != null && energyNormalized < 0.2f)
            {
                float blink = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f);
                energyLabel.color = Color.Lerp(Color.white, new Color(1f, 0.3f, 0.3f), blink);
            }
            else if (energyLabel != null)
            {
                energyLabel.color = Color.white;
            }
        }

        private void OnState(GameState state)
        {
            hudRoot.SetActive(state == GameState.Playing || state == GameState.Paused || state == GameState.GameOver);
            pausePanel.SetActive(state == GameState.Paused);
            gameOverPanel.SetActive(state == GameState.GameOver);

            if (state == GameState.GameOver && score != null)
            {
                gameOverReason.text = GameManager.Instance != null ? GameManager.Instance.LastGameOverReason : "";
                string record = score.IsNewRecord ? "<color=#FFC233>NOVO RECORDE!</color>" : $"Recorde: {score.HighScore}";
                gameOverScore.text = $"Pontos: {score.Score}\n{Mathf.FloorToInt(score.Distance)} m voados · {score.FoodCollected} migalhas\n{record}";
                gameOverScore.supportRichText = true;
            }
            UpdateBest();
        }

        private void UpdateBest()
        {
            if (bestText != null && score != null) bestText.text = $"Recorde {score.HighScore}";
        }

        private void OnScore(int value)
        {
            if (scoreText != null) scoreText.text = value.ToString("N0");
        }

        private void OnEnergy(float current, float max)
        {
            energyNormalized = max > 0f ? current / max : 0f;
            if (energyFill == null) return;
            energyFill.rectTransform.sizeDelta = new Vector2(EnergyBarWidth * energyNormalized, 36f);
            energyFill.color = energyNormalized > 0.5f
                ? Color.Lerp(new Color(1f, 0.85f, 0.2f), new Color(0.3f, 0.9f, 0.4f), (energyNormalized - 0.5f) * 2f)
                : Color.Lerp(new Color(0.95f, 0.25f, 0.2f), new Color(1f, 0.85f, 0.2f), energyNormalized * 2f);
        }

        private void OnZone(string zone)
        {
            if (zoneText != null) zoneText.text = zone;
        }

        private void OnToast(string message)
        {
            if (toastText == null) return;
            toastText.text = message;
            toastText.color = Color.white;
            toastTimer = 2.2f;
        }

        private void OnFood()
        {
            if (scoreText != null) scoreText.transform.localScale = Vector3.one * 1.1f;
            CancelInvoke(nameof(ResetScoreScale));
            Invoke(nameof(ResetScoreScale), 0.12f);
        }

        private void ResetScoreScale()
        {
            if (scoreText != null) scoreText.transform.localScale = Vector3.one;
        }
    }
}
