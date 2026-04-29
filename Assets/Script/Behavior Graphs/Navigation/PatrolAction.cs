using System;
using System.Collections.Generic;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
using UnityEngine.AI;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Patrol", story: "[Self] patrol on this [Surface]", category: "Action", id: "d7adc2d3d8e764e390aaa887031f90e0")]
public partial class PatrolAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<GameObject> Surface;

    public float PatrolRadius = 6f;
    public float MaxSpeed = 2f;
    public float Acceleration = 10f;
    public float RotationSpeed = 10f;
    public float WaypointReachDistance = 0.3f;
    public float PatrolPointReachDistance = 0.8f;

    public float WaitTimeAtPoint = 1.5f;
    public float RepathInterval = 0.25f;

    public int RandomPointAttempts = 12;
    public float ShortcutSampleDistance = 0.8f;
    public int MaxShortcutChecksPerRepath = 64;

    private GridNavSurface _surfaceGraph;
    private List<Vector3> _currentPath;
    private int _currentWaypointIndex;
    private float _currentSpeed;
    private float _lastRepathTime;
    private Animator _animator;

    private Vector3 _spawnPosition;
    private Vector3 _currentPatrolDestination;
    private bool _hasDestination;

    private bool _isWaiting;
    private float _waitTimer;

    protected override Status OnStart()
    {
        if (Self?.Value == null || Surface?.Value == null)
        {
            Debug.LogWarning("PatrolAction: Self ou Surface est null.");
            return Status.Failure;
        }

        _surfaceGraph = Surface.Value.GetComponent<GridNavSurface>();
        if (_surfaceGraph == null)
        {
            Debug.LogWarning("PatrolAction: GridNavSurface introuvable sur Surface.");
            return Status.Failure;
        }

        if (!_surfaceGraph.IsBuilt)
            _surfaceGraph.BuildGraph();

        _spawnPosition = Self.Value.transform.position;
        _currentSpeed = 0f;
        _currentPath = null;
        _currentWaypointIndex = 0;
        _hasDestination = false;
        _isWaiting = false;
        _waitTimer = 0f;
        _lastRepathTime = -999f;
        _animator = Self.Value.GetComponentInChildren<Animator>();

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        if (Self?.Value == null || _surfaceGraph == null)
            return Status.Failure;

        Transform selfTransform = Self.Value.transform;

        if (_isWaiting)
        {
            _waitTimer -= Time.deltaTime;
            _currentSpeed = Mathf.MoveTowards(_currentSpeed, 0f, Acceleration * Time.deltaTime);
            _animator?.SetFloat("SpeedMagnitude", _currentSpeed);

            if (_waitTimer <= 0f)
            {
                _isWaiting = false;
                _hasDestination = false;
            }

            return Status.Running;
        }

        if (!_hasDestination)
        {
            if (!TryPickNextPatrolPoint(out _currentPatrolDestination))
            {
                Debug.LogWarning("PatrolAction: impossible de trouver un point de patrouille valide.");
                return Status.Running;
            }

            _hasDestination = true;

            if (!RebuildPath())
            {
                _hasDestination = false;
                return Status.Running;
            }
        }

        float distToDestination = FlatDistance(selfTransform.position, _currentPatrolDestination);
        if (distToDestination <= PatrolPointReachDistance)
        {
            _isWaiting = true;
            _waitTimer = WaitTimeAtPoint;
            _currentPath = null;
            _currentWaypointIndex = 0;
            _currentSpeed = 0f;
            return Status.Running;
        }

        if (Time.time - _lastRepathTime >= RepathInterval)
        {
            _lastRepathTime = Time.time;
            RebuildPath(true);
        }

        if (_currentPath == null || _currentPath.Count == 0)
            return Status.Running;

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
        _surfaceGraph = null;
        _currentPath = null;
        _currentWaypointIndex = 0;
        _currentSpeed = 0f;
    }

    private bool TryPickNextPatrolPoint(out Vector3 destination)
    {
        for (int i = 0; i < RandomPointAttempts; i++)
        {
            Vector2 random2D = UnityEngine.Random.insideUnitCircle * PatrolRadius;
            Vector3 candidate = _spawnPosition + new Vector3(random2D.x, 0f, random2D.y);

            if (_surfaceGraph.TryGetClosestPointOnNavMesh(candidate, out Vector3 navPoint))
            {
                if (FlatDistance(_spawnPosition, navPoint) <= PatrolRadius + 0.75f)
                {
                    destination = navPoint;
                    return true;
                }
            }
        }

        destination = _spawnPosition;
        return _surfaceGraph.TryGetClosestPointOnNavMesh(_spawnPosition, out destination);
    }

    private bool RebuildPath(bool silentFailure = false)
    {
        List<Vector3> newPath = _surfaceGraph.FindPath(
            Self.Value.transform.position,
            _currentPatrolDestination);

        if (newPath == null || newPath.Count == 0)
        {
            if (!silentFailure)
                Debug.LogWarning("PatrolAction: aucun chemin trouvé.");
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
            float d = FlatDistance(currentPosition, _currentPath[_currentWaypointIndex]);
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
        Vector3 from = selfTransform.position;
        Vector3 to = waypoint;
        from.y = 0f;
        to.y = 0f;

        Vector3 direction = to - from;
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

        selfTransform.position += direction * _currentSpeed * Time.deltaTime;

        if (direction.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            selfTransform.rotation = Quaternion.Slerp(
                selfTransform.rotation,
                targetRotation,
                RotationSpeed * Time.deltaTime);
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

    private float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }
}

