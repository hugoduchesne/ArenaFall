// Assets/Scripts/VFX/VFXTester.cs
using UnityEngine;
using UnityEngine.InputSystem;

public class VFXTester : MonoBehaviour
{
    [SerializeField] private PooledVFX prefab;
    [SerializeField] private int warmup = 10;

    private void Start()
    {
        VFXPool.Instance.Warmup(prefab, warmup, maxSize: 100);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            var pos = transform.position + transform.forward * 2f;
            VFXPool.Instance.Spawn(prefab, pos, Quaternion.identity);
        }
    }
}