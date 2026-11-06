using UnityEngine;

public class Bench : MonoBehaviour
{
    [System.Serializable]
    public class Seat
    {
        [Tooltip("Where the NPC's root should be when sitting. Blue arrow (Z) = the way the NPC faces while sitting.")]
        public Transform sitPoint;
        [Tooltip("A spot in front of the seat ON the NavMesh. The NPC walks here first and returns here after standing up.")]
        public Transform approachPoint;

        public bool IsValid => sitPoint != null && approachPoint != null;
    }

    public Seat[] seats = new Seat[0];

    // Who is using each seat (same index as seats). Kept apart from the serialized Seat data
    // so the Inspector can never wipe it.
    NPCBehaviour[] occupants;

    NPCBehaviour[] Occupants
    {
        get
        {
            if (occupants == null || occupants.Length != seats.Length)
            {
                var resized = new NPCBehaviour[seats.Length];
                if (occupants != null)
                    for (int i = 0; i < Mathf.Min(occupants.Length, resized.Length); i++) resized[i] = occupants[i];
                occupants = resized;
            }
            return occupants;
        }
    }

    bool IsFree(int i) => seats[i] != null && seats[i].IsValid && Occupants[i] == null;

    // Picks a random free seat and reserves it, so two NPCs never take the same one.
    // Returns null when every seat is taken.
    public Seat ReserveSeat(NPCBehaviour npc)
    {
        int free = 0;
        for (int i = 0; i < seats.Length; i++) if (IsFree(i)) free++;
        if (free == 0) return null;

        int pick = Random.Range(0, free);
        for (int i = 0; i < seats.Length; i++)
        {
            if (!IsFree(i)) continue;
            if (pick-- == 0)
            {
                Occupants[i] = npc;
                return seats[i];
            }
        }
        return null;
    }

    public bool IsHeldBy(Seat seat, NPCBehaviour npc)
    {
        int i = System.Array.IndexOf(seats, seat);
        return i >= 0 && Occupants[i] == npc;
    }

    public void ReleaseSeat(Seat seat, NPCBehaviour npc)
    {
        int i = System.Array.IndexOf(seats, seat);
        if (i >= 0 && Occupants[i] == npc) Occupants[i] = null;
    }

    void OnDrawGizmos()
    {
        for (int i = 0; i < seats.Length; i++)
        {
            var s = seats[i];
            if (s == null || !s.IsValid) continue;
            bool taken = Application.isPlaying && occupants != null && i < occupants.Length && occupants[i] != null;
            Gizmos.color = taken ? Color.red : Color.cyan;
            Gizmos.DrawWireSphere(s.sitPoint.position, 0.15f);
            Gizmos.DrawRay(s.sitPoint.position, s.sitPoint.forward * 0.5f);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(s.approachPoint.position, 0.1f);
            Gizmos.DrawLine(s.approachPoint.position, s.sitPoint.position);
        }
    }
}
