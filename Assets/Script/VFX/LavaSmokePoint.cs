using UnityEngine;

public class LavaSmokePoint : MonoBehaviour
{
    [SerializeField] private PooledVFX smokePrefab;
    [SerializeField] private int warmup = 1;
    [SerializeField] private int maxSize = 32;

    private PooledVFX _instance;

    private void Start()
    {
        if (smokePrefab == null || VFXPool.Instance == null)
            return;

        _instance = VFXPool.Instance.Spawn(
            smokePrefab,
            transform.position,
            transform.rotation,
            transform
        );
    }

    private void OnDisable()
    {
        if (_instance != null)
        {
            _instance.StopAndRelease();
            _instance = null;
        }
    }
}