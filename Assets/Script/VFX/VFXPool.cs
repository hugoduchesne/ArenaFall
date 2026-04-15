using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class VFXPool : MonoBehaviour
{
    public static VFXPool Instance { get; private set; }

        [Header("Defaults")]
        [SerializeField] private int defaultWarmup = 8;
        [SerializeField] private int defaultMaxSize = 64;

        private class PoolData
        {
            public readonly Queue<PooledVFX> inactive = new();
            public int totalCreated;
            public int maxSize;
        }

        private readonly Dictionary<PooledVFX, PoolData> _pools = new();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void Warmup(PooledVFX prefab, int count = -1, int maxSize = -1)
        {
            if (prefab == null) return;

            var pool = GetOrCreatePool(prefab);
            if (count < 0) count = defaultWarmup;
            if (maxSize > 0) pool.maxSize = maxSize;

            for (int i = 0; i < count; i++)
            {
                var inst = CreateInstance(prefab, pool);
                Release(inst); // push into inactive
            }
        }

        public PooledVFX Spawn(PooledVFX prefab, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            if (prefab == null) return null;

            var pool = GetOrCreatePool(prefab);

            PooledVFX inst = null;
            while (pool.inactive.Count > 0 && inst == null)
                inst = pool.inactive.Dequeue(); // (au cas où un item a été détruit)

            if (inst == null)
            {
                if (pool.totalCreated >= pool.maxSize)
                {
                    // Sécurité anti-bug : évite l’infini si on oublie de Release.
                    Debug.LogWarning($"[VFXPool] MaxSize reached for prefab '{prefab.name}'. Consider increasing max or ensure Release is called.");
                    return null;
                }
                inst = CreateInstance(prefab, pool);
            }

            inst.transform.SetParent(parent, worldPositionStays: false);
            inst.transform.SetPositionAndRotation(position, rotation);

            inst.gameObject.SetActive(true);
            inst.OnSpawned(this, prefab);

            return inst;
        }

        public void Release(PooledVFX instance)
        {
            if (instance == null) return;
            if (instance.IsReleased) return;

            instance.OnReleased();

            instance.gameObject.SetActive(false);

            // Ne PAS reparent pendant OnDisable d’un parent
            StartCoroutine(ReparentNextFrame(instance));

            var prefab = instance.OriginPrefab;
            if (prefab == null)
            {
                Destroy(instance.gameObject);
                return;
            }

            var pool = GetOrCreatePool(prefab);
            pool.inactive.Enqueue(instance);
        }
        
        private IEnumerator ReparentNextFrame(PooledVFX instance)
        {
            yield return null;

            // Unity-null safe
            if (instance != null)
                instance.transform.SetParent(transform, worldPositionStays: false);
        }

        private PoolData GetOrCreatePool(PooledVFX prefab)
        {
            if (!_pools.TryGetValue(prefab, out var pool))
            {
                pool = new PoolData { totalCreated = 0, maxSize = defaultMaxSize };
                _pools.Add(prefab, pool);
            }
            return pool;
        }

        private PooledVFX CreateInstance(PooledVFX prefab, PoolData pool)
        {
            var inst = Instantiate(prefab, transform);
            inst.gameObject.SetActive(false);
            pool.totalCreated++;
            return inst;
        }
}
