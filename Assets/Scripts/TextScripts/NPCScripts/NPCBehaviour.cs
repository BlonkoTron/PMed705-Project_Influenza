using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum NPCState
{
    idle,
    walk,
    phone_idle,
    phone_walk,
}

public class NPCBehaviour : MonoBehaviour
{
    [Header("Waypoints")]
    [Tooltip("All waypoints in the scene. Leave empty to auto-find them at start.")]
    public List<Waypoint> allWaypoints = new List<Waypoint>();
    [Tooltip("Optional start waypoint. If empty, the closest waypoint is used.")]
    public Waypoint startWaypoint;

    [Header("Movement")]
    public float moveSpeed = 2f;
    public float turnSpeed = 8f;
    public float arriveDistance = 0.3f;

    public float finalMinWaitTime = 6f;
    public float finalMaxWaitTime = 12f;

    [Header("Target Selection")]
    public int minHopsToTarget = 2;

    [Header("Animation")]
    public Animator animator;
    public string walkingBoolParam = "IsWalking";

    public Waypoint CurrentWaypoint { get; private set; }
    public Waypoint TargetWaypoint { get; private set; }

    NavMeshAgent agent;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent != null) agent.speed = moveSpeed;
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    void Start()
    {
        if (allWaypoints.Count == 0)
            allWaypoints.AddRange(FindObjectsByType<Waypoint>(FindObjectsSortMode.None));

        if (allWaypoints.Count == 0)
        {
            Debug.LogWarning($"{name}: no waypoints found.", this);
            enabled = false;
            return;
        }

        CurrentWaypoint = startWaypoint != null ? startWaypoint : GetClosestWaypoint(transform.position);

        StartCoroutine(BehaviourLoop());

    }

    IEnumerator BehaviourLoop()
    {
        // Walk to the starting waypoint first if we're not on it.
        yield return MoveTo(CurrentWaypoint.transform.position);

        while (true)
        {
            TargetWaypoint = PickNewTarget();
            if (TargetWaypoint == null)
            {
                yield return new WaitForSeconds(1f);
                continue;
            }

            List<Waypoint> path = FindPath(CurrentWaypoint, TargetWaypoint);
            if (path == null)
            {
                Debug.LogWarning($"{name}: no route from {CurrentWaypoint.name} to {TargetWaypoint.name}. Check neighbour links.", this);
                yield return new WaitForSeconds(1f);
                continue;
            }

            // path[0] is where we already are, so start at 1.
            for (int i = 1; i < path.Count; i++)
            {
                Waypoint next = path[i];
                yield return MoveTo(next.transform.position);
                CurrentWaypoint = next;

                // Interact / wait at each waypoint (including the final target).
                bool isFinal = (i == path.Count - 1);
                yield return HandleWaypoint(next, isFinal);
            }
        }
    }

    IEnumerator HandleWaypoint(Waypoint wp, bool isFinal)
    {
        bool interacted = false;

        if (Random.value <= wp.interactChance)
        {
            Debug.Log("IM GONNA INTERACT");
            if (wp.lookTarget != null) 
            { yield return FaceTarget(wp.lookTarget); }
            yield break;
        }

        if (isFinal)
        {
            if (!interacted && wp.lookTarget != null) yield return FaceTarget(wp.lookTarget);
            yield return new WaitForSeconds(Random.Range(finalMinWaitTime, finalMaxWaitTime));
            yield break;
        }

        if (interacted) yield break;

        if (Random.value <= wp.waitChance)
        {
            if (wp.lookTarget != null) yield return FaceTarget(wp.lookTarget);
            yield return new WaitForSeconds(Random.Range(wp.minWaitTime, wp.maxWaitTime));
        }
    }

    IEnumerator MoveTo(Vector3 destination)
    {
        SetWalking(true);

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.SetDestination(destination);

            // Wait for the path to be calculated, then for arrival.
            while (agent.pathPending) yield return null;
            while (agent.remainingDistance > Mathf.Max(arriveDistance, agent.stoppingDistance))
                yield return null;

            agent.isStopped = true;
        }
        else
        {
            while (FlatDistance(transform.position, destination) > arriveDistance)
            {
                Vector3 pos = transform.position;
                Vector3 flatTarget = new Vector3(destination.x, pos.y, destination.z);
                transform.position = Vector3.MoveTowards(pos, flatTarget, moveSpeed * Time.deltaTime);

                Vector3 dir = flatTarget - pos;
                if (dir.sqrMagnitude > 0.0001f)
                {
                    Quaternion look = Quaternion.LookRotation(dir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
                }
                yield return null;
            }
        }

        SetWalking(false);
    }

    IEnumerator FaceTarget(Transform target)
    {
        Vector3 dir = target.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) yield break;

        Quaternion look = Quaternion.LookRotation(dir);
        while (Quaternion.Angle(transform.rotation, look) > 2f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
            yield return null;
        }
    }

    void SetWalking(bool walking)
    {
        if (animator != null && !string.IsNullOrEmpty(walkingBoolParam))
            animator.SetBool(walkingBoolParam, walking);
    }

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    Waypoint PickNewTarget()
    {
        var candidates = new List<Waypoint>();
        foreach (var wp in allWaypoints)
        {
            if (wp == null || wp == CurrentWaypoint) continue;
            var path = FindPath(CurrentWaypoint, wp);
            if (path != null && path.Count - 1 >= minHopsToTarget)
                candidates.Add(wp);
        }

        if (candidates.Count == 0)
        {
            foreach (var wp in allWaypoints)
            {
                if (wp != null && wp != CurrentWaypoint && FindPath(CurrentWaypoint, wp) != null)
                    candidates.Add(wp);
            }
        }

        return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
    }

    Waypoint GetClosestWaypoint(Vector3 position)
    {
        Waypoint best = null;
        float bestDist = float.MaxValue;
        foreach (var wp in allWaypoints)
        {
            if (wp == null) continue;
            float d = (wp.transform.position - position).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = wp; }
        }
        return best;
    }

    List<Waypoint> FindPath(Waypoint start, Waypoint goal)
    {
        if (start == null || goal == null) return null;

        var open = new List<Waypoint> { start };
        var cameFrom = new Dictionary<Waypoint, Waypoint>();
        var gScore = new Dictionary<Waypoint, float> { [start] = 0f };
        var fScore = new Dictionary<Waypoint, float> { [start] = WPDistance(start, goal) };
        var closed = new HashSet<Waypoint>();

        while (open.Count > 0)
        {
            // Node in open set with lowest fScore.
            Waypoint current = open[0];
            for (int i = 1; i < open.Count; i++)
                if (fScore[open[i]] < fScore[current]) current = open[i];

            if (current == goal) return Reconstruct(cameFrom, current);

            open.Remove(current);
            closed.Add(current);

            foreach (var n in current.neighbors)
            {
                if (n == null || closed.Contains(n)) continue;

                float tentative = gScore[current] + WPDistance(current, n);
                if (!gScore.TryGetValue(n, out float existing) || tentative < existing)
                {
                    cameFrom[n] = current;
                    gScore[n] = tentative;
                    fScore[n] = tentative + WPDistance(n, goal);
                    if (!open.Contains(n)) open.Add(n);
                }
            }
        }
        return null;
    }

    static float WPDistance(Waypoint a, Waypoint b) =>
        Vector3.Distance(a.transform.position, b.transform.position);

    static List<Waypoint> Reconstruct(Dictionary<Waypoint, Waypoint> cameFrom, Waypoint current)
    {
        var path = new List<Waypoint> { current };
        while (cameFrom.TryGetValue(current, out var prev))
        {
            current = prev;
            path.Insert(0, current);
        }
        return path;
    }

    void OnDrawGizmosSelected()
    {
        if (TargetWaypoint == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(TargetWaypoint.transform.position, 0.5f);
    }
}

