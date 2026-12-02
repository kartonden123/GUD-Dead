using UnityEngine;
using UnityEngine.UI;

namespace ZoneZero
{
    /// <summary>Main menu: title, play button, graphics quality picker (Low /
    /// Medium / High) and a short controls help. Built entirely from code.</summary>
    public class MainMenuUi : MonoBehaviour
    {
        public static MainMenuUi Build(GameRoot root)
        {
            var go = new GameObject("~MainMenu");
            return go.AddComponent<MainMenuUi>().Init(root);
        }

        private GameRoot _root;
        private GameObject _panel;
        private GameObject _settingsPanel;

        private MainMenuUi Init(GameRoot root)
        {
            _root = root;
            MenuButton.EnsureEventSystem();
            var canvas = UiHelper.NewCanvas("~MenuCanvas", 30);
            canvas.transform.SetParent(transform, false);
            var rootRt = (RectTransform)canvas.transform;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // dark backdrop
            var bg = UiHelper.Panel(rootRt, "Backdrop", new Color(0.05f, 0.07f, 0.09f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _panel = bg.gameObject;

            var title = UiHelper.Label(rootRt, "Title", "GUD DEAD", 78, new Color(0.95f, 0.9f, 0.75f));
            var trt = title.rectTransform;
            trt.anchorMin = new Vector2(0.1f, 0.68f);
            trt.anchorMax = new Vector2(0.9f, 0.82f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            var sub = UiHelper.Label(rootRt, "Subtitle", "BATTLE ROYALE  //  30 FIGHTERS  //  LAST ONE STANDING", 24, new Color(0.7f, 0.75f, 0.8f));
            var srt = sub.rectTransform;
            srt.anchorMin = new Vector2(0.1f, 0.63f);
            srt.anchorMax = new Vector2(0.9f, 0.68f);
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;

            MenuButton.Add(rootRt, "PLAY  (SOLO vs BOTS)", new Vector2(0.3f, 0.44f), new Vector2(0.7f, 0.54f), () => _root.StartMatch());
            MenuButton.Add(rootRt, "SETTINGS", new Vector2(0.3f, 0.32f), new Vector2(0.7f, 0.42f), ShowSettings);
            MenuButton.Add(rootRt, "QUIT", new Vector2(0.3f, 0.20f), new Vector2(0.7f, 0.30f), Application.Quit);

            var help = UiHelper.Label(rootRt, "Help",
                "Left half - move (push up to sprint)   |   right half - look\n" +
                "FIRE / ADS / JUMP / CRCH / RLD / NADE / USE / HEAL buttons\n" +
                "USE - enter or exit a jeep", 20, new Color(0.55f, 0.6f, 0.65f));
            var hrt = help.rectTransform;
            hrt.anchorMin = new Vector2(0.1f, 0.04f);
            hrt.anchorMax = new Vector2(0.9f, 0.14f);
            hrt.offsetMin = Vector2.zero;
            hrt.offsetMax = Vector2.zero;

            BuildSettingsPanel(rootRt);
            Sfx.Music("music_menu_loop", 0.4f);
            return this;
        }

        private void BuildSettingsPanel(RectTransform parent)
        {
            var p = UiHelper.Panel(parent, "Settings", new Color(0.06f, 0.08f, 0.11f, 0.98f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _settingsPanel = p.gameObject;
            _settingsPanel.SetActive(false);

            var title = UiHelper.Label(p, "Title", "SETTINGS", 52, Color.white);
            var trt = title.rectTransform;
            trt.anchorMin = new Vector2(0.1f, 0.75f);
            trt.anchorMax = new Vector2(0.9f, 0.85f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            MenuButton.Add(p, "GRAPHICS: LOW", new Vector2(0.3f, 0.55f), new Vector2(0.7f, 0.65f),
                () => QualitySettings.SetQualityLevel(0, true));
            MenuButton.Add(p, "GRAPHICS: MEDIUM", new Vector2(0.3f, 0.42f), new Vector2(0.7f, 0.52f),
                () => QualitySettings.SetQualityLevel(1, true));
            MenuButton.Add(p, "GRAPHICS: HIGH", new Vector2(0.3f, 0.29f), new Vector2(0.7f, 0.39f),
                () => QualitySettings.SetQualityLevel(2, true));
            MenuButton.Add(p, "BACK", new Vector2(0.3f, 0.12f), new Vector2(0.7f, 0.22f),
                () => { _settingsPanel.SetActive(false); _panel.SetActive(true); });
        }

        private void ShowSettings()
        {
            _panel.SetActive(false);
            _settingsPanel.SetActive(true);
        }
    }
}
