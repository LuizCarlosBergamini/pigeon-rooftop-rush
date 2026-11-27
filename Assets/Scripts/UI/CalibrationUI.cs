using UnityEngine;
using UnityEngine.UI;

namespace PigeonRush
{
    /// <summary>
    /// Tela inicial / de calibragem. O jogador segura o celular na posição em que
    /// vai jogar e toca em "Calibrar e voar": essa posição vira o "neutro".
    /// Mostra uma prévia ao vivo da inclinação e permite inverter o eixo vertical
    /// e ajustar a sensibilidade.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class CalibrationUI : MonoBehaviour
    {
        [SerializeField] private SensorInput sensorInput;
        [SerializeField] private ScoreManager score;

        private GameObject panel;
        private Text statusText;
        private Text instructionsText;
        private Text bestText;
        private Text sensitivityText;
        private Button invertButton;
        private RectTransform previewDot;

        private const float PreviewSize = 260f;

        private void Awake()
        {
            if (sensorInput == null) sensorInput = FindAnyObjectByType<SensorInput>();
            if (score == null) score = FindAnyObjectByType<ScoreManager>();
            UIKit.EnsureEventSystem();
            Build();
        }

        private void OnEnable() => EventBus.GameStateChanged += OnState;
        private void OnDisable() => EventBus.GameStateChanged -= OnState;

        private void Build()
        {
            panel = UIKit.FullPanel("CalibrationPanel", transform, new Color(0.04f, 0.1f, 0.2f, 0.78f)).gameObject;
            Transform t = panel.transform;
            Vector2 c = new Vector2(0.5f, 0.5f);

            UIKit.Text("Title", t, "PIGEON ROOFTOP RUSH", 96, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), c, new Vector2(0f, -110f), new Vector2(1700f, 130f), UIKit.Accent).fontStyle = FontStyle.Bold;
            UIKit.Text("Subtitle", t, "Voe o máximo possível pela cidade, desvie dos obstáculos e não deixe a energia acabar!", 34, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), c, new Vector2(0f, -195f), new Vector2(1700f, 60f));

            // Coluna esquerda: instruções
            instructionsText = UIKit.Text("Instructions", t, "", 31, TextAnchor.UpperLeft, c, c, new Vector2(-330f, -40f), new Vector2(1000f, 520f));
            instructionsText.supportRichText = true;

            // Coluna direita: prévia da inclinação + opções
            Vector2 right = new Vector2(560f, 120f);
            UIKit.Text("PreviewLabel", t, "Prévia da inclinação", 28, TextAnchor.MiddleCenter, c, c, right + new Vector2(0f, 165f), new Vector2(500f, 40f));
            var box = UIKit.Image("PreviewBox", t, new Color(1f, 1f, 1f, 0.12f), c, c, right, new Vector2(PreviewSize, PreviewSize));
            UIKit.Image("CrossH", box.transform, new Color(1f, 1f, 1f, 0.25f), c, c, Vector2.zero, new Vector2(PreviewSize, 2f));
            UIKit.Image("CrossV", box.transform, new Color(1f, 1f, 1f, 0.25f), c, c, Vector2.zero, new Vector2(2f, PreviewSize));
            previewDot = UIKit.Image("Dot", box.transform, UIKit.Accent, c, c, Vector2.zero, new Vector2(34f, 34f)).rectTransform;

            invertButton = UIKit.Button("Invert", t, "", c, right + new Vector2(0f, -210f), new Vector2(520f, 80f), ToggleInvert, new Color(0.25f, 0.3f, 0.4f, 0.95f), 30);
            sensitivityText = UIKit.Text("Sensitivity", t, "", 30, TextAnchor.MiddleCenter, c, c, right + new Vector2(0f, -305f), new Vector2(300f, 70f));
            UIKit.Button("SensMinus", t, "–", c, right + new Vector2(-210f, -305f), new Vector2(90f, 80f), () => ChangeSensitivity(-0.1f), new Color(0.25f, 0.3f, 0.4f, 0.95f), 44);
            UIKit.Button("SensPlus", t, "+", c, right + new Vector2(210f, -305f), new Vector2(90f, 80f), () => ChangeSensitivity(0.1f), new Color(0.25f, 0.3f, 0.4f, 0.95f), 44);

            statusText = UIKit.Text("Status", t, "", 28, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), c, new Vector2(0f, 250f), new Vector2(1700f, 50f), new Color(0.75f, 0.9f, 1f));
            UIKit.Button("Calibrate", t, "CALIBRAR E VOAR", new Vector2(0.5f, 0f), new Vector2(0f, 140f), new Vector2(760f, 140f), OnCalibrate, new Color(0.2f, 0.65f, 0.3f, 0.97f), 52);
            bestText = UIKit.Text("Best", t, "", 28, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), c, new Vector2(0f, 40f), new Vector2(800f, 40f), new Color(1f, 1f, 1f, 0.7f));

            RefreshTexts();
        }

        private void RefreshTexts()
        {
            string controls = sensorInput != null && sensorInput.Current != null ? sensorInput.Current.Description : "";
            instructionsText.text =
                "<b>Como jogar</b>\n" +
                controls.Replace(" | ", "\n") + "\n\n" +
                "<b>Energia:</b> bater asas e subir gastam; planar quase não gasta;\nfrear (swipe ↑) e migalhas recuperam.\n" +
                "<color=#66B3FF>Corrente azul</color>: sobe e recarrega  ·  <color=#66FF88>verde</color>: acelera\n<color=#FF6666>Vermelha</color>: turbulência!";

            statusText.text = sensorInput != null && sensorInput.UsingTilt
                ? "Segure o celular na posição em que vai jogar e toque em CALIBRAR."
                : "Modo Editor/PC: use o teclado (ou o mouse para os gestos).";

            UIKit.SetLabel(invertButton, SensorCalibration.InvertY ? "Eixo vertical: INVERTIDO" : "Eixo vertical: normal (puxar = subir)");
            sensitivityText.text = $"Sensibilidade {SensorCalibration.Sensitivity:0.0}";
            if (score != null) bestText.text = $"Recorde: {score.HighScore}";
        }

        private void Update()
        {
            if (!panel.activeSelf || previewDot == null || sensorInput == null) return;
            Vector2 s = sensorInput.PreviewSteer;
            previewDot.anchoredPosition = new Vector2(s.x, s.y) * (PreviewSize * 0.45f);
        }

        private void OnState(GameState state)
        {
            panel.SetActive(state == GameState.Calibration);
            if (state == GameState.Calibration) RefreshTexts();
        }

        private void OnCalibrate()
        {
            GameManager.Instance?.CalibrateAndStart();
        }

        private void ToggleInvert()
        {
            SensorCalibration.InvertY = !SensorCalibration.InvertY;
            RefreshTexts();
        }

        private void ChangeSensitivity(float delta)
        {
            SensorCalibration.Sensitivity = Mathf.Round((SensorCalibration.Sensitivity + delta) * 10f) / 10f;
            RefreshTexts();
        }
    }
}
