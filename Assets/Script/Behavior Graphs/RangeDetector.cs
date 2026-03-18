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


    public GameObject UpdateDetector(GameObject activeTarget)
    {
        Collider[] colliders = Physics.OverlapSphere(transform.position, detectionRadius, targetLayerMask);
        
        return HandleSelection(colliders, activeTarget);
    }

    private void OnDrawGizmos()
    {
        if (!showDebugVisuals || this.enabled == false) return;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }


    private GameObject HandleSelection(Collider[] colliders, GameObject activeTarget)
    {
        //ici on cheque en premier que si le collider est celui du joueur initial (pour pas changer a chaque frame de cible)
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i].transform.root.gameObject == activeTarget) return activeTarget;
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
