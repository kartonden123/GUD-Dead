using UnityEngine;

namespace ZoneZero
{
    /// <summary>Lightweight battle-royale bot: wanders inside the safe zone,
    /// engages the nearest visible target with inaccurate hitscan fire, keeps
    /// out of the storm, dies and drops its slot from the alive counter.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class BotController : MonoBehaviour
    {
        public int BotId { get; set; }
        public string BotName { get; set; } = "Bot";

        private CharacterVitals _vitals;
        private CharacterController _cc;
        private Transform _visual;
        private float _velY;
        private float _repathT;
        private float _fireCooldown;
        private float _burstLeft;
        private Vector3 _target;
        private Transform _targetEnemy;
        private float _enemyScanT;
        private static readonly Color[] SkinTints =
        {
            new Color(0.85f, 0.85f, 0.85f), new Color(0.8f, 0.72f, 0.6f),
            new Color(0.6f, 0.65f, 0.75f), new Color(0.75f, 0.8f, 0.7f),
        };

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _vitals = GetComponent<CharacterVitals>();
            _vitals.OnDied += OnDied;
            _visual = transform.Find("Visual");
            if (_visual != null)
            {
                var rnd = SkinTints[Random.Range(0, SkinTints.Length)];
                foreach (var r in _visual.GetComponentsInChildren<Renderer>())
                {
                    var m = new Material(r.sharedMaterial);
                    m.color = Color.Lerp(m.color, rnd, 0.5f);
                    r.material = m;
                }
            }
        }

        public void Respawn(Vector3 pos)
        {
            transform.position = pos;
            _vitals.ResetVitals(Random.value < 0.4f ? 50f : 0f);
        }

        private void OnDied(int attackerId)
        {
            if (MatchController.Instance != null)
                MatchController.Instance.NotifyBotDeath(BotId, attackerId);
            Fx.Spawn("FX_HitSpark", transform.position + Vector3.up, Quaternion.identity, 0.5f);
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!_vitals.IsAlive) return;
            var zone = ZoneController.Instance;
            if (zone == null) return;

            _enemyScanT -= Time.deltaTime;
            if (_enemyScanT <= 0f) { ScanForEnemy(); _enemyScanT = 0.7f; }

            // steer for the safe zone when outside or close to the edge
            float distFromCenter = Vector3.Distance(transform.position, zone.Center);
            if (distFromCenter > zone.Radius - 6f)
            {
                _target = zone.Center + Random.insideUnitSphere * (zone.Radius * 0.5f);
                _target.y = transform.position.y;
            }

            // re-pick a wander destination
            _repathT -= Time.deltaTime;
            if (_repathT <= 0f)
            {
                _repathT = Random.Range(3f, 7f);
                var ang = Random.value * Mathf.PI * 2f;
                var r = Mathf.Sqrt(Random.value) * (zone.Radius - 10f);
                _target = zone.Center + new Vector3(Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r);
            }

            Vector3 dest = _targetEnemy != null ? _targetEnemy.position : _target;
            var to = dest - transform.position;
            to.y = 0f;
            bool fighting = _targetEnemy != null && Vector3.Distance(transform.position, _targetEnemy.position) < 45f;

            float speed = fighting ? GameConfig.PlayerWalkSpeed * 0.6f : GameConfig.PlayerWalkSpeed;
            if (to.magnitude > (fighting ? 18f : 1.5f))
            {
                var step = to.normalized * speed * Time.deltaTime;
                _cc.Move(step + Vector3.down * 4f * Time.deltaTime);
                if (to.magnitude > 0.1f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to.normalized), Time.deltaTime * 6f);
            }

            _fireCooldown -= Time.deltaTime;
            if (fighting && _fireCooldown <= 0f) FireAt(_targetEnemy.position + Vector3.up * 1.2f);
        }

        private void ScanForEnemy()
        {
            _targetEnemy = null;
            float best = 55f;
            var player = MatchController.Instance != null ? MatchController.Instance.PlayerTransform : null;
            if (player != null && player.gameObject.activeSelf)
            {
                float d = Vector3.Distance(transform.position, player.position);
                if (d < best && HasLineOfSight(player.position + Vector3.up)) { _targetEnemy = player; best = d; }
            }
            foreach (var bot in MatchController.Instance.Bots)
            {
                if (bot == null || !bot.activeSelf || bot == gameObject) continue;
                float d = Vector3.Distance(transform.position, bot.transform.position);
                if (d < best && HasLineOfSight(bot.transform.position + Vector3.up))
                {
                    _targetEnemy = bot.transform;
                    best = d;
                }
            }
        }

        private bool HasLineOfSight(Vector3 targetPos)
        {
            var from = transform.position + Vector3.up * 1.5f;
            return !Physics.Linecast(from, targetPos);
        }

        private void FireAt(Vector3 aimPoint)
        {
            // burst fire: 3 rounds, then a pause
            if (_burstLeft <= 0f) _burstLeft = 3;
            _burstLeft--;
            _fireCooldown = _burstLeft > 0 ? 0.14f : Random.Range(1.1f, 2.4f);

            var from = transform.position + Vector3.up * 1.45f + transform.forward * 0.8f;
            var dir = (aimPoint - from).normalized;
            dir = Quaternion.Euler(Random.Range(-3.5f, 3.5f), Random.Range(-3.5f, 3.5f), 0f) * dir;

            Sfx.Play("sfx_bot_shot_distant", from, Mathf.Clamp01(1f - Vector3.Distance(from, Camera.main.transform.position) / 90f), 1.05f);
            Fx.Spawn("FX_Muzzle", from, Quaternion.LookRotation(dir), 0.06f);

            if (Physics.Raycast(from, dir, out var hit, 100f))
            {
                Fx.Spawn("FX_Tracer", from, Quaternion.LookRotation(hit.point - from), 0.08f);
                var vit = hit.collider.GetComponentInParent<CharacterVitals>();
                if (vit != null && vit.IsAlive)
                    vit.TakeDamage(Random.Range(9f, 15f), hit.point, dir, BotId, hit.collider.CompareTag("Head"));
                else
                    Fx.Spawn("FX_Impact", hit.point, Quaternion.LookRotation(hit.normal), 0.4f);
            }
        }
    }
}
