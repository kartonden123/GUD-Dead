using System.Collections.Generic;
using UnityEngine;

namespace ZoneZero
{
    /// <summary>Static pool for transient VFX: tracers, muzzle flashes, impacts,
    /// explosions. Prefabs live in Resources/Prefabs and are created by the
    /// editor bootstrap; on device they are instantiated once and recycled.</summary>
    public static class Fx
    {
        private static readonly Dictionary<string, Queue<GameObject>> Pools = new Dictionary<string, Queue<GameObject>>();
        private static Transform _root;

        private static Transform Root
        {
            get
            {
                if (_root == null)
                {
                    var go = new GameObject("~FxPool");
                    Object.DontDestroyOnLoad(go);
                    _root = go.transform;
                }
                return _root;
            }
        }

        public static void Spawn(string prefabName, Vector3 pos, Quaternion rot, float lifeTime)
        {
            var go = Get(prefabName);
            if (go == null) return;
            go.transform.SetPositionAndRotation(pos, rot);
            go.SetActive(true);
            var host = go.GetComponent<FxLifetime>() ?? go.AddComponent<FxLifetime>();
            host.life = lifeTime;
            host.OnSpawned();
        }

        private static GameObject Get(string prefabName)
        {
            Queue<GameObject> q;
            if (!Pools.TryGetValue(prefabName, out q))
            {
                q = new Queue<GameObject>();
                Pools[prefabName] = q;
            }
            while (q.Count > 0)
            {
                var g = q.Dequeue();
                if (g != null) return g;
            }
            var prefab = Resources.Load<GameObject>("Prefabs/" + prefabName);
            if (prefab == null)
            {
                Debug.LogWarning("Fx prefab missing: " + prefabName);
                return null;
            }
            var go = Object.Instantiate(prefab, Root);
            return go;
        }

        public static void Recycle(string prefabName, GameObject go)
        {
            go.SetActive(false);
            Queue<GameObject> q;
            if (!Pools.TryGetValue(prefabName, out q)) { q = new Queue<GameObject>(); Pools[prefabName] = q; }
            q.Enqueue(go);
        }
    }

    /// <summary>Attached to every pooled FX instance; hides it after `life` seconds.</summary>
    public class FxLifetime : MonoBehaviour
    {
        [HideInInspector] public float life = 1f;
        private float _t;
        private ParticleSystem _ps;

        public void OnSpawned()
        {
            _t = 0f;
            if (_ps == null) _ps = GetComponent<ParticleSystem>();
            if (_ps != null) _ps.Play(true);
        }

        private void Update()
        {
            _t += Time.deltaTime;
            if (_t >= life) Fx.Recycle(name.Replace("(Clone)", string.Empty), gameObject);
        }
    }
}
