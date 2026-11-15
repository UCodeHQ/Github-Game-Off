using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class GuardPrototype : MonoBehaviour
{
    public float sightRange = 12f;
    public float viewAngle = 90f;
    public float patrolSpeed = 2f;
    public float chaseSpeed = 4f;

    private Player player;
    public NavMeshAgent guard;
    public Transform geometry;
    public Transform[] patrolPoints;
    private NavMeshData navData;
    private NavMeshDataInstance navInstance;
    private Vector3[] patrol;
    private int point;
    private float suspicion;
    private bool chasing;
    private Vector3 lastSeen;
    private string message = "Walk into the guard's view";

    void Start()
    {
        player = FindFirstObjectByType<Player>();
        if (player == null) { enabled = false; return; }

        if (guard == null || geometry == null || patrolPoints.Length < 3) { enabled = false; return; }
        patrol = System.Array.ConvertAll(patrolPoints, p => p.position);
        guard.enabled = false;

        Physics.SyncTransforms();
        var sources = new List<NavMeshBuildSource>();
        NavMeshBuilder.CollectSources(geometry, ~0, NavMeshCollectGeometry.PhysicsColliders, 0,
            new List<NavMeshBuildMarkup>(), sources);
        navData = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0), sources,
            new Bounds(Vector3.zero, new Vector3(24, 10, 24)), Vector3.zero, Quaternion.identity);
        if (navData == null) { message = "Navigation build failed"; enabled = false; return; }
        navInstance = NavMesh.AddNavMeshData(navData);

        guard.enabled = true;
        ResetEncounter();
    }

    void Update()
    {
        if (guard == null || !guard.isOnNavMesh || GameManager.Gary == null ||
            GameManager.Gary.currentState != GameState.Playing) return;

        Vector3 eye = guard.transform.position + Vector3.up * 0.6f;
        Vector3 target = player.cameraTransform.position;
        Vector3 direction = target - eye;
        bool visible = direction.magnitude <= sightRange &&
            Vector3.Angle(guard.transform.forward, direction) <= viewAngle * 0.5f &&
            Physics.Raycast(eye, direction.normalized, out RaycastHit hit, sightRange, ~0, QueryTriggerInteraction.Ignore) &&
            hit.transform.IsChildOf(player.transform);

        suspicion = Mathf.Clamp01(suspicion + Time.deltaTime * (visible ? 0.5f : -0.25f));
        if (visible) lastSeen = player.transform.position;
        if (suspicion >= 1f) chasing = true;
        if (!visible && suspicion <= 0f) chasing = false;

        guard.speed = chasing ? chaseSpeed : patrolSpeed;
        if (chasing)
        {
            guard.SetDestination(lastSeen);
            if (visible && Vector3.Distance(guard.transform.position, player.transform.position) < 1.7f)
            {
                ResetEncounter();
                message = "Caught! Encounter reset";
            }
        }
        else
        {
            if (!guard.pathPending && guard.remainingDistance < 0.5f) point = (point + 1) % patrol.Length;
            guard.SetDestination(patrol[point]);
        }
    }

    void ResetEncounter()
    {
        // checkpoint hook later
        var controller = player.GetComponent<CharacterController>();
        controller.enabled = false;
        player.transform.position = new Vector3(0, 1, -7);
        controller.enabled = true;
        guard.Warp(patrol[0]);
        guard.transform.rotation = Quaternion.identity;
        point = 1;
        suspicion = 0f;
        chasing = false;
        guard.SetDestination(patrol[point]);
    }

    void OnGUI()
    {
        GUI.Box(new Rect(15, 15, 330, 75), message + "\n" +
            (chasing ? "CHASE" : "PATROL") + "   Suspicion " + Mathf.RoundToInt(suspicion * 100) + "%");
    }

    void OnDestroy()
    {
        if (navInstance.valid) navInstance.Remove();
        if (navData != null) Destroy(navData);
    }
}
