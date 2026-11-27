using UnityEngine;
using UnityEngine.InputSystem;

namespace PigeonRush
{
    /// <summary>
    /// Escolhe a estratégia de entrada certa para a plataforma (Strategy):
    /// celular com acelerômetro usa MobileTiltInput; Editor/PC usa EditorInput.
    /// Testes podem injetar uma entrada própria com OverrideInput.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class SensorInput : MonoBehaviour
    {
        [SerializeField, Tooltip("Asset PigeonInputActions (mapa Flight).")]
        private InputActionAsset inputActions;

        [SerializeField, Tooltip("Força o modo de inclinação mesmo no Editor (útil com Unity Remote).")]
        private bool forceTiltInEditor;

        private IFlightInput current;
        private MobileTiltInput tilt;

        public IFlightInput Current => current;

        /// <summary>Verdadeiro se o jogo está usando o acelerômetro.</summary>
        public bool UsingTilt => current is MobileTiltInput t && t.HasSensor;

        /// <summary>Comando atual (para a pré-visualização na tela de calibração).</summary>
        public Vector2 PreviewSteer => current != null ? current.Steer : Vector2.zero;

        private void Awake()
        {
            bool mobile = Application.isMobilePlatform || forceTiltInEditor;
            if (mobile)
            {
                tilt = new MobileTiltInput();
                current = tilt;
            }
            else
            {
                current = new EditorInput(inputActions);
            }
        }

        private void OnEnable() => current?.Enable();
        private void OnDisable() => current?.Disable();

        private void Update()
        {
            // Input é lido em Update; a física acontece em FixedUpdate (Aulas 1 e 6).
            current?.Tick();
        }

        public void Calibrate() => current?.Calibrate();

        /// <summary>Substitui a entrada (usado pelos testes automatizados).</summary>
        public void OverrideInput(IFlightInput input)
        {
            current?.Disable();
            current = input;
            current?.Enable();
        }
    }
}
