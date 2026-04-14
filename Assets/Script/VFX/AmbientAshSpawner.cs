using UnityEngine;

public class AmbientAshSpawner : MonoBehaviour
{
    [SerializeField] private PooledVFX ashPrefab;
    [SerializeField] private int warmup = 1;
    private PooledVFX _instance;

    private void Start()
    {
        if (ashPrefab == null || VFXPool.Instance == null) return;

        _instance = VFXPool.Instance.Spawn(ashPrefab, transform.position, Quaternion.identity);
    }
}