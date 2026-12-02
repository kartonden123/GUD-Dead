using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ZoneZero
{
    /// <summary>Standard uGUI button factory (menus run on an EventSystem, which
    /// handles touch and mouse clicks natively on Android).</summary>
    public static class MenuButton
    {
        public static Button Add(Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax,
            System.Action onClick, int fontSize = 30)
        {
            var go = new GameObject("Btn_" + label, typeof(Image), typeof(Button));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = go.GetComponent<Image>();
            img.color = new Color(0.14f, 0.16f, 0.2f, 0.92f);

            var btn = go.GetComponent<Button>();
            var colors = btn.colors;
            colors.pressedColor = new Color(0.3f, 0.5f, 0.8f);
            colors.highlightedColor = new Color(0.25f, 0.32f, 0.45f);
            btn.colors = colors;
            btn.onClick.AddListener(() => { Sfx.Play("sfx_ui_click", null, 0.6f); onClick(); });

            var txt = UiHelper.Label(rt, "t", label, fontSize, Color.white);
            var trt = txt.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            return btn;
        }

        public static EventSystem EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() != null) return FindObjectOfType<EventSystem>();
            var go = new GameObject("~EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            return go.GetComponent<EventSystem>();
        }
    }
}
