using System.Collections;
using UnityEngine;

public class LavaSmokePoint : MonoBehaviour
{
    [SerializeField] private PooledVFX smokePrefab;
    private PooledVFX _instance;

    private IEnumerator Start()
    {
        yield return null;

        if (smokePrefab == null || VFXPool.Instance == null)
            yield break;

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