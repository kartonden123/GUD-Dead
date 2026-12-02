using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ZoneZero
{
    /// <summary>Mobile touch input: a dynamic left-half joystick, a right-half
    /// look area and action buttons. Input is resolved with raw touch hit-testing
    /// against button rects (no EventSystem), which keeps it fast and reliable.
    /// Other systems read the static properties: Move, LookDelta, FireHeld...</summary>
    public class TouchControls : MonoBehaviour
    {
        private static TouchControls _i;

        // ------------------------------------------------------------------ public state
        public static Vector2 Move { get; private set; }
        public static Vector2 LookDelta { get; private set; }
        public static bool FireHeld { get; private set; }
        public static bool AdsHeld { get; private set; }
        public static bool SprintHeld => _sprintLatch;
        public static bool JumpPressed { get; private set; }
        public static bool CrouchPressed { get; private set; }
        public static bool ReloadPressed { get; private set; }
        public static bool GrenadePressed { get; private set; }
        public static bool InteractPressed { get; private set; }
        public static bool HealPressed { get; private set; }
        public static bool Enabled { get; set; }

        public static event Action OnFirePressedEdge;

        // ------------------------------------------------------------------ internals
        private struct Btn
        {
            public RectTransform Rt;
            public string Label;
            public bool Held;
            public int Finger;
            public Action OnDown;
        }

        private readonly List<Btn> _buttons = new List<Btn>();
        private RectTransform _joyBase, _joyKnob;
        private Canvas _canvas;
        private int _joyFinger = -1, _lookFinger = -1;
        private Vector2 _joyCenter, _joyStart;
        private Vector2 _lookLast;
        private bool _sprintLatch;
        private float _sprintReleaseTime;
        private Sprite _circle;

        private const float JoyRadius = 130f;
        private const float LookScale = 1.6f;

        public static TouchControls Build(Transform parent)
        {
            if (_i != null) return _i;
            var go = new GameObject("~TouchControls");
            go.transform.SetParent(parent, false);
            return _i = go.AddComponent<TouchControls>();
        }

        private void Awake()
        {
            _circle = UiHelper.CircleSprite();
            _canvas = UiHelper.NewCanvas("~TouchCanvas", 50);
            _canvas.transform.SetParent(transform, false);
            var root = _canvas.transform as RectTransform;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            // joystick (hidden until touched)
            _joyBase = UiHelper.Knob(root, "JoyBase", new Color(1, 1, 1, 0.10f), new Vector2(0.5f, 0.5f), new Vector2(240, 240), _circle);
            _joyKnob = UiHelper.Knob(_joyBase, "JoyKnob", new Color(1, 1, 1, 0.45f), new Vector2(0.5f, 0.5f), new Vector2(96, 96), _circle);
            _joyBase.gameObject.SetActive(false);

            AddButton(root, "FIRE", new Vector2(0.94f, 0.22f), new Vector2(150, 150), new Color(0.9f, 0.25f, 0.2f, 0.55f),
                () => { }, () => { });
            AddButton(root, "ADS", new Vector2(0.80f, 0.32f), new Vector2(104, 104), new Color(0.2f, 0.5f, 0.9f, 0.5f),
                () => { }, () => { });
            AddButton(root, "JUMP", new Vector2(0.94f, 0.47f), new Vector2(96, 96), new Color(0.3f, 0.75f, 0.4f, 0.5f),
                () => JumpPressed = true, null);
            AddButton(root, "CRCH", new Vector2(0.83f, 0.13f), new Vector2(96, 96), new Color(0.5f, 0.5f, 0.55f, 0.5f),
                () => CrouchPressed = true, null);
            AddButton(root, "RLD", new Vector2(0.68f, 0.20f), new Vector2(88, 88), new Color(0.8f, 0.65f, 0.2f, 0.5f),
                () => ReloadPressed = true, null);
            AddButton(root, "NADE", new Vector2(0.68f, 0.38f), new Vector2(88, 88), new Color(0.5f, 0.75f, 0.3f, 0.5f),
                () => GrenadePressed = true, null);
            AddButton(root, "USE", new Vector2(0.5f, 0.60f), new Vector2(110, 74), new Color(0.6f, 0.4f, 0.8f, 0.55f),
                () => InteractPressed = true, null);
            AddButton(root, "HEAL", new Vector2(0.16f, 0.42f), new Vector2(88, 88), new Color(0.25f, 0.7f, 0.55f, 0.5f),
                () => HealPressed = true, null);
        }

        private void AddButton(RectTransform root, string label, Vector2 anchor, Vector2 size, Color color,
            Action onDown, Action onUp)
        {
            var rt = UiHelper.Knob(root, "Btn_" + label, color, anchor, size, _circle);
            var txt = UiHelper.Label(rt, "t", label, 26, new Color(1, 1, 1, 0.9f));
            var trt = txt.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            var b = new Btn { Rt = rt, Label = label, Held = false, Finger = -1, OnDown = onDown };
            _buttons.Add(b);
        }

        private void Update()
        {
            // consume one-shot flags from previous frame end
            JumpPressed = false;
            CrouchPressed = false;
            ReloadPressed = false;
            GrenadePressed = false;
            InteractPressed = false;
            HealPressed = false;
            LookDelta = Vector2.zero;
            if (!Enabled) { Move = Vector2.zero; FireHeld = false; AdsHeld = false; return; }

            var buttons = _buttons.ToArray();
            for (int i = 0; i < buttons.Length; i++) buttons[i].Held = buttons[i].Finger != -1;

            foreach (var touch in Input.touches)
            {
                var pos = touch.position;
                var overButton = HitButton(pos, out int bi, out bool wasMine);

                switch (touch.phase)
                {
                    case TouchPhase.Began:
                        if (overButton && !wasMine)
                        {
                            var b = buttons[bi];
                            b.Finger = touch.fingerId;
                            b.Held = true;
                            b.OnDown?.Invoke();
                            _buttons[bi] = b;
                        }
                        else if (!wasMine && pos.x < Screen.width * 0.45f && _joyFinger == -1)
                        {
                            _joyFinger = touch.fingerId;
                            _joyCenter = pos;
                            _joyBase.gameObject.SetActive(true);
                        }
                        else if (!wasMine && pos.x >= Screen.width * 0.45f && _lookFinger == -1)
                        {
                            _lookFinger = touch.fingerId;
                            _lookLast = pos;
                        }
                        break;

                    case TouchPhase.Moved:
                        if (wasMine)
                        {
                            if (!overButton) ReleaseButton(touch.fingerId);   // slid off any button
                        }
                        else if (touch.fingerId == _joyFinger)
                        {
                            var delta = pos - _joyCenter;
                            if (delta.magnitude > JoyRadius)
                            {
                                _joyCenter += delta.normalized * (delta.magnitude - JoyRadius);
                                delta = delta.normalized * JoyRadius;
                            }
                            Move = delta / JoyRadius;
                            // auto-sprint: push stick fully forward for >0.35s
                            if (Move.y > 0.92f && Mathf.Abs(Move.x) < 0.4f)
                            {
                                if (!_sprintLatch && Time.unscaledTime - _sprintReleaseTime > 0.35f) _sprintLatch = true;
                            }
                            else if (Move.y < 0.6f) { _sprintLatch = false; _sprintReleaseTime = Time.unscaledTime; }
                        }
                        else if (touch.fingerId == _lookFinger)
                        {
                            LookDelta += (pos - _lookLast) * LookScale;
                            _lookLast = pos;
                        }
                        break;

                    case TouchPhase.Stationary:
                        break;

                    case TouchPhase.Ended:
                    case TouchPhase.Canceled:
                        if (wasMine) ReleaseButton(touch.fingerId);
                        if (touch.fingerId == _joyFinger)
                        {
                            _joyFinger = -1;
                            Move = Vector2.zero;
                            _sprintLatch = false;
                            _sprintReleaseTime = Time.unscaledTime;
                            _joyBase.gameObject.SetActive(false);
                        }
                        if (touch.fingerId == _lookFinger) _lookFinger = -1;
                        break;
                }
            }

            if (_joyFinger != -1)
            {
                var rt = _joyBase.transform.parent as RectTransform;
                var canvas = _canvas.transform as RectTransform;
                Vector2 local;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, _joyCenter, null, out local);
                rt.anchoredPosition = local;
                _joyKnob.anchoredPosition = Move * JoyRadius;
            }

            // if FIRE finger was released outside our loop (missed), resync holds
            bool fireDown = false, adsDown = false;
            for (int i = 0; i < _buttons.Count; i++)
            {
                if (_buttons[i].Label == "FIRE" && _buttons[i].Finger != -1) fireDown = true;
                if (_buttons[i].Label == "ADS" && _buttons[i].Finger != -1) adsDown = true;
            }
            FireHeld = fireDown;
            AdsHeld = adsDown;
        }

        private bool HitButton(Vector2 screenPos, out int index, out bool mine)
        {
            mine = false;
            for (int i = 0; i < _buttons.Count; i++)
            {
                var rt = _buttons[i].Rt;
                Vector2 local;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenPos, null, out local))
                {
                    if (rt.rect.Contains(local))
                    {
                        if (_buttons[i].Finger != -1) mine = true;
                        index = i;
                        return true;
                    }
                }
            }
            index = -1;
            return false;
        }

        private void ReleaseButton(int finger)
        {
            for (int i = 0; i < _buttons.Count; i++)
            {
                if (_buttons[i].Finger == finger)
                {
                    var b = _buttons[i];
                    b.Finger = -1;
                    b.Held = false;
                    _buttons[i] = b;
                }
            }
        }
    }
}
