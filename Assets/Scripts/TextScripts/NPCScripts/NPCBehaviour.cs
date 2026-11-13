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

    [Header("Talking To Other NPCs")]
    [Tooltip("Chance per check that this NPC starts a conversation when another free NPC is nearby.")]
    [Range(0f, 1f)] public float talkChance = 0.3f;
    [Tooltip("Seconds between checks for someone to talk to while walking.")]
    public float talkCheckInterval = 1f;
    [Tooltip("How close another NPC must be to start talking.")]
    public float talkRadius = 2f;
    [Tooltip("How much in front the other NPC must be. -1 = anywhere, 0 = in front half, 0.7 = straight ahead only.")]
    [Range(-1f, 1f)] public float talkFrontDot = 0f;
    [Tooltip("How far apart two NPCs stand while talking. If they start closer, each steps back half the difference.")]
    public float talkStandDistance = 1.2f;
    [Tooltip("Seconds the step back takes.")]
    public float talkStepTime = 0.4f;
    public float minTalkTime = 4f;
    public float maxTalkTime = 10f;
    [Tooltip("Seconds after a conversation before this NPC can talk again.")]
    public float talkCooldown = 20f;
    [Tooltip("Looping talk states. One is picked at random each cycle.")]
    public string[] talkStates = { "Talk1", "Talk2" };
    [Tooltip("Each talk animation plays at a random speed between these two values.")]
    public float minTalkSpeed = 0.7f;
    public float maxTalkSpeed = 1.5f;

    [Header("Phone")]
    [Tooltip("The phone model parented under the phone bone. Hidden except while the NPC uses its phone.")]
    public GameObject phoneObject;
    [Tooltip("Chance per check that the NPC stops to look at its phone while walking.")]
    [Range(0f, 1f)] public float phoneChance = 0.1f;
    [Tooltip("Seconds between phone checks while walking.")]
    public float phoneCheckInterval = 2f;
    public float minPhoneTime = 5f;
    public float maxPhoneTime = 12f;
    [Tooltip("Seconds after using the phone before the NPC can do it again.")]
    public float phoneCooldown = 30f;
    [Tooltip("How far through the equip animation the phone appears (0.5 = halfway).")]
    [Range(0f, 1f)] public float phoneShowAt = 0.5f;
    [Tooltip("How far through putting the phone away it disappears (0 = right away, 1 = at the very end). Raise it if the phone vanishes before it reaches the pocket.")]
    [Range(0f, 1f)] public float phoneHideAt = 0.5f;
    [Tooltip("Playback speed of putting the phone away. Below 1 = slower. Needs the PhoneUnequipTime parameter.")]
    public float phoneUnequipSpeed = 1f;
    [Tooltip("Print phone animation timings to the Console, for troubleshooting.")]
    public bool debugPhone = false;
    [Tooltip("Animator state with the phone equip clip, Speed = 1.")]
    public string phoneEquipState = "PhoneEquip";
    [Tooltip("Animator state with the SAME equip clip, played backwards to put the phone away.")]
    public string phoneUnequipState = "PhoneUnequip";
    [Tooltip("Float parameter used as the PhoneUnequip state's Motion Time (like StandUpTime).")]
    public string phoneUnequipTimeParam = "PhoneUnequipTime";
    [Tooltip("Looping phone idle states. One is picked at random each cycle.")]
    public string[] phoneIdleStates = { "PhoneIdle1", "PhoneIdle2" };

    [Header("Phone Task (set by TaskManager)")]
    [Tooltip("Seconds between phone uses for the chosen texters while the texting task is active.")]
    public float texterCooldown = 3f;
    [Tooltip("Chance per check that a texter pulls out the phone (1 = as soon as the cooldown is over).")]
    [Range(0f, 1f)] public float texterPhoneChance = 1f;

    public enum PhoneMode { Normal, Texter, NoPhone }
    public PhoneMode CurrentPhoneMode { get; private set; } = PhoneMode.Normal;
    // Texters only walk and use their phones: no benches, no stopping, no talking.
    public bool IsTexter => CurrentPhoneMode == PhoneMode.Texter;

    public Waypoint CurrentWaypoint { get; private set; }
    public Waypoint TargetWaypoint { get; private set; }

    static readonly List<NPCBehaviour> allNPCs = new List<NPCBehaviour>();
    // Every active NPC (read-only), e.g. for tasks that pick random NPCs.
    public static IReadOnlyList<NPCBehaviour> All => allNPCs;

    NavMeshAgent agent;
    Bench currentBench;
    Bench.Seat currentSeat;

    // Talking state
    bool availableToTalk;          // true only while walking between waypoints
    NPCBehaviour talkPartner;
    float talkEndTime;
    float nextTalkAllowed;
    float nextTalkCheck;

    // Phone state
    float nextPhoneAllowed;
    float nextPhoneCheck;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent != null) agent.speed = moveSpeed;
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (phoneObject != null) phoneObject.SetActive(false);

        // Spread out the first phone checks so NPCs don't all pull out their phones at once.
        nextPhoneAllowed = Time.time + Random.Range(0f, phoneCooldown);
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

        // Texters skip benches, look targets and waiting; they just keep walking.
        if (IsTexter)
        {
            if (isFinal) yield return new WaitForSeconds(Random.Range(finalMinWaitTime, finalMaxWaitTime));
            yield break;
        }

        if (Random.value <= wp.interactChance)
        {
            //Debug.Log("IM GONNA INTERACT");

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
        yield return MoveTo(seat.approachPoint.position, seatArriveDistance, false);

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
        CrossFadeTo(sitDownState);
        yield return new WaitForSeconds(sitSlideDelay);
        yield return Align(seat.sitPoint.position, seat.sitPoint.rotation, alignTime);

        float sitLength = 0f;
        if (animator != null)
        {
            yield return WaitForStateEnd(sitDownState, false);
            sitLength = lastStateLength;
        }

        // 4. Sit for a random time, cycling between the sitting idles.
        // Gets up early if the texting task picks this NPC as a texter.
        yield return CycleStates(sitIdleStates, Random.Range(minSitTime, maxSitTime), () => !IsTexter);

        // 5. Stand up: the sit clip from its last frame back to its first, sliding back out
        //    at the same point in the animation where we slid in, so it mirrors sitting down.
        float slideOutAt = Mathf.Max(0f, sitLength - sitSlideDelay - alignTime);
        Coroutine slideOut = null;
        yield return PlayReversed(standUpState, standUpTimeParam, sitLength, slideOutAt,
            () => slideOut = StartCoroutine(Align(seat.approachPoint.position, seat.sitPoint.rotation, alignTime)));

        if (slideOut != null) yield return slideOut;
        else yield return Align(seat.approachPoint.position, seat.sitPoint.rotation, alignTime);

        CrossFadeTo(idleState);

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

    // Plays a state's clip from its last frame back to its first over `length` seconds.
    // Uses the float parameter as the state's Motion Time when the Animator has it; otherwise relies on the state's Speed -1.
    // `onTime` runs once, `actionAt` seconds in (used to slide out of the seat / hide the phone).
    IEnumerator PlayReversed(string state, string timeParam, float length, float actionAt = -1f, System.Action onTime = null)
    {
        bool byParam = animator != null && HasFloatParam(timeParam);
        if (animator != null)
        {
            if (byParam)
            {
                animator.SetFloat(timeParam, 1f);
                CrossFadeTo(state);
            }
            else
            {
                Debug.LogWarning($"{name}: Animator has no float parameter '{timeParam}', so '{state}' falls back to Speed -1, " +
                                 $"which can mistime the animation. Add the parameter and set it as the state's Motion Time.", this);
                // Start just before the end so it doesn't wrap to frame 0.
                CrossFadeTo(state, Mathf.Max(0f, length - 0.02f));
            }
        }

        bool fired = onTime == null;
        for (float t = 0f; t < length; t += Time.deltaTime)
        {
            if (byParam) animator.SetFloat(timeParam, 1f - t / length);
            if (!fired && t >= actionAt) { fired = true; onTime(); }
            yield return null;
        }
        if (byParam) animator.SetFloat(timeParam, 0f);
        if (!fired) onTime();
    }

    // Plays a random state from the list for one full cycle, then picks again, until the time is up
    // (or keepGoing returns false). Used for the sitting idles and the talk animations.
    // minSpeed/maxSpeed > 0: each cycle plays at a random speed in that range.
    IEnumerator CycleStates(string[] states, float duration, System.Func<bool> keepGoing = null,
                            float minSpeed = 0f, float maxSpeed = 0f)
    {
        float end = Time.time + duration;
        bool Running() => Time.time < end && (keepGoing == null || keepGoing());

        if (animator == null || states == null || states.Length == 0)
        {
            while (Running()) yield return null;
            yield break;
        }

        while (Running())
        {
            string state = states[Random.Range(0, states.Length)];
            int hash = Animator.StringToHash(state);
            if (!animator.HasState(0, hash))
            {
                Debug.LogWarning($"{name}: Animator has no state called '{state}' on the base layer.", this);
                while (Running()) yield return null;
                yield break;
            }

            float speed = 1f;
            if (minSpeed > 0f && maxSpeed > 0f)
            {
                speed = Random.Range(minSpeed, maxSpeed);
                animator.speed = speed;
            }

            animator.CrossFadeInFixedTime(state, sitCrossFade);

            // Wait until it's actually playing so we can read its length.
            while (Running() && animator.GetCurrentAnimatorStateInfo(0).shortNameHash != hash)
                yield return null;

            // A faster animation finishes its cycle sooner (and a slower one later).
            float cycle = animator.GetCurrentAnimatorStateInfo(0).length / speed;
            float cycleEnd = Time.time + cycle - sitCrossFade;
            while (Running() && Time.time < cycleEnd) yield return null;
        }

        animator.speed = 1f;
    }

    // ---------- Talking to other NPCs ----------

    void OnEnable() => allNPCs.Add(this);

    // Returns true when this NPC should stop and talk now: either another NPC picked it,
    // or it rolled the chance and found someone nearby.
    bool ShouldTalk()
    {
        if (IsTexter) return false;
        if (talkPartner != null) return true;
        if (!availableToTalk ||Time.time < nextTalkAllowed || Time.time < nextTalkCheck) return false;

        nextTalkCheck = Time.time + talkCheckInterval;
        if (Random.value > talkChance) return false;

        NPCBehaviour best = null;
        float bestDist = talkRadius * talkRadius;
        foreach (var other in allNPCs)
        {
            if (other == this || other.IsTexter || !other.availableToTalk ||other.talkPartner != null || Time.time < other.nextTalkAllowed)
                continue;

            Vector3 toOther = other.transform.position - transform.position;
            toOther.y = 0f;
            float d = toOther.sqrMagnitude;
            if (d > bestDist || d < 0.0001f) continue;
            if (Vector3.Dot(transform.forward, toOther.normalized) < talkFrontDot) continue;

            best = other;
            bestDist = d;
        }
        if (best == null) return false;

        // Pair up. The other NPC notices on its next frame and joins in.
        float end = Time.time + Random.Range(minTalkTime, maxTalkTime);
        talkPartner = best;
        best.talkPartner = this;
        talkEndTime = end;
        best.talkEndTime = end;
        return true;
    }

    IEnumerator Talk()
    {
        NPCBehaviour partner = talkPartner;
        availableToTalk = false;

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
        SetWalking(false);

        bool StillTalking() =>
            talkPartner == partner && partner != null && partner.isActiveAndEnabled &&
            partner.talkPartner == this && Time.time < talkEndTime &&
            !IsTexter && !partner.IsTexter;   // a texter cuts the conversation short

        StartCoroutine(KeepFacing(partner, StillTalking));
        StartCoroutine(StepBackFrom(partner));
        yield return CycleStates(talkStates, talkEndTime - Time.time, StillTalking, minTalkSpeed, maxTalkSpeed);

        if (talkPartner == partner) talkPartner = null;
        nextTalkAllowed = Time.time + talkCooldown;
        CrossFadeTo(idleState);
    }

    // ---------- Looking at the phone ----------

    bool ShouldUsePhone()
    {
        if (CurrentPhoneMode == PhoneMode.NoPhone) return false;
        if (Time.time < nextPhoneAllowed || Time.time < nextPhoneCheck) return false;
        nextPhoneCheck = Time.time + phoneCheckInterval;
        float chance = CurrentPhoneMode == PhoneMode.Texter ? texterPhoneChance : phoneChance;
        return Random.value <= chance;
    }

    // ---------- Phone task (called by TaskManager) ----------

    // Picks `count` random NPCs as texters; every other NPC stops using its phone.
    // Returns how many texters were actually picked (fewer if there aren't enough NPCs).
    public static int StartPhoneTask(int count)
    {
        var shuffled = new List<NPCBehaviour>(allNPCs);
        for (int i = shuffled.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
        }

        int texters = Mathf.Clamp(count, 0, shuffled.Count);
        for (int i = 0; i < shuffled.Count; i++)
        {
            var npc = shuffled[i];
            if (i < texters)
            {
                npc.CurrentPhoneMode = PhoneMode.Texter;
                // Break off any conversation (both sides), so neither is left waiting.
                if (npc.talkPartner != null)
                {
                    if (npc.talkPartner.talkPartner == npc) npc.talkPartner.talkPartner = null;
                    npc.talkPartner = null;
                }
                // Stagger the first phone use a little so they don't all start together.
                npc.nextPhoneAllowed = Time.time + Random.Range(0f, npc.texterCooldown);
                npc.nextPhoneCheck = 0f;
            }
            else
            {
                npc.CurrentPhoneMode = PhoneMode.NoPhone;
            }
        }
        return texters;
    }

    // Puts every NPC back to its normal random phone use.
    public static void EndPhoneTask()
    {
        foreach (var npc in allNPCs)
        {
            npc.CurrentPhoneMode = PhoneMode.Normal;
            npc.nextPhoneAllowed = Time.time + Random.Range(0f, npc.phoneCooldown);
        }
    }

    IEnumerator UsePhone()
    {
        availableToTalk = false;   // nobody starts a conversation with someone on their phone
        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
        SetWalking(false);

        // 1. Take the phone out; it appears in the hand partway through the equip animation.
        float equipLength = 1f;
        if (animator != null)
        {
            CrossFadeTo(phoneEquipState);
            int hash = Animator.StringToHash(phoneEquipState);
            if (!animator.HasState(0, hash))
                Debug.LogWarning($"{name}: Animator has no state called '{phoneEquipState}' on the base layer.", this);

            // Play the equip animation to the end, showing the phone once it passes phoneShowAt.
            float timeout = animator.HasState(0, hash) ? 15f : 0f;
            while (timeout > 0f)
            {
                var info = animator.GetCurrentAnimatorStateInfo(0);
                if (info.shortNameHash == hash)
                {
                    if (info.length > 0.01f) equipLength = info.length;
                    if (info.normalizedTime >= phoneShowAt) SetPhoneVisible(true);
                    if (info.normalizedTime >= 1f) break;
                }
                timeout -= Time.deltaTime;
                yield return null;
            }
        }
        SetPhoneVisible(true);

        // 2. Look at it for a while, cycling between the phone idles.
        // Stops early if the texting task starts and this NPC isn't one of the texters.
        yield return CycleStates(phoneIdleStates, Random.Range(minPhoneTime, maxPhoneTime),
            () => CurrentPhoneMode != PhoneMode.NoPhone);

        // 3. Put it away: the equip clip backwards, hiding the phone at the mirrored moment.
        float unequipLength = equipLength / Mathf.Max(0.05f, phoneUnequipSpeed);
        float hideAt = unequipLength * phoneHideAt;
        float unequipStart = Time.time;
        if (debugPhone)
            Debug.Log($"[Phone] {name}: equip length {equipLength:F2}s, putting away over {unequipLength:F2}s, " +
                      $"hiding after {hideAt:F2}s. Time param '{phoneUnequipTimeParam}' found: {HasFloatParam(phoneUnequipTimeParam)}", this);

        yield return PlayReversed(phoneUnequipState, phoneUnequipTimeParam, unequipLength, hideAt, () =>
        {
            SetPhoneVisible(false);
            if (debugPhone) Debug.Log($"[Phone] {name}: phone hidden {Time.time - unequipStart:F2}s into putting it away.", this);
        });

        CrossFadeTo(idleState);
        nextPhoneAllowed = Time.time + (CurrentPhoneMode == PhoneMode.Texter ? texterCooldown : phoneCooldown);
    }

    void SetPhoneVisible(bool visible)
    {
        if (phoneObject != null) phoneObject.SetActive(visible);
    }

    // If we're closer to the other NPC than talkStandDistance, step straight back by half the gap.
    // The other NPC does the same, so together they end up talkStandDistance apart.
    IEnumerator StepBackFrom(NPCBehaviour other)
    {
        if (other == null) yield break;

        Vector3 away = transform.position - other.transform.position;
        away.y = 0f;
        float dist = away.magnitude;
        float gap = talkStandDistance - dist;
        if (gap <= 0.01f) yield break;

        Vector3 dir = dist > 0.001f ? away / dist : -transform.forward;
        Vector3 total = dir * (gap * 0.5f);

        float duration = Mathf.Max(0.01f, talkStepTime);
        float done = 0f;
        while (done < 1f)
        {
            float k = Mathf.Min(1f - done, Time.deltaTime / duration);
            done += k;
            Vector3 step = total * k;

            // agent.Move keeps the NPC on the NavMesh (it won't step through walls or off edges).
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.Move(step);
            else transform.position += step;
            yield return null;
        }
    }

    IEnumerator KeepFacing(NPCBehaviour other, System.Func<bool> whileTrue)
    {
        while (other != null && whileTrue())
        {
            Vector3 dir = other.transform.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);
            yield return null;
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

    // Blends to a base-layer state by name, warning (with the name) if the Animator doesn't have it.
    bool CrossFadeTo(string state, float timeOffset = 0f)
    {
        if (animator == null) return false;
        if (string.IsNullOrEmpty(state) || !animator.HasState(0, Animator.StringToHash(state)))
        {
            Debug.LogWarning($"{name}: Animator has no state called '{state}' on the base layer. " +
                             "Check the state's name in the Animator matches the field on NPCBehaviour exactly.", this);
            return false;
        }
        animator.CrossFadeInFixedTime(state, sitCrossFade, 0, timeOffset);
        return true;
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
        allNPCs.Remove(this);
        availableToTalk = false;
        talkPartner = null;
        if (animator != null) animator.speed = 1f;
        SetPhoneVisible(false);

        if (currentBench != null) currentBench.ReleaseSeat(currentSeat, this);
        currentBench = null;
        currentSeat = null;
    }

    // customArrive < 0 uses the normal arriveDistance; otherwise walks that close, ignoring the agent's stopping distance.
    // allowTalk: whether other NPCs may stop this one for a chat along the way.
    IEnumerator MoveTo(Vector3 destination, float customArrive = -1f, bool allowTalk = true)
    {
        SetWalking(true);
        float arrive = customArrive >= 0f ? customArrive : arriveDistance;
        availableToTalk = allowTalk;

        if (agent != null && agent.isOnNavMesh)
        {
            float oldStopping = agent.stoppingDistance;
            if (customArrive >= 0f) agent.stoppingDistance = 0f;

            agent.isStopped = false;
            agent.SetDestination(destination);

            // Wait for the path to be calculated, then for arrival.
            while (agent.pathPending) yield return null;
            while (agent.remainingDistance > Mathf.Max(arrive, agent.stoppingDistance))
            {
                bool talk = allowTalk && ShouldTalk();
                if (talk || (allowTalk && ShouldUsePhone()))
                {
                    if (talk) yield return Talk();
                    else yield return UsePhone();

                    // Carry on to where we were going.
                    availableToTalk = true;
                    agent.isStopped = false;
                    agent.SetDestination(destination);
                    SetWalking(true);
                    while (agent.pathPending) yield return null;
                    continue;
                }
                yield return null;
            }

            agent.isStopped = true;
            agent.stoppingDistance = oldStopping;
        }
        else
        {
            while (FlatDistance(transform.position, destination) > arrive)
            {
                bool talk = allowTalk && ShouldTalk();
                if (talk || (allowTalk && ShouldUsePhone()))
                {
                    if (talk) yield return Talk();
                    else yield return UsePhone();
                    availableToTalk = true;
                    SetWalking(true);
                    continue;
                }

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

        availableToTalk = false;

        // Someone may have picked us on the very frame we arrived: talk before moving on.
        if (allowTalk && talkPartner != null)
        {
            if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
            yield return Talk();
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
        Gizmos.color = new Color(1f, 0.6f, 0f);
        Gizmos.DrawWireSphere(transform.position, talkRadius);

        if (TargetWaypoint == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(TargetWaypoint.transform.position, 0.5f);
    }
}

