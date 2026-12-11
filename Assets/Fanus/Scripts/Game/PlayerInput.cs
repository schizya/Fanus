using UnityEngine;
#if ENABLE_INPUT_SYSTEM && FANUS_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Fanus.Game
{
    /// <summary>
    /// Turns touch and mouse input into camera gestures and taps.
    /// Touch: one finger drag = orbit, two fingers = pan and pinch zoom, short tap = action.
    /// Mouse: left drag = orbit, right or middle drag = pan, wheel = zoom, click = action.
    /// Works with both the new Input System package and the old Input Manager.
    /// </summary>
    public class PlayerInput : MonoBehaviour
    {
        public Vector2 OrbitDelta { get; private set; }
        public Vector2 PanDelta { get; private set; }
        /// <summary>Positive = zoom in.</summary>
        public float ZoomDelta { get; private set; }
        public bool Tapped { get; private set; }
        public Vector2 TapPosition { get; private set; }

        /// <summary>Set by the HUD so gestures that start on a panel are ignored.</summary>
        public System.Func<Vector2, bool> IsOverUi;

        const float TapMaxSeconds = 0.3f;
        float TapMaxMove { get { return 12f * Mathf.Max(1f, Screen.dpi / 160f); } }

        // Gesture tracking
        int lastCount;
        Vector2 lastA, lastB;
        float pressStart;
        Vector2 pressPos;
        bool gestureCancelled;
        bool startedOnUi;
        bool lastLeft, lastRight;

        void Update()
        {
            OrbitDelta = Vector2.zero;
            PanDelta = Vector2.zero;
            ZoomDelta = 0;
            Tapped = false;

            if (UseTouch()) UpdateTouch();
            else UpdateMouse();
        }

        bool UseTouch()
        {
            return Application.isMobilePlatform || TouchCount() > 0;
        }

        void UpdateTouch()
        {
            int count = TouchCount();
            Vector2 a = count > 0 ? TouchPos(0) : lastA;
            Vector2 b = count > 1 ? TouchPos(1) : lastB;

            if (count > 0 && lastCount == 0)
            {
                pressStart = Time.unscaledTime;
                pressPos = a;
                gestureCancelled = false;
                startedOnUi = IsOverUi != null && IsOverUi(a);
            }

            if (!startedOnUi)
            {
                if (count == 1 && lastCount == 1)
                {
                    OrbitDelta = a - lastA;
                }
                else if (count >= 2 && lastCount >= 2)
                {
                    PanDelta = ((a + b) - (lastA + lastB)) * 0.5f;
                    ZoomDelta = (Vector2.Distance(a, b) - Vector2.Distance(lastA, lastB)) * 0.01f;
                }
            }
            if (count >= 2) gestureCancelled = true;
            if (count > 0 && Vector2.Distance(a, pressPos) > TapMaxMove) gestureCancelled = true;

            if (count == 0 && lastCount > 0)
            {
                if (!gestureCancelled && !startedOnUi && Time.unscaledTime - pressStart < TapMaxSeconds)
                {
                    Tapped = true;
                    TapPosition = lastA;
                }
            }

            lastCount = count;
            lastA = a;
            lastB = b;
        }

        void UpdateMouse()
        {
            bool left, right;
            Vector2 pos;
            float scroll;
            ReadMouse(out left, out right, out pos, out scroll);

            if ((left && !lastLeft) || (right && !lastRight))
            {
                pressStart = Time.unscaledTime;
                pressPos = pos;
                gestureCancelled = false;
                startedOnUi = IsOverUi != null && IsOverUi(pos);
            }

            if (!startedOnUi)
            {
                if (left && lastLeft) OrbitDelta = pos - lastA;
                if (right && lastRight) PanDelta = pos - lastA;
            }
            if ((left || right) && Vector2.Distance(pos, pressPos) > TapMaxMove) gestureCancelled = true;

            if (!left && lastLeft && !gestureCancelled && !startedOnUi && Time.unscaledTime - pressStart < TapMaxSeconds)
            {
                Tapped = true;
                TapPosition = pos;
            }

            bool overUi = IsOverUi != null && IsOverUi(pos);
            if (!overUi) ZoomDelta = scroll * 0.25f;

            lastLeft = left;
            lastRight = right;
            lastA = pos;
        }

#if ENABLE_INPUT_SYSTEM && FANUS_INPUT_SYSTEM
        static int TouchCount()
        {
            var ts = Touchscreen.current;
            if (ts == null) return 0;
            int n = 0;
            foreach (var t in ts.touches) if (t.press.isPressed) n++;
            return n;
        }

        static Vector2 TouchPos(int index)
        {
            var ts = Touchscreen.current;
            int n = 0;
            foreach (var t in ts.touches)
            {
                if (!t.press.isPressed) continue;
                if (n == index) return t.position.ReadValue();
                n++;
            }
            return Vector2.zero;
        }

        static void ReadMouse(out bool left, out bool right, out Vector2 pos, out float scroll)
        {
            var m = Mouse.current;
            if (m == null)
            {
                left = right = false; pos = Vector2.zero; scroll = 0; return;
            }
            left = m.leftButton.isPressed;
            right = m.rightButton.isPressed || m.middleButton.isPressed;
            pos = m.position.ReadValue();
            float raw = m.scroll.ReadValue().y;
            // The new Input System reports about 120 per wheel notch on most platforms.
            scroll = Mathf.Abs(raw) > 10f ? raw / 120f : raw;
        }
#else
        static int TouchCount()
        {
            return Input.touchCount;
        }

        static Vector2 TouchPos(int index)
        {
            return Input.GetTouch(index).position;
        }

        static void ReadMouse(out bool left, out bool right, out Vector2 pos, out float scroll)
        {
            left = Input.GetMouseButton(0);
            right = Input.GetMouseButton(1) || Input.GetMouseButton(2);
            pos = Input.mousePosition;
            scroll = Input.mouseScrollDelta.y;
        }
#endif
    }
}
