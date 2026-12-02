using UnityEngine;
using UnityEngine.SceneManagement;

namespace ZoneZero
{
    /// <summary>Scene entry point: shows the main menu, starts matches, cleans
    /// up between rounds. Everything else is created on demand.</summary>
    public class GameRoot : MonoBehaviour
    {
        public static GameRoot Instance { get; private set; }

        private MainMenuUi _menu;
        private MatchController _match;

        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
        }

        private void Start()
        {
            ShowMenu();
        }

        public void ShowMenu()
        {
            TouchControls.Enabled = false;
            Sfx.Music("music_menu_loop", 0.4f);
            if (_menu == null) _menu = MainMenuUi.Build(this);
            else _menu.gameObject.SetActive(true);
        }

        public void StartMatch()
        {
            if (_menu != null) Destroy(_menu.gameObject);
            var old = GameObject.Find("~Ambience");
            if (old != null) Destroy(old);
            var ambient = new GameObject("~Ambience");
            var src = ambient.AddComponent<AudioSource>();
            src.clip = Sfx.Load("sfx_ambient_wind");
            src.loop = true;
            src.volume = 0.25f;
            src.Play();
            DontDestroyOnLoad(ambient);

            var matchGo = new GameObject("~Match");
            _match = matchGo.AddComponent<MatchController>();
            _match.StartMatch();
        }

        public void BackToMenu()
        {
            TouchControls.Enabled = false;
            Sfx.Music(null);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
