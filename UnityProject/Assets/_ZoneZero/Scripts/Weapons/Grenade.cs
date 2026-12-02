using UnityEngine;

namespace ZoneZero
{
    /// <summary>Thrown grenade: ballistic arc, 3s fuse, radial damage + VFX.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Grenade : MonoBehaviour
    {
        public float Damage = 110f;
        public float Radius = 7f;
        public float Fuse = 3f;

        private float _t;
        private bool _exploded;
        private int _ownerId;

        public void Launch(Vector3 velocity, int ownerId)
        {
            var rb = GetComponent<Rigidbody>();
            rb.velocity = velocity;
            rb.angularVelocity = Random.insideUnitSphere * 4f;
            _ownerId = ownerId;
        }

        private void Update()
        {
            _t += Time.deltaTime;
            if (_t >= Fuse && !_exploded) Explode();
        }

        private void Explode()
        {
            _exploded = true;
            Fx.Spawn("FX_Explosion", transform.position, Quaternion.identity, 1.6f);
            Sfx.Play("sfx_explosion", transform.position, 1f, 1f, 120f);

            var hits = Physics.OverlapSphere(transform.position, Radius);
            foreach (var hit in hits)
            {
                var vit = hit.GetComponentInParent<CharacterVitals>();
                if (vit == null || !vit.IsAlive) continue;
                var dir = (hit.transform.position + Vector3.up) - transform.position;
                float dist = dir.magnitude;
                if (dist > Radius) continue;
                bool blocked = Physics.Linecast(transform.position, hit.transform.position + Vector3.up * 0.5f);
                if (blocked && dist > 1.5f) continue;
                float dmg = Damage * (1f - dist / Radius);
                vit.TakeDamage(dmg, hit.transform.position + Vector3.up * 0.5f, dir.normalized, _ownerId, false);
            }
            Destroy(gameObject);
        }
    }
}
