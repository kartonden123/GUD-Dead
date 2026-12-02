using System;
using UnityEngine;

namespace ZoneZero
{
    /// <summary>The shrinking storm circle: phased waits and collapses, damage
    /// outside the radius, plus a translucent wall visual. Drives the HUD timer.</summary>
    public class ZoneController : MonoBehaviour
    {
        public static ZoneController Instance { get; private set; }

        public Vector3 Center { get; private set; }
        public float Radius { get; private set; }
        public int Phase { get; private set; } = -1;
        public float PhaseTimeLeft { get; private set; }
        public bool Waiting => PhaseTimeLeft > 0f && _collapsing <= 0f;
        public string StatusText { get; private set; } = "";

        public event Action OnZoneChanged;

        private float _collapsing;           // >0 while the wall is moving this phase
        private Vector3 _fromCenter, _toCenter;
        private float _fromRadius, _toRadius;
        private Transform _wall;
        private float _alertCooldown;

        private void Awake() => Instance = this;

        public void Setup(Vector3 center, float radius, Transform wallPrefabInstance)
        {
            Center = center;
            Radius = radius;
            _wall = wallPrefabInstance;
            if (_wall != null)
            {
                _wall.SetParent(transform, false);
                _wall.position = center;
                _wall.localScale = new Vector3(radius * 2f, GameConfig.MapSize, radius * 2f);
            }
            Phase = 0;
            PhaseTimeLeft = GameConfig.ZonePhaseWait[0];
            StatusText = "ZONE SHRINKS IN";
        }

        private void Update()
        {
            if (_collapsing > 0f)
            {
                _collapsing -= Time.deltaTime;
                float t = 1f - Mathf.Clamp01(_collapsing / CollapseDuration(Phase));
                Center = Vector3.Lerp(_fromCenter, _toCenter, t);
                Radius = Mathf.Lerp(_fromRadius, _toRadius, t);
                if (_wall != null)
                {
                    _wall.position = Center;
                    _wall.localScale = new Vector3(Radius * 2f, GameConfig.MapSize, Radius * 2f);
                }
                if (_collapsing <= 0f)
                {
                    Phase++;
                    if (Phase < GameConfig.ZonePhaseWait.Length)
                    {
                        PhaseTimeLeft = GameConfig.ZonePhaseWait[Phase];
                        StatusText = "ZONE SHRINKS IN";
                    }
                    else
                    {
                        PhaseTimeLeft = 0f;
                        StatusText = "FINAL ZONE";
                    }
                    OnZoneChanged?.Invoke();
                }
            }
            else if (Phase < GameConfig.ZonePhaseWait.Length)
            {
                PhaseTimeLeft -= Time.deltaTime;
                if (PhaseTimeLeft <= 0f) BeginCollapse();
            }

            ApplyZoneDamage();
            _alertCooldown -= Time.deltaTime;
        }

        private static float CollapseDuration(int phase)
        {
            int i = Mathf.Clamp(phase, 0, GameConfig.ZonePhaseDurations.Length - 1);
            return GameConfig.ZonePhaseDurations[i];
        }

        private void BeginCollapse()
        {
            Phase = Mathf.Clamp(Phase, 0, GameConfig.ZonePhaseWait.Length - 1);
            _fromCenter = Center;
            _fromRadius = Radius;
            _toRadius = Mathf.Max(GameConfig.ZoneMinRadius, Radius * Random.Range(0.52f, 0.62f));
            var ang = Random.value * Mathf.PI * 2f;
            var shift = Random.value * (Radius - _toRadius) * 0.6f;
            _toCenter = Center + new Vector3(Mathf.Cos(ang) * shift, 0f, Mathf.Sin(ang) * shift);
            _collapsing = CollapseDuration(Phase);
            PhaseTimeLeft = _collapsing;
            StatusText = "ZONE SHRINKING";
            if (_alertCooldown <= 0f)
            {
                Sfx.Play("sfx_zone_alert", null, 0.6f);
                _alertCooldown = 5f;
            }
        }

        private void ApplyZoneDamage()
        {
            int idx = Mathf.Clamp(Phase, 0, GameConfig.ZonePhaseWait.Length - 1);
            float dps = Mathf.Lerp(GameConfig.ZoneDpsStart, GameConfig.ZoneDpsEnd, idx / (float)(GameConfig.ZonePhaseWait.Length - 1));
            var player = MatchController.Instance != null ? MatchController.Instance.PlayerVitals : null;
            if (player != null && player.IsAlive)
            {
                float d = Vector3.Distance(new Vector3(player.transform.position.x, 0f, player.transform.position.z), new Vector3(Center.x, 0f, Center.z));
                if (d > Radius) player.TakeDamage(dps * Time.deltaTime, player.transform.position + Vector3.up, Vector3.up, -2, false);
            }
            if (MatchController.Instance == null) return;
            foreach (var bot in MatchController.Instance.Bots)
            {
                if (bot == null || !bot.activeSelf) continue;
                var vit = bot.GetComponent<CharacterVitals>();
                if (vit == null || !vit.IsAlive) continue;
                float d = Vector3.Distance(new Vector3(bot.transform.position.x, 0f, bot.transform.position.z), new Vector3(Center.x, 0f, Center.z));
                if (d > Radius) vit.TakeDamage(dps * Time.deltaTime * 0.8f, bot.transform.position + Vector3.up, Vector3.up, -2, false);
            }
        }
    }
}
