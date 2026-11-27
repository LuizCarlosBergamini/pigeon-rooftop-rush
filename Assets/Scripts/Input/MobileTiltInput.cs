using UnityEngine;
using UnityEngine.InputSystem;

namespace PigeonRush
{
    /// <summary>
    /// Entrada mobile: o celular vira o controle de voo.
    /// Inclinação lida do acelerômetro (Input System) com filtro passa-baixa,
    /// gestos lidos pela Enhanced Touch API. Se o aparelho não tiver acelerômetro,
    /// cai para o modo Pointer da Aula 5: tocar à esquerda/direita da tela vira.
    /// </summary>
    public class MobileTiltInput : IFlightInput
    {
        private readonly TouchGestureDetector gestures = new TouchGestureDetector();
        private readonly float smoothing;
        private Vector3 filteredGravity = new Vector3(0f, -0.7f, -0.7f);
        private bool hasSample;
        private Vector2 steer;

        public MobileTiltInput(float smoothing = 10f)
        {
            this.smoothing = smoothing;
        }

        public bool HasSensor => Accelerometer.current != null && Accelerometer.current.enabled;
        public Vector3 Gravity => filteredGravity;

        public Vector2 Steer => steer;
        public bool FlapThisFrame => gestures.Tap;
        public bool GlideHeld => gestures.Holding;
        public bool DiveThisFrame => gestures.SwipeDown;
        public bool BrakeThisFrame => gestures.SwipeUp;

        public string Description => HasSensor
            ? "Incline o celular para voar. Tap: bater asas | Segurar: planar | Swipe ↓: mergulho | Swipe ↑: frear"
            : "Sem acelerômetro: toque à esquerda/direita para virar. Tap: bater asas | Swipe ↓/↑: mergulhar/frear";

        public void Enable()
        {
            // Converte os eixos do sensor para a orientação atual da tela (paisagem).
            InputSystem.settings.compensateForScreenOrientation = true;
            if (Accelerometer.current != null) InputSystem.EnableDevice(Accelerometer.current);
            gestures.Enable();
        }

        public void Disable()
        {
            if (Accelerometer.current != null) InputSystem.DisableDevice(Accelerometer.current);
            gestures.Disable();
        }

        public void Tick()
        {
            gestures.Tick();

            if (HasSensor)
            {
                Vector3 raw = Accelerometer.current.acceleration.ReadValue();
                if (raw.sqrMagnitude > 0.01f)
                {
                    // Filtro passa-baixa: isola a gravidade e remove tremores da mão.
                    filteredGravity = hasSample
                        ? Vector3.Lerp(filteredGravity, raw, 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime))
                        : raw;
                    hasSample = true;
                }
                steer = SensorCalibration.ToSteer(filteredGravity);
            }
            else
            {
                // Fallback Pointer (Aula 5): converte screen space em viewport space.
                steer = Vector2.zero;
                if (gestures.IsPressed && !gestures.Holding)
                {
                    float viewportX = gestures.PressPosition.x / Mathf.Max(1, Screen.width);
                    steer.x = viewportX < 0.4f ? -1f : viewportX > 0.6f ? 1f : 0f;
                }
            }
        }

        public void Calibrate()
        {
            if (HasSensor)
            {
                Vector3 raw = Accelerometer.current.acceleration.ReadValue();
                if (raw.sqrMagnitude > 0.01f)
                {
                    filteredGravity = raw;
                    hasSample = true;
                }
            }
            SensorCalibration.Calibrate(filteredGravity);
        }
    }
}
