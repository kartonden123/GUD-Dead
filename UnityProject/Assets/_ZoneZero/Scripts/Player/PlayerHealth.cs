using System;
using UnityEngine;

namespace ZoneZero
{
    /// <summary>Health + armor for any character. Armor soaks 60% of incoming
    /// damage while it lasts. Raises OnDamaged/OnDied for HUD and match logic.</summary>
    public class CharacterVitals : MonoBehaviour, IDamageable
    {
        public float Health { get; private set; } = GameConfig.MaxHealth;
        public float Armor { get; private set; } = 0f;
        public bool IsAlive { get; private set; } = true;
        public int TeamId { get; set; } = -1;   // -1 = local player, >=0 bot index

        public event Action<float, float> OnVitalsChanged;   // (health, armor)
        public event Action<Vector3, Vector3> OnDamaged;     // (point, dir)
        public event Action<int> OnDied;                     // attackerId

        private bool _isPlayer;

        private void Awake() => _isPlayer = GetComponent<PlayerController>() != null;

        public void ResetVitals(float armor)
        {
            Health = GameConfig.MaxHealth;
            Armor = armor;
            IsAlive = true;
            OnVitalsChanged?.Invoke(Health, Armor);
        }

        public void AddHealth(float amount)
        {
            if (!IsAlive) return;
            Health = Mathf.Min(GameConfig.MaxHealth, Health + amount);
            OnVitalsChanged?.Invoke(Health, Armor);
        }

        public void AddArmor(float amount)
        {
            if (!IsAlive) return;
            Armor = Mathf.Min(GameConfig.MaxArmor, Armor + amount);
            OnVitalsChanged?.Invoke(Health, Armor);
        }

        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 dir, int attackerId, bool headshot)
        {
            if (!IsAlive) return;
            float dmg = headshot ? amount * 1.6f : amount;
            if (Armor > 0f)
            {
                float soaked = Mathf.Min(Armor, dmg * 0.6f);
                Armor -= soaked;
                dmg -= soaked;
            }
            Health -= dmg;
            OnDamaged?.Invoke(hitPoint, dir);
            OnVitalsChanged?.Invoke(Health, Armor);
            if (_isPlayer) Fx.Spawn("FX_Hurt", hitPoint, Quaternion.LookRotation(-dir), 0.4f);
            if (Health <= 0f)
            {
                IsAlive = false;
                OnDied?.Invoke(attackerId);
            }
        }
    }
}
