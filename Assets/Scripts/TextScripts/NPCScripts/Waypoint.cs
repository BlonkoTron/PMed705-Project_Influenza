using System.Collections.Generic;
using UnityEngine;

public class Waypoint : MonoBehaviour
{
    [Header("PointConnections")]
    public List<Waypoint> neighbors = new List<Waypoint>();

    public bool makeLinksTwoWay = true;

    [Header("Idle Behaviour")]
    [Range(0f, 1f)] public float waitChance = 0.25f;
    public float minWaitTime = 1f;
    public float maxWaitTime = 4f;

    [Header("Interaction")]
    [Range(0f, 1f)] public float interactChance = 0.6f;

    //this is for the interacting with benches and shit
    public Transform lookTarget;

    [Tooltip("Optional bench near this waypoint. When the NPC interacts here, it sits on a free seat.")]
    public Bench bench;

    void OnValidate()
    {
        neighbors.RemoveAll(n => n == this);

        if (!makeLinksTwoWay) return;
        foreach (var n in neighbors)
        {
            if (n != null && !n.neighbors.Contains(this))
                n.neighbors.Add(this);
        }
    }

}