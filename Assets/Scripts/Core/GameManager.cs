using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace PigeonRush
{
    /// <summary>
    /// Serviço global (Singleton) que controla a máquina de estados do jogo:
    /// Calibração -> Jogando -> Pausado -> Fim de jogo.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        /// <summary>Quando verdadeiro, a próxima carga da cena pula a tela de calibração.</summary>
        public static bool SkipCalibrationOnNextLoad;

        [Header("Sistemas")]
        [SerializeField] private PigeonFlightController pigeon;
        [SerializeField] private SpawnManager spawnManager;
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private DifficultyManager difficultyManager;
        [SerializeField] private PowerupManager powerupManager;
        [SerializeField] private SensorInput sensorInput;

        public GameState State { get; private set; } = GameState.Calibration;
        public string LastGameOverReason { get; private set; } = string.Empty;

        public PigeonFlightController Pigeon => pigeon;
        public SpawnManager Spawner => spawnManager;
        public ScoreManager Score => scoreManager;
        public DifficultyManager Difficulty => difficultyManager;
        public PowerupManager Powerups => powerupManager;
        public SensorInput Input => sensorInput;

        public bool IsPlaying => State == GameState.Playing;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Time.timeScale = 1f;

            if (pigeon == null) pigeon = FindAnyObjectByType<PigeonFlightController>();
            if (spawnManager == null) spawnManager = FindAnyObjectByType<SpawnManager>();
            if (scoreManager == null) scoreManager = FindAnyObjectByType<ScoreManager>();
            if (difficultyManager == null) difficultyManager = FindAnyObjectByType<DifficultyManager>();
            if (powerupManager == null) powerupManager = FindAnyObjectByType<PowerupManager>();
            if (sensorInput == null) sensorInput = FindAnyObjectByType<SensorInput>();
        }

        private void Start()
        {
            if (SkipCalibrationOnNextLoad && SensorCalibration.HasCalibration)
            {
                SkipCalibrationOnNextLoad = false;
                StartGame();
            }
            else
            {
                SkipCalibrationOnNextLoad = false;
                SetState(GameState.Calibration);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            // Botão "voltar" do Android é mapeado como Escape no Input System.
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (State == GameState.Playing) Pause();
                else if (State == GameState.Paused) Resume();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Pause();
        }

        public void StartGame()
        {
            if (State == GameState.Playing) return;
            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        /// <summary>Grava a posição atual do aparelho como "neutra" e começa a voar.</summary>
        public void CalibrateAndStart()
        {
            if (sensorInput != null) sensorInput.Calibrate();
            EventBus.RaiseToast("Calibrado! Bom voo.");
            StartGame();
        }

        public void OpenCalibration()
        {
            if (State == GameState.GameOver)
            {
                Restart(false);
                return;
            }
            Time.timeScale = 1f;
            SetState(GameState.Calibration);
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            Time.timeScale = 0f;
            SetState(GameState.Paused);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        public void GameOver(string reason)
        {
            if (State != GameState.Playing) return;
            LastGameOverReason = reason;
            if (scoreManager != null) scoreManager.CommitHighScore();
            Haptics.Heavy();
            SetState(GameState.GameOver);
        }

        /// <summary>Recarrega a cena (mesma técnica da Aula 3, com SceneManager).</summary>
        public void Restart(bool skipCalibration = true)
        {
            Time.timeScale = 1f;
            SkipCalibrationOnNextLoad = skipCalibration;
            EventBus.ClearAll();
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void SetState(GameState newState)
        {
            State = newState;
            EventBus.RaiseGameState(newState);
        }
    }
}
