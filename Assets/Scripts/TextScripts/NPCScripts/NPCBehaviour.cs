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

    [Header("Bench Sitting")]
    public float minSitTime = 5f;
    public float maxSitTime = 15f;
    [Tooltip("Seconds to slide/turn from the approach point into the seat.")]
    public float alignTime = 0.4f;
    [Tooltip("Seconds the sit animation plays before the NPC starts sliding into the seat.")]
    public float sitSlideDelay = 0.5f;
    [Tooltip("How close the NPC walks to a seat's approach point before sitting. Smaller = less sliding.")]
    public float seatArriveDistance = 0.1f;
    [Tooltip("Animator state with the sit clip, Speed = 1.")]
    public string sitDownState = "SitDown";
    [Tooltip("Animator state with the SAME sit clip, Speed = -1 (plays it in reverse).")]
    public string standUpState = "StandUp";
    [Tooltip("Float parameter used as the StandUp state's Motion Time. The script runs it from 1 to 0 to play the clip backwards. If the Animator has no such parameter, the StandUp state's Speed -1 is used instead.")]
    public string standUpTimeParam = "StandUpTime";
    [Tooltip("Looping idle states played while seated. One is picked at random each cycle.")]
    public string[] sitIdleStates = { "SitIdle1", "SitIdle2" };
    [Tooltip("State to return to after standing up.")]
    public string idleState = "Idle";
    public float sitCrossFade = 0.15f;

    public Waypoint CurrentWaypoint { get; private set; }
    public Waypoint TargetWaypoint { get; private set; }

    NavMeshAgent agent;
    Bench currentBench;
    Bench.Seat currentSeat;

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
        yield return HandleWaypoint(CurrentWaypoint, false);

        while (true)
        {
            TargetWaypoint = PickNewTarget();
            if (TargetWaypoint == null)
            {
                // Nowhere else to go: walk back to the waypoint we're on (e.g. after sitting) and use it again.
                yield return MoveTo(CurrentWaypoint.transform.position);
                yield return HandleWaypoint(CurrentWaypoint, true);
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

            // Sit on the waypoint's bench if it has a free seat.
            if (wp.bench != null)
            {
                Bench.Seat seat = wp.bench.ReserveSeat(this);
                if (seat != null)
                {
                    yield return SitOnBench(wp.bench, seat);
                    yield break;
                }
            }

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

    IEnumerator SitOnBench(Bench bench, Bench.Seat seat)
    {
        currentBench = bench;
        currentSeat = seat;

        // 1. Walk to the spot in front of the seat.
        yield return MoveTo(seat.approachPoint.position, seatArriveDistance);

        // Safety check: if the seat is somehow no longer ours, don't sit; just carry on walking.
        if (!bench.IsHeldBy(seat, this))
        {
            currentBench = null;
            currentSeat = null;
            yield break;
        }

        // 2. Turn the agent off so it doesn't pull us back onto the NavMesh.
        bool usedAgent = agent != null && agent.enabled;
        if (usedAgent) agent.enabled = false;

        // 3. Turn to face away from the bench, start sitting, and after a short delay slide into the seat.
        yield return Align(seat.approachPoint.position, seat.sitPoint.rotation, alignTime);
        if (animator != null) animator.CrossFadeInFixedTime(sitDownState, sitCrossFade);
        yield return new WaitForSeconds(sitSlideDelay);
        yield return Align(seat.sitPoint.position, seat.sitPoint.rotation, alignTime);

        float sitLength = 0f;
        if (animator != null)
        {
            yield return WaitForStateEnd(sitDownState, false);
            sitLength = lastStateLength;
        }

        // 4. Sit for a random time, cycling between the sitting idles.
        yield return SitIdle(Random.Range(minSitTime, maxSitTime));

        // 5. Stand up: the sit clip from its last frame back to its first, sliding back out
        //    at the same point in the animation where we slid in, so it mirrors sitting down.
        bool driveByParam = animator != null && HasFloatParam(standUpTimeParam);
        if (animator != null)
        {
            if (driveByParam)
            {
                animator.SetFloat(standUpTimeParam, 1f);
                animator.CrossFadeInFixedTime(standUpState, sitCrossFade);
            }
            else
            {
                // Fallback: StandUp state with Speed -1. Start just before the end so it doesn't wrap to frame 0.
                animator.CrossFadeInFixedTime(standUpState, sitCrossFade, 0, Mathf.Max(0f, sitLength - 0.02f));
            }
        }

        float slideOutAt = Mathf.Max(0f, sitLength - sitSlideDelay - alignTime);
        Coroutine slideOut = null;
        for (float t = 0f; t < sitLength; t += Time.deltaTime)
        {
            if (driveByParam) animator.SetFloat(standUpTimeParam, 1f - t / sitLength);
            if (slideOut == null && t >= slideOutAt)
                slideOut = StartCoroutine(Align(seat.approachPoint.position, seat.sitPoint.rotation, alignTime));
            yield return null;
        }
        if (driveByParam) animator.SetFloat(standUpTimeParam, 0f);

        if (slideOut != null) yield return slideOut;
        else yield return Align(seat.approachPoint.position, seat.sitPoint.rotation, alignTime);

        if (animator != null) animator.CrossFadeInFixedTime(idleState, sitCrossFade);

        // 6. Hand control back to the agent, right at the approach point.
        transform.position = seat.approachPoint.position;
        if (usedAgent)
        {
            agent.enabled = true;
            agent.Warp(seat.approachPoint.position);
        }

        bench.ReleaseSeat(seat, this);
        currentBench = null;
        currentSeat = null;
    }

    // Plays a random sitting idle for one full cycle, then picks again, until the time is up.
    IEnumerator SitIdle(float duration)
    {
        float end = Time.time + duration;
        if (animator == null || sitIdleStates == null || sitIdleStates.Length == 0)
        {
            yield return new WaitForSeconds(duration);
            yield break;
        }

        while (Time.time < end)
        {
            string state = sitIdleStates[Random.Range(0, sitIdleStates.Length)];
            int hash = Animator.StringToHash(state);
            if (!animator.HasState(0, hash))
            {
                Debug.LogWarning($"{name}: Animator has no state called '{state}' on the base layer.", this);
                yield return new WaitForSeconds(end - Time.time);
                yield break;
            }

            animator.CrossFadeInFixedTime(state, sitCrossFade);

            // Wait until it's actually playing so we can read its length.
            while (Time.time < end && animator.GetCurrentAnimatorStateInfo(0).shortNameHash != hash)
                yield return null;

            float cycle = animator.GetCurrentAnimatorStateInfo(0).length;
            float wait = Mathf.Min(cycle - sitCrossFade, end - Time.time);
            if (wait > 0f) yield return new WaitForSeconds(wait);
        }
    }

    IEnumerator Align(Vector3 position, Quaternion rotation, float duration)
    {
        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / duration);
            transform.SetPositionAndRotation(Vector3.Lerp(startPos, position, k), Quaternion.Slerp(startRot, rotation, k));
            yield return null;
        }
        transform.SetPositionAndRotation(position, rotation);
    }

    // Waits until the animator is in the given state and it has played to the end (or the start, when reversed).
    // Length in seconds of the last state WaitForStateEnd waited on (1 if it couldn't be read).
    float lastStateLength = 1f;

    IEnumerator WaitForStateEnd(string state, bool reversed)
    {
        lastStateLength = 1f;
        int hash = Animator.StringToHash(state);
        if (!animator.HasState(0, hash))
        {
            Debug.LogWarning($"{name}: Animator has no state called '{state}' on the base layer.", this);
            yield break;
        }

        float timeout = 15f;
        while (timeout > 0f && animator.GetCurrentAnimatorStateInfo(0).shortNameHash != hash)
        {
            timeout -= Time.deltaTime;
            yield return null;
        }
        if (timeout <= 0f)
        {
            Debug.LogWarning($"{name}: Animator never entered state '{state}'. Check for transitions out of it.", this);
            yield break;
        }

        float length = animator.GetCurrentAnimatorStateInfo(0).length;
        if (length > 0.01f) lastStateLength = length;

        while (timeout > 0f)
        {
            float t = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            if (reversed ? t <= 0f : t >= 1f) break;
            timeout -= Time.deltaTime;
            yield return null;
        }
    }

    bool HasFloatParam(string param)
    {
        if (animator == null || string.IsNullOrEmpty(param)) return false;
        foreach (var p in animator.parameters)
            if (p.type == AnimatorControllerParameterType.Float && p.name == param) return true;
        return false;
    }

    void OnDisable()
    {
        if (currentBench != null) currentBench.ReleaseSeat(currentSeat, this);
        currentBench = null;
        currentSeat = null;
    }

    // customArrive < 0 uses the normal arriveDistance; otherwise walks that close, ignoring the agent's stopping distance.
    IEnumerator MoveTo(Vector3 destination, float customArrive = -1f)
    {
        SetWalking(true);
        float arrive = customArrive >= 0f ? customArrive : arriveDistance;

        if (agent != null && agent.isOnNavMesh)
        {
            float oldStopping = agent.stoppingDistance;
            if (customArrive >= 0f) agent.stoppingDistance = 0f;

            agent.isStopped = false;
            agent.SetDestination(destination);

            // Wait for the path to be calculated, then for arrival.
            while (agent.pathPending) yield return null;
            while (agent.remainingDistance > Mathf.Max(arrive, agent.stoppingDistance))
                yield return null;

            agent.isStopped = true;
            agent.stoppingDistance = oldStopping;
        }
        else
        {
            while (FlatDistance(transform.position, destination) > arrive)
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

