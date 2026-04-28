using System;
using System.Collections.Generic;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
using UnityEngine.AI;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Navigation", story: "[self] navigates to [Target] on this [Surface]", category: "Action", id: "585f80bceb8b16c77caa01d7c9a71cd6")]
public partial class NavigationAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<GameObject> Target;
    [SerializeReference] public BlackboardVariable<GameObject> Surface;

    public float MaxSpeed = 3.5f;
    public float Acceleration = 12f;
    public float RotationSpeed = 12f;
    public float WaypointReachDistance = 0.35f;
    public float AttackRange = 2.0f;

    public float RepathInterval = 0.15f;
    public float RepathTargetMovedThreshold = 0.35f;

    public float ShortcutSampleDistance = 1.0f;
    public int MaxShortcutChecksPerRepath = 64;

    private GridNavSurface _surfaceGraph;
    private List<Vector3> _currentPath;
    private int _currentWaypointIndex;
    private float _lastRepathTime;
    private Vector3 _lastTargetPosition;
    private float _currentSpeed;
    private Animator _animator;

    protected override Status OnStart()
    {
        if (Self?.Value == null)
        {
            Debug.LogWarning("NavigationAction: Self est null.");
            return Status.Failure;
        }

        if (Target?.Value == null)
        {
            Debug.LogWarning("NavigationAction: Target est null.");
            return Status.Failure;
        }

        if (Surface?.Value == null)
        {
            Debug.LogWarning("NavigationAction: Surface est null.");
            return Status.Failure;
        }

        _surfaceGraph = Surface.Value.GetComponent<GridNavSurface>();
        if (_surfaceGraph == null)
        {
            Debug.LogWarning("NavigationAction: GridNavSurface introuvable sur Surface.");
            return Status.Failure;
        }

        if (!_surfaceGraph.IsBuilt)
            _surfaceGraph.BuildGraph();

        _lastTargetPosition = Target.Value.transform.position;
        _lastRepathTime = -999f;
        _currentSpeed = 0f;
        _animator = Self.Value.GetComponentInChildren<Animator>();

        return RebuildPath() ? Status.Running : Status.Failure;
    }

    protected override Status OnUpdate()
    {
        if (Self?.Value == null || Target?.Value == null || _surfaceGraph == null)
            return Status.Failure;

        Transform selfTransform = Self.Value.transform;
        Transform targetTransform = Target.Value.transform;

        Vector3 toTarget = targetTransform.position - selfTransform.position;
        toTarget.y = 0f;
        float distToTarget = toTarget.magnitude;

        if (distToTarget <= AttackRange)
        {
            _currentSpeed = 0f;
            _animator?.SetFloat("SpeedMagnitude", 0f);
            return Status.Success;
        }

        bool shouldRepath =
            Time.time - _lastRepathTime >= RepathInterval &&
            Vector3.Distance(_lastTargetPosition, targetTransform.position) >= RepathTargetMovedThreshold;

        if (shouldRepath)
        {
            _lastTargetPosition = targetTransform.position;
            _lastRepathTime = Time.time;
            RebuildPath(true);
        }

        if (_currentPath == null || _currentPath.Count == 0)
            return Status.Failure;

        AdvanceWaypointIfNeeded(selfTransform.position);

        if (_currentWaypointIndex >= _currentPath.Count)
            return Status.Running;

        Vector3 waypoint = _currentPath[_currentWaypointIndex];
        MoveTowards(selfTransform, waypoint);

        return Status.Running;
    }

    protected override void OnEnd()
    {
        _animator?.SetFloat("SpeedMagnitude", 0f);
        _animator = null;
        _currentPath = null;
        _currentWaypointIndex = 0;
        _surfaceGraph = null;
        _currentSpeed = 0f;
    }

    private bool RebuildPath(bool silentFailure = false)
    {
        List<Vector3> newPath = _surfaceGraph.FindPath(
            Self.Value.transform.position,
            Target.Value.transform.position);

        if (newPath == null || newPath.Count == 0)
        {
            if (!silentFailure)
                Debug.LogWarning("NavigationAction: aucun chemin trouvé.");
            return false;
        }

        SmoothPath(newPath);

        _currentPath = newPath;
        _currentWaypointIndex = 0;

        AdvanceWaypointIfNeeded(Self.Value.transform.position);
        return true;
    }

    private void AdvanceWaypointIfNeeded(Vector3 currentPosition)
    {
        if (_currentPath == null)
            return;

        while (_currentWaypointIndex < _currentPath.Count)
        {
            float d = Vector3.Distance(currentPosition, _currentPath[_currentWaypointIndex]);
            if (d <= WaypointReachDistance)
                _currentWaypointIndex++;
            else
                break;
        }

        for (int i = _currentPath.Count - 1; i > _currentWaypointIndex; i--)
        {
            if (CanMoveDirectly(currentPosition, _currentPath[i]))
            {
                _currentWaypointIndex = i;
                break;
            }
        }
    }

    private void MoveTowards(Transform selfTransform, Vector3 waypoint)
    {
        Vector3 flatCurrent = selfTransform.position;
        Vector3 flatTarget = waypoint;
        flatCurrent.y = 0f;
        flatTarget.y = 0f;

        Vector3 direction = flatTarget - flatCurrent;
        float distance = direction.magnitude;

        if (distance < 0.001f)
        {
            _currentSpeed = Mathf.MoveTowards(_currentSpeed, 0f, Acceleration * Time.deltaTime);
            _animator?.SetFloat("SpeedMagnitude", _currentSpeed);
            return;
        }

        direction /= distance;

        float desiredSpeed = MaxSpeed;
        if (distance < 1.0f)
            desiredSpeed *= Mathf.Clamp01(distance / 1.0f);

        _currentSpeed = Mathf.MoveTowards(_currentSpeed, desiredSpeed, Acceleration * Time.deltaTime);
        _animator?.SetFloat("SpeedMagnitude", _currentSpeed);

        Vector3 velocity = direction * _currentSpeed;
        selfTransform.position += velocity * Time.deltaTime;

        if (direction.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            selfTransform.rotation = Quaternion.Slerp(
                selfTransform.rotation,
                targetRotation,
                RotationSpeed * Time.deltaTime
            );
        }
    }

    private void SmoothPath(List<Vector3> path)
    {
        if (path == null || path.Count < 3)
            return;

        int checks = 0;
        int i = 0;

        while (i < path.Count - 2 && checks < MaxShortcutChecksPerRepath)
        {
            int furthestReachable = i + 1;

            for (int j = path.Count - 1; j > i + 1; j--)
            {
                checks++;

                if (CanMoveDirectly(path[i], path[j]))
                {
                    furthestReachable = j;
                    break;
                }

                if (checks >= MaxShortcutChecksPerRepath)
                    break;
            }

            if (furthestReachable > i + 1)
                path.RemoveRange(i + 1, furthestReachable - i - 1);
            else
                i++;
        }
    }

    private bool CanMoveDirectly(Vector3 from, Vector3 to)
    {
        Vector3 dir = to - from;
        float distance = dir.magnitude;

        if (distance < 0.01f)
            return true;

        int steps = Mathf.Max(2, Mathf.CeilToInt(distance / ShortcutSampleDistance));

        for (int i = 1; i <= steps; i++)
        {
            float t = i / (float)steps;
            Vector3 sample = Vector3.Lerp(from, to, t);

            if (!NavMesh.SamplePosition(sample, out NavMeshHit hit, 0.6f, NavMesh.AllAreas))
                return false;

            if (Vector3.Distance(hit.position, sample) > 1.25f)
                return false;
        }

        return true;
    }
}

