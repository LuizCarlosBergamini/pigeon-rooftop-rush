using UnityEngine;
using UnityEngine.InputSystem;

namespace PigeonRush
{
    /// <summary>
    /// Entrada para Editor/PC usando o asset de Input Actions (Aula 1).
    /// WASD/setas: direção | Espaço: bater asas | Shift: planar | Q ou Ctrl: mergulho | E: frear.
    /// O mouse também gera gestos através do TouchSimulation (Aula 6).
    /// </summary>
    public class EditorInput : IFlightInput
    {
        private readonly InputActionAsset actions;
        private readonly TouchGestureDetector gestures = new TouchGestureDetector();
        private InputAction steerAction;
        private InputAction flapAction;
        private InputAction glideAction;
        private InputAction diveAction;
        private InputAction brakeAction;
        private Vector2 smoothedSteer;

        public EditorInput(InputActionAsset actions)
        {
            this.actions = actions;
        }

        public Vector2 Steer => smoothedSteer;
        public bool FlapThisFrame { get; private set; }
        public bool GlideHeld { get; private set; }
        public bool DiveThisFrame { get; private set; }
        public bool BrakeThisFrame { get; private set; }

        public string Description =>
            "Teclado: WASD/setas voam | Espaço: bater asas | Shift: planar | Q: mergulho | E: frear. Mouse: clique = tap, arraste ↓/↑ = swipe";

        public void Enable()
        {
            if (actions != null)
            {
                var map = actions.FindActionMap("Flight", false);
                if (map != null)
                {
                    steerAction = map.FindAction("Steer");
                    flapAction = map.FindAction("Flap");
                    glideAction = map.FindAction("Glide");
                    diveAction = map.FindAction("Dive");
                    brakeAction = map.FindAction("Brake");
                    map.Enable();
                }
            }
            gestures.Enable();
        }

        public void Disable()
        {
            actions?.FindActionMap("Flight", false)?.Disable();
            gestures.Disable();
        }

        public void Tick()
        {
            gestures.Tick();

            Vector2 raw = steerAction != null ? steerAction.ReadValue<Vector2>() : ReadKeyboardFallback();
            // Suaviza o teclado para imitar a resposta analógica da inclinação.
            smoothedSteer = Vector2.MoveTowards(smoothedSteer, raw, 6f * Time.unscaledDeltaTime);

            FlapThisFrame = (flapAction != null && flapAction.WasPressedThisFrame()) || gestures.Tap;
            GlideHeld = (glideAction != null && glideAction.IsPressed()) || gestures.Holding;
            DiveThisFrame = (diveAction != null && diveAction.WasPressedThisFrame()) || gestures.SwipeDown;
            BrakeThisFrame = (brakeAction != null && brakeAction.WasPressedThisFrame()) || gestures.SwipeUp;
        }

        public void Calibrate()
        {
            smoothedSteer = Vector2.zero;
            SensorCalibration.Calibrate(new Vector3(0f, -0.7071f, -0.7071f));
        }

        private static Vector2 ReadKeyboardFallback()
        {
            var k = Keyboard.current;
            if (k == null) return Vector2.zero;
            float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
            float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
            return new Vector2(x, y);
        }
    }
}
