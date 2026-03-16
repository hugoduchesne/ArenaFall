using System;
using UnityEngine;

public class RangeDetector : MonoBehaviour
{

    [SerializeField] private float detectionRadius = 10f;
    [SerializeField] private LayerMask targetLayerMask;

    [SerializeField] private bool showDebugVisuals = true;


    public GameObject target
    {
        get;
        set;
    }


    public GameObject UpdateDetector()
    {
        Collider[] colliders = Physics.OverlapSphere(transform.position, detectionRadius, targetLayerMask);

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

    private void OnDrawGizmos()
    {
        if (!showDebugVisuals || this.enabled == false) return;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }
    

    // Update is called once per frame

}
