using UnityEngine;

public class VFXSceneBootstrap : MonoBehaviour 
{
    [SerializeField] private PooledVFX smokeLoopPrefab;
    [SerializeField] private int smokePointsCount = 11;

    [SerializeField] private PooledVFX ashPrefab;

    private void Awake()
    {
        if (VFXPool.Instance == null) return;

        if (smokeLoopPrefab != null)
            VFXPool.Instance.Warmup(smokeLoopPrefab, count: smokePointsCount, maxSize: smokePointsCount);

        if (ashPrefab != null)
            VFXPool.Instance.Warmup(ashPrefab, count: 1, maxSize: 2);
    }
}