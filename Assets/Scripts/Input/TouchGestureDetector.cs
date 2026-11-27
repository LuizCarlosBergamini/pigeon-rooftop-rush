using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace PigeonRush
{
    /// <summary>
    /// Detector de gestos com a Enhanced Touch API (Aula 6), estendido para o voo:
    /// tap = bater asas, segurar = planar, swipe para baixo = mergulho,
    /// swipe para cima = frear. A distância mínima do swipe é medida em polegadas e
    /// convertida para pixels pelo DPI da tela, como na aula.
    /// </summary>
    public class TouchGestureDetector
    {
        public float MinSwipeDistanceInches = 0.3f;
        public float TapMaxDuration = 0.25f;
        public float HoldThreshold = 0.2f;

        public bool Tap { get; private set; }
        public bool Holding { get; private set; }
        public bool SwipeUp { get; private set; }
        public bool SwipeDown { get; private set; }

        /// <summary>Posição do dedo enquanto pressionado (para o modo sem sensor).</summary>
        public bool IsPressed { get; private set; }
        public Vector2 PressPosition { get; private set; }

        private float minSwipeDistancePixels;
        private Vector2 touchStart;
        private double touchStartTime;
        private bool tracking;
        private bool ignoreCurrent;
        private bool swipedCurrent;
        private bool enabled;

        public void Enable()
        {
            if (enabled) return;
            enabled = true;
            EnhancedTouchSupport.Enable();
#if UNITY_EDITOR || UNITY_STANDALONE
            // Permite simular toque com o mouse durante os testes no Editor.
            TouchSimulation.Enable();
#endif
            float dpi = Screen.dpi > 0 ? Screen.dpi : 160f;
            minSwipeDistancePixels = MinSwipeDistanceInches * dpi;
        }

        public void Disable()
        {
            if (!enabled) return;
            enabled = false;
#if UNITY_EDITOR || UNITY_STANDALONE
            TouchSimulation.Disable();
#endif
            EnhancedTouchSupport.Disable();
        }

        /// <summary>Deve ser chamado em Update (gestos dependem de eventos rápidos).</summary>
        public void Tick()
        {
            Tap = false;
            SwipeUp = false;
            SwipeDown = false;
            Holding = false;
            IsPressed = false;

            if (!enabled || ETouch.activeTouches.Count == 0)
            {
                tracking = false;
                return;
            }

            // Usamos apenas o primeiro dedo.
            ETouch touch = ETouch.activeTouches[0];
            double now = Time.realtimeSinceStartupAsDouble;

            switch (touch.phase)
            {
                case TouchPhase.Began:
                    touchStart = touch.screenPosition;
                    touchStartTime = now;
                    tracking = true;
                    swipedCurrent = false;
                    ignoreCurrent = IsOverUI(touch);
                    break;

                case TouchPhase.Moved:
                case TouchPhase.Stationary:
                    if (!tracking)
                    {
                        // Toque que começou antes de habilitarmos o detector.
                        touchStart = touch.screenPosition;
                        touchStartTime = now;
                        tracking = true;
                        ignoreCurrent = IsOverUI(touch);
                    }
                    if (ignoreCurrent) break;
                    EvaluateSwipe(touch.screenPosition - touchStart);
                    if (!swipedCurrent)
                    {
                        IsPressed = true;
                        PressPosition = touch.screenPosition;
                        Vector2 delta = touch.screenPosition - touchStart;
                        if (now - touchStartTime >= HoldThreshold && delta.magnitude < minSwipeDistancePixels)
                            Holding = true;
                    }
                    break;

                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    if (tracking && !ignoreCurrent && !swipedCurrent)
                    {
                        Vector2 swipe = touch.screenPosition - touchStart;
                        EvaluateSwipe(swipe);
                        if (!swipedCurrent && now - touchStartTime <= TapMaxDuration && swipe.magnitude < minSwipeDistancePixels)
                            Tap = true;
                    }
                    tracking = false;
                    break;
            }
        }

        private void EvaluateSwipe(Vector2 swipe)
        {
            if (swipedCurrent) return;
            // Descarta movimentos curtos e gestos mais horizontais que verticais.
            if (Mathf.Abs(swipe.y) < minSwipeDistancePixels) return;
            if (Mathf.Abs(swipe.y) < Mathf.Abs(swipe.x)) return;

            swipedCurrent = true;
            if (swipe.y < 0f) SwipeDown = true;
            else SwipeUp = true;
        }

        private static bool IsOverUI(ETouch touch)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null) return false;

            var data = new PointerEventData(eventSystem) { position = touch.screenPosition };
            var results = new System.Collections.Generic.List<RaycastResult>();
            eventSystem.RaycastAll(data, results);
            return results.Count > 0;
        }
    }
}
