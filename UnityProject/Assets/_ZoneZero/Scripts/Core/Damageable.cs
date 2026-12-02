using UnityEngine;

namespace ZoneZero
{
    /// <summary>Anything that can take damage: local player, bots, vehicles.</summary>
    public interface IDamageable
    {
        void TakeDamage(float amount, Vector3 hitPoint, Vector3 dir, int attackerId, bool headshot);
        bool IsAlive { get; }
    }
}
