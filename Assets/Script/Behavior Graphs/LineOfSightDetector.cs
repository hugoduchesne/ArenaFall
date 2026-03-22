using UnityEngine;

[RequireComponent(typeof(EnemyInfo))]
public class LineOfSightDetector : MonoBehaviour
{
    [SerializeField] private float detectionHeight = 0.3f;
    [SerializeField] private bool showDebugInfo = true;
    [SerializeField] private LayerMask lineOfSightMask;

    private EnemyInfo _enemyInfo;

    private void Awake()
    {
        _enemyInfo = GetComponent<EnemyInfo>();
    }

    public GameObject PerformDetection(GameObject target)
    {
        if (target == null)
        {
            return null;
        }

        Vector3 origin = transform.position + Vector3.up * detectionHeight;
        Vector3 targetPoint = target.transform.position + Vector3.up * 1.0f;
        float distance = Vector3.Distance(origin, targetPoint);
        
        RaycastHit hit;
        Vector3 direction = target.transform.position - transform.position;
        
        //Debug.Log("LOS Condition: Checking target " + target.name);
        if (Physics.Raycast(origin, direction, out hit, Mathf.Min(distance, _enemyInfo.GetDetectionRange()), lineOfSightMask))
        {
            //Debug.Log("isRacatcast");
            //Debug.Log("First hit: " + hit.collider.gameObject.name);
            
            if (showDebugInfo && enabled)
            {
                Debug.DrawLine(origin, hit.point, hit.collider.transform.root.gameObject == target ? Color.green : Color.red);
            }

            // Si le premier objet touché est le joueur, on le voit
            if (hit.collider.transform.root.gameObject == target)
            {
                return target;
            }

            // Sinon un mur ou autre obstacle bloque la vue
            return null;
        }

        if (showDebugInfo && enabled)
        {
            Debug.DrawRay(origin, direction * Mathf.Min(distance, _enemyInfo.GetDetectionRange()), Color.red);
        }

        return null;
    }
}