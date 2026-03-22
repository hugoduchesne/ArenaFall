using UnityEngine;

[RequireComponent(typeof(EnemyInfo))]
public class RangeDetector : MonoBehaviour
{
    
    [SerializeField] private LayerMask targetLayerMask;
    
    [SerializeField] private bool showDebugVisuals = true;

    private EnemyHealtManager _enemyHealthManager;
    private EnemyInfo _enemyInfo;
    
    public GameObject target
    {
        get;
        set;
    }

    private void Awake()
    {
        _enemyHealthManager = GetComponent<EnemyHealtManager>();
        _enemyInfo = GetComponent<EnemyInfo>();
    }


    public GameObject UpdateDetector(GameObject activeTarget)
    {
        Collider[] colliders = Physics.OverlapSphere(transform.position, _enemyInfo.GetDetectionRange(), targetLayerMask);
        
        return HandleSelection(colliders, activeTarget);
    }

    private void OnDrawGizmos()
    {
        if (!showDebugVisuals || this.enabled == false) return;
        Gizmos.DrawWireSphere(transform.position, _enemyInfo.GetDetectionRange());
    }


    private GameObject HandleSelection(Collider[] colliders, GameObject activeTarget)
    {
        GameObject currentThreat = _enemyHealthManager != null ? _enemyHealthManager.GetCurrentThreat() : null;

        if (currentThreat != null)
        {
            for (int i = 0; i < colliders.Length; i++)
            {
                GameObject detectedObject = colliders[i].transform.root.gameObject;
                if (detectedObject == currentThreat)
                {
                    target = currentThreat;
                    return target;
                }
            }
        }
        
        if (activeTarget != null)
        {
            for (int i = 0; i < colliders.Length; i++)
            {
                GameObject detectedObject = colliders[i].transform.root.gameObject;
                if (detectedObject == activeTarget)
                {
                    target = activeTarget;
                    return target;
                }
            }
        }

        if (colliders.Length > 0)
        {
            target = colliders[0].transform.root.gameObject;
        }
        else
        {
            target = null;
        }
        
        return target;
    }

}
