using UnityEngine;
using UnityEngine.UI;

namespace ZoneZero
{
    /// <summary>Builds and drives the in-match HUD: crosshair, health/armor bars,
    /// ammo counter, grenade count, zone timer, alive counter, kill feed, minimap
    /// (top-down RT camera with the zone wall visible), damage flash and prompts.</summary>
    public class HudController : MonoBehaviour
    {
        public static HudController Instance { get; private set; }
        public static string Prompt { get; set; }

        private MatchController _match;
        private WeaponSystem _weapons;
        private CharacterVitals _vitals;

        private Text _timerText, _aliveText, _ammoText, _grenText, _promptText, _resultText;
        private Text[] _killFeed = new Text[4];
        private RectTransform _hpFill, _armorFill, _crosshair;
        private RectTransform _resultPanel;
        private Image _damageFlash;
        private float _flash;
        private Camera _minimapCam;
        private RenderTexture _rt;

        public static HudController Build(MatchController match)
        {
            var go = new GameObject("~HUD");
            return Instance = go.AddComponent<HudController>();
        }

        private void Start()
        {
            _match = MatchController.Instance;
            var player = _match.PlayerTransform;
            _weapons = player.GetComponent<WeaponSystem>();
            _vitals = player.GetComponent<CharacterVitals>();
            _weapons.OnLoadoutChanged += RefreshAmmo;
            _vitals.OnVitalsChanged += (hp, ar) => RefreshVitals();
            _vitals.OnDamaged += (p, d) => _flash = 1f;
            _match.OnKillFeed += PushKillFeed;
            _match.OnAliveChanged += _ => RefreshAlive();
            _match.OnMatchEnded += ShowResult;

            BuildUi();
            RefreshAmmo();
            RefreshVitals();
            RefreshAlive();
        }

        // ------------------------------------------------------------------ UI build
        private void BuildUi()
        {
            var canvas = UiHelper.NewCanvas("~HudCanvas", 40);
            canvas.transform.SetParent(transform, false);
            var root = (RectTransform)canvas.transform;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            // crosshair
            _crosshair = UiHelper.Knob(root, "Crosshair", new Color(1f, 1f, 1f, 0.75f), new Vector2(0.5f, 0.5f), new Vector2(10, 10), UiHelper.CircleSprite());

            // bottom-left: health + armor
            var hpBg = UiHelper.Panel(root, "HpBg", new Color(0, 0, 0, 0.45f), new Vector2(0.02f, 0.09f), new Vector2(0.32f, 0.13f), Vector2.zero, Vector2.zero);
            var hpFillGo = new GameObject("HpFill", typeof(Image));
            _hpFill = hpFillGo.GetComponent<RectTransform>();
            hpFillGo.transform.SetParent(hpBg, false);
            _hpFill.anchorMin = new Vector2(0, 0);
            _hpFill.anchorMax = new Vector2(0, 1);
            _hpFill.offsetMin = new Vector2(4, 2);
            _hpFill.offsetMax = new Vector2(-4, -2);
            hpFillGo.GetComponent<Image>().color = new Color(0.35f, 0.9f, 0.4f, 0.9f);
            hpFillGo.GetComponent<Image>().raycastTarget = false;

            var armorBg = UiHelper.Panel(root, "ArmorBg", new Color(0, 0, 0, 0.45f), new Vector2(0.02f, 0.15f), new Vector2(0.32f, 0.19f), Vector2.zero, Vector2.zero);
            var armorFillGo = new GameObject("ArmorFill", typeof(Image));
            _armorFill = armorFillGo.GetComponent<RectTransform>();
            armorFillGo.transform.SetParent(armorBg, false);
            _armorFill.anchorMin = new Vector2(0, 0);
            _armorFill.anchorMax = new Vector2(0, 1);
            _armorFill.offsetMin = new Vector2(4, 2);
            _armorFill.offsetMax = new Vector2(-4, -2);
            armorFillGo.GetComponent<Image>().color = new Color(0.35f, 0.65f, 0.95f, 0.9f);
            armorFillGo.GetComponent<Image>().raycastTarget = false;

            // bottom-right: ammo
            _ammoText = UiHelper.Label(root, "Ammo", "30 / 120", 42, Color.white, TextAnchor.MiddleRight);
            var ammoRt = _ammoText.rectTransform;
            ammoRt.anchorMin = new Vector2(0.68f, 0.08f);
            ammoRt.anchorMax = new Vector2(0.97f, 0.18f);
            ammoRt.offsetMin = Vector2.zero;
            ammoRt.offsetMax = Vector2.zero;
            _grenText = UiHelper.Label(root, "Grenades", "NADE x2", 24, new Color(0.8f, 0.95f, 0.7f));
            var grenRt = _grenText.rectTransform;
            grenRt.anchorMin = new Vector2(0.68f, 0.185f);
            grenRt.anchorMax = new Vector2(0.97f, 0.225f);
            grenRt.offsetMin = Vector2.zero;
            grenRt.offsetMax = Vector2.zero;

            // top-center: zone timer
            _timerText = UiHelper.Label(root, "ZoneTimer", "ZONE SHRINKS IN 0:20", 30, new Color(1f, 0.85f, 0.4f));
            var tRt = _timerText.rectTransform;
            tRt.anchorMin = new Vector2(0.25f, 0.93f);
            tRt.anchorMax = new Vector2(0.75f, 0.98f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;

            // top-left: alive + kills
            _aliveText = UiHelper.Label(root, "Alive", "ALIVE 30   KILLS 0", 26, Color.white, TextAnchor.UpperLeft);
            var aRt = _aliveText.rectTransform;
            aRt.anchorMin = new Vector2(0.02f, 0.94f);
            aRt.anchorMax = new Vector2(0.35f, 0.98f);
            aRt.offsetMin = Vector2.zero;
            aRt.offsetMax = Vector2.zero;

            // top-right: minimap
            _rt = new RenderTexture(256, 256, 16);
            var mmGo = new GameObject("MinimapCam", typeof(Camera));
            _minimapCam = mmGo.GetComponent<Camera>();
            _minimapCam.orthographic = true;
            _minimapCam.orthographicSize = 60f;
            _minimapCam.cullingMask = LayerMask.GetMask("Default", "Zone");
            _minimapCam.targetTexture = _rt;
            _minimapCam.clearFlags = CameraClearFlags.SolidColor;
            _minimapCam.backgroundColor = new Color(0.1f, 0.14f, 0.1f);
            _minimapCam.transform.position = new Vector3(0, 120, 0);
            _minimapCam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var mmGo2 = new GameObject("Minimap", typeof(RawImage));
            var mmRect = (RectTransform)mmGo2.transform;
            mmGo2.transform.SetParent(root, false);
            mmRect.anchorMin = new Vector2(0.80f, 0.88f);
            mmRect.anchorMax = new Vector2(0.99f, 0.995f);
            mmRect.offsetMin = Vector2.zero;
            mmRect.offsetMax = Vector2.zero;
            var raw = mmGo2.GetComponent<RawImage>();
            raw.texture = _rt;
            raw.raycastTarget = false;

            // kill feed
            for (int i = 0; i < _killFeed.Length; i++)
            {
                var t = UiHelper.Label(root, "KF" + i, "", 22, new Color(1f, 1f, 1f, 0.9f), TextAnchor.UpperRight);
                var rt = t.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 0.86f - i * 0.035f);
                rt.anchorMax = new Vector2(0.98f, 0.895f - i * 0.035f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                _killFeed[i] = t;
            }

            // interact prompt
            _promptText = UiHelper.Label(root, "Prompt", "", 26, new Color(0.8f, 1f, 0.8f));
            var pRt = _promptText.rectTransform;
            pRt.anchorMin = new Vector2(0.3f, 0.55f);
            pRt.anchorMax = new Vector2(0.7f, 0.60f);
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;

            // damage flash
            _damageFlash = UiHelper.Panel(root, "DmgFlash", new Color(0.8f, 0.1f, 0.1f, 0f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();

            // result panel (hidden)
            _resultPanel = UiHelper.Panel(root, "Result", new Color(0f, 0f, 0f, 0.75f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _resultPanel.gameObject.SetActive(false);
            _resultText = UiHelper.Label(_resultPanel, "ResultText", "", 40, Color.white);
            var rr = _resultText.rectTransform;
            rr.anchorMin = new Vector2(0.1f, 0.4f);
            rr.anchorMax = new Vector2(0.9f, 0.6f);
            rr.offsetMin = Vector2.zero;
            rr.offsetMax = Vector2.zero;

            gameObject.AddComponent<MinimapFollow>().Init(_minimapCam);
        }

        // ------------------------------------------------------------------ updates
        private void Update()
        {
            var zone = ZoneController.Instance;
            if (zone != null && _timerText != null)
            {
                int m = (int)(zone.PhaseTimeLeft / 60f);
                int s = (int)(zone.PhaseTimeLeft % 60f);
                _timerText.text = $"{zone.StatusText}  {m}:{s:00}";
            }

            if (_promptText != null) _promptText.text = Prompt ?? "";
            if (_flash > 0f)
            {
                _flash = Mathf.Max(0f, _flash - Time.deltaTime * 2.2f);
                _damageFlash.color = new Color(0.8f, 0.1f, 0.1f, _flash * 0.35f);
            }

            // crosshair spread with ADS
            float target = _weapons != null && _weapons.IsAds ? 14f : 24f;
            _crosshair.sizeDelta = Vector2.Lerp(_crosshair.sizeDelta, new Vector2(target, target), Time.deltaTime * 10f);
        }

        private void RefreshAmmo()
        {
            var def = _weapons.Current;
            _ammoText.text = def == null ? "--" : $"{_weapons.Mag} / {_weapons.Reserve}";
            _grenText.text = def == null ? "" : $"{def.displayName.ToUpper()}\nNADE x{_weapons.Grenades}";
        }

        private void RefreshVitals()
        {
            float hp = _vitals.Health / GameConfig.MaxHealth;
            float ar = _vitals.Armor / GameConfig.MaxArmor;
            _hpFill.anchorMax = new Vector2(hp, 1f);
            _armorFill.anchorMax = new Vector2(ar, 1f);
        }

        private void RefreshAlive()
        {
            _aliveText.text = $"ALIVE {_match.AliveCount}   KILLS {_match.KillCount}";
        }

        private int _kfIndex;

        private void PushKillFeed(string msg)
        {
            var t = _killFeed[_kfIndex % _killFeed.Length];
            _kfIndex++;
            t.text = msg;
            t.color = new Color(1f, 0.85f, 0.5f);
            var fader = t.gameObject.GetComponent<KillFeedFade>() ?? t.gameObject.AddComponent<KillFeedFade>();
            fader.timeLeft = 4f;
            RefreshAlive();
        }

        private void ShowResult()
        {
            _resultPanel.gameObject.SetActive(true);
            _resultText.text = _match.ResultText;
            MenuButton.Add(_resultPanel, "BACK TO LOBBY", new Vector2(0.35f, 0.22f), new Vector2(0.65f, 0.32f),
                () => GameRoot.Instance.BackToMenu());
        }
    }

    public class KillFeedFade : MonoBehaviour
    {
        public float timeLeft;
        private Text _t;

        private void Update()
        {
            timeLeft -= Time.deltaTime;
            if (_t == null) _t = GetComponent<Text>();
            _t.color = new Color(_t.color.r, _t.color.g, _t.color.b, Mathf.Clamp01(timeLeft));
        }
    }

    public class MinimapFollow : MonoBehaviour
    {
        private Camera _cam;

        public void Init(Camera cam) => _cam = cam;

        private void LateUpdate()
        {
            var p = MatchController.Instance != null ? MatchController.Instance.PlayerTransform : null;
            var zone = ZoneController.Instance;
            if (p == null || _cam == null) return;
            _cam.transform.position = new Vector3(p.position.x, 120f, p.position.z);
            if (zone != null && _cam.orthographic)
                _cam.orthographicSize = Mathf.Clamp(zone.Radius * 0.75f, 35f, 90f);
        }
    }
}
