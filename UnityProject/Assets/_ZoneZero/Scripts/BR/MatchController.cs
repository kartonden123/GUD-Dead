using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZoneZero
{
    public enum MatchPhase { Menu, Landing, Playing, Ended }

    /// <summary>Owns the match lifecycle: builds the world, spawns the player
    /// and bots, tracks alive count, decides the win/lose and shows the result.</summary>
    public class MatchController : MonoBehaviour
    {
        public static MatchController Instance { get; private set; }

        public MatchPhase Phase { get; private set; } = MatchPhase.Menu;
        public int AliveCount { get; private set; }
        public int KillCount { get; private set; }
        public float MatchTime { get; private set; }
        public string ResultText { get; private set; } = "";

        public PlayerController PlayerController { get; private set; }
        public Transform PlayerTransform => PlayerController != null ? PlayerController.transform : null;
        public CharacterVitals PlayerVitals { get; private set; }
        public List<GameObject> Bots { get; } = new List<GameObject>();

        public event Action<int> OnAliveChanged;
        public event Action<string> OnKillFeed;   // e.g. "You knocked out Bot_14"
        public event Action OnMatchEnded;

        private WorldBuilder _world;
        private LootManager _loot;
        private GameObject _playerGo;
        private GameObject _botPrefab;

        private void Awake()
        {
            Instance = this;
            _botPrefab = Resources.Load<GameObject>("Prefabs/Bot");
        }

        public void StartMatch()
        {
            Phase = MatchPhase.Landing;
            AliveCount = GameConfig.TotalPlayers;
            KillCount = 0;
            MatchTime = 0f;

            _world = gameObject.AddComponent<WorldBuilder>();
            var ground = _world.Build();
            var terrain = ground.GetComponent<Terrain>();

            // ---- local player
            var playerPrefab = Resources.Load<GameObject>("Prefabs/PlayerFP");
            _playerGo = Instantiate(playerPrefab, Vector3.zero, Quaternion.identity);
            var drop = _world.RandomGroundPoint(new System.Random());
            drop.y = _world.GroundHeight(drop) + 1f;
            _playerGo.transform.position = drop;
            PlayerController = _playerGo.GetComponent<PlayerController>();
            PlayerVitals = _playerGo.GetComponent<CharacterVitals>();
            PlayerVitals.OnDied += OnPlayerDied;

            // ---- zone
            var zoneGo = new GameObject("Zone");
            var wallPrefab = Resources.Load<GameObject>("Prefabs/ZoneWall");
            var wall = wallPrefab != null ? Instantiate(wallPrefab) : null;
            var zone = zoneGo.AddComponent<ZoneController>();
            zone.Setup(new Vector3(GameConfig.MapSize / 2f, 0f, GameConfig.MapSize / 2f), GameConfig.ZoneStartRadius, wall != null ? wall.transform : null);

            // ---- bots
            var botRng = new System.Random(99);
            for (int i = 0; i < GameConfig.TotalPlayers - 1; i++)
            {
                var bot = Instantiate(_botPrefab, Vector3.zero, Quaternion.identity);
                var bc = bot.GetComponent<BotController>();
                bc.BotId = i;
                bc.BotName = "Bot_" + i;
                var p = _world.RandomGroundPoint(botRng);
                p.y = _world.GroundHeight(p) + 0.1f;
                bot.transform.position = p;
                bot.GetComponent<CharacterVitals>().ResetVitals(0f);
                Bots.Add(bot);
            }

            // ---- loot & vehicles
            _loot = gameObject.AddComponent<LootManager>();
            _loot.SpawnAll(_playerGo.transform, _world);
            _world.SpawnJeeps(GameConfig.JeepsOnMap);

            Phase = MatchPhase.Playing;
            Sfx.Music("music_combat_loop", 0.22f);
            TouchControls.Build(transform);
            TouchControls.Enabled = true;
            OnAliveChanged?.Invoke(AliveCount);
        }

        private void Update()
        {
            if (Phase != MatchPhase.Playing) return;
            MatchTime += Time.deltaTime;
        }

        public void NotifyBotDeath(int botId, int attackerId)
        {
            AliveCount = Mathf.Max(1, AliveCount - 1);
            if (attackerId == -1)
            {
                KillCount++;
                OnKillFeed?.Invoke("You knocked out Bot_" + botId);
            }
            else if (attackerId >= 0)
            {
                OnKillFeed?.Invoke("Bot_" + attackerId + " knocked out Bot_" + botId);
            }
            OnAliveChanged?.Invoke(AliveCount);
            if (AliveCount <= 1 && Phase == MatchPhase.Playing) EndMatch(true);
        }

        private void OnPlayerDied(int attackerId)
        {
            if (Phase != MatchPhase.Playing) return;
            AliveCount = Mathf.Max(1, AliveCount - 1);
            OnKillFeed?.Invoke(attackerId == -2 ? "The zone consumed you" : "You were eliminated");
            TouchControls.Enabled = false;
            EndMatch(false);
        }

        private void EndMatch(bool won)
        {
            Phase = MatchPhase.Ended;
            ResultText = won
                ? $"VICTORY!  #1 of {GameConfig.TotalPlayers}  |  Kills: {KillCount}  |  {FormatTime(MatchTime)}"
                : $"DEFEAT  |  Place: {AliveCount} of {GameConfig.TotalPlayers}  |  Kills: {KillCount}";
            Sfx.Music(null);
            Sfx.Play(won ? "sfx_pickup" : "sfx_zone_alert", null, 0.8f);
            TouchControls.Enabled = false;
            OnMatchEnded?.Invoke();
        }

        private static string FormatTime(float t)
        {
            int m = (int)(t / 60f);
            int s = (int)(t % 60f);
            return $"{m}:{s:00}";
        }
    }
}
