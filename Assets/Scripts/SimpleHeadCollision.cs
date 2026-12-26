using System.Collections.Generic;
using UnityEngine;

public class SimpleHeadCollision : MonoBehaviour
{
    public Transform xrOrigin;         // Auto-filled if left blank
    public Transform playerCamera;     // Auto-filled with Main Camera if left blank

    public float bodyRadius = 0.22f;
    public float topDrop = 0.10f;      // Slightly below eye height
    public float bottomDrop = 0.55f;   // Hits walls, counters, and tables without touching the floor
    public bool debugLogs = true;

    private Vector3 lastSafePos;
    private Vector3 lastOriginPos;
    private bool initialized = false;
    private readonly HashSet<Collider> ignoredAtSpawn = new HashSet<Collider>();
    private float nextLogTime = 0f;

    void Start()
    {
        if (xrOrigin == null) xrOrigin = transform;
        if (playerCamera == null && Camera.main != null) playerCamera = Camera.main.transform;

        if (debugLogs)
        {
            Debug.Log($"[SimpleHeadCollision] Active! Origin={xrOrigin?.name}, Camera={playerCamera?.name}");
        }
    }

    void LateUpdate()
    {
        if (xrOrigin == null || playerCamera == null) return;

        // First frame: record starting position and ignore ONLY colliders we spawned inside
        if (!initialized)
        {
            lastSafePos = playerCamera.position;
            lastOriginPos = xrOrigin.position;
            RecordSpawnOverlaps(lastSafePos);
            initialized = true;
            return;
        }

        // If CoffeeCarryAndSit moved XR Origin directly (sitting/standing), accept the new spot
        if (Vector3.Distance(xrOrigin.position, lastOriginPos) > 0.005f)
        {
            lastSafePos = playerCamera.position;
            lastOriginPos = xrOrigin.position;
            return;
        }

        Vector3 currentPos = playerCamera.position;
        Vector3 moveXZ = new Vector3(currentPos.x - lastSafePos.x, 0f, currentPos.z - lastSafePos.z);

        if (moveXZ.sqrMagnitude < 0.000001f)
        {
            lastSafePos.y = currentPos.y;
            return;
        }

        bool pathHit = PathBlocked(lastSafePos, currentPos, out Vector3 hitNormal, out string hitName);
        bool endHit = IsBlocked(currentPos, out string overlapName);

        if (!pathHit && !endHit)
        {
            lastSafePos = currentPos;
        }
        else
        {
            if (debugLogs && Time.time >= nextLogTime)
            {
                Debug.Log($"[SimpleHeadCollision] Blocked by: {(pathHit ? hitName : overlapName)}");
                nextLogTime = Time.time + 0.5f;
            }

            bool slid = false;
            if (pathHit)
            {
                Vector3 slideMove = Vector3.ProjectOnPlane(moveXZ, hitNormal);
                slideMove.y = 0f;

                if (slideMove.sqrMagnitude > 0.000001f)
                {
                    Vector3 slideTarget = new Vector3(
                        lastSafePos.x + slideMove.x,
                        currentPos.y,
                        lastSafePos.z + slideMove.z
                    );

                    if (!PathBlocked(lastSafePos, slideTarget, out _, out _) && !IsBlocked(slideTarget, out _))
                    {
                        xrOrigin.position += new Vector3(slideTarget.x - currentPos.x, 0f, slideTarget.z - currentPos.z);
                        lastSafePos = slideTarget;
                        slid = true;
                    }
                }
            }

            if (!slid)
            {
                xrOrigin.position += new Vector3(lastSafePos.x - currentPos.x, 0f, lastSafePos.z - currentPos.z);
                lastSafePos.y = currentPos.y;
            }
        }

        lastOriginPos = xrOrigin.position;
    }

    private void RecordSpawnOverlaps(Vector3 eyePos)
    {
        ignoredAtSpawn.Clear();
        Vector3 top = new Vector3(eyePos.x, eyePos.y - topDrop, eyePos.z);
        Vector3 bottom = new Vector3(eyePos.x, eyePos.y - bottomDrop, eyePos.z);

        Collider[] hits = Physics.OverlapCapsule(top, bottom, bodyRadius, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].transform.IsChildOf(xrOrigin)) continue;
            ignoredAtSpawn.Add(hits[i]);
            if (debugLogs)
                Debug.LogWarning($"[SimpleHeadCollision] Spawned inside '{hits[i].name}' — ignoring this collider so others still block you.");
        }
    }

    private bool ShouldIgnore(Collider col)
    {
        return col == null || col.transform.IsChildOf(xrOrigin) || ignoredAtSpawn.Contains(col);
    }

    private bool IsBlocked(Vector3 eyePos, out string hitName)
    {
        hitName = "";
        Vector3 top = new Vector3(eyePos.x, eyePos.y - topDrop, eyePos.z);
        Vector3 bottom = new Vector3(eyePos.x, eyePos.y - bottomDrop, eyePos.z);

        Collider[] hits = Physics.OverlapCapsule(top, bottom, bodyRadius, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
        {
            if (ShouldIgnore(hits[i])) continue;
            hitName = hits[i].name;
            return true;
        }
        return false;
    }

    private bool PathBlocked(Vector3 fromEye, Vector3 toEye, out Vector3 hitNormal, out string hitName)
    {
        hitNormal = Vector3.zero;
        hitName = "";
        Vector3 dir = new Vector3(toEye.x - fromEye.x, 0f, toEye.z - fromEye.z);
        float dist = dir.magnitude;
        if (dist < 0.0001f) return false;

        Vector3 top = new Vector3(fromEye.x, fromEye.y - topDrop, fromEye.z);
        Vector3 bottom = new Vector3(fromEye.x, fromEye.y - bottomDrop, fromEye.z);

        RaycastHit[] hits = Physics.CapsuleCastAll(top, bottom, bodyRadius, dir / dist, dist, ~0, QueryTriggerInteraction.Ignore);
        float closestDist = float.MaxValue;
        bool found = false;

        for (int i = 0; i < hits.Length; i++)
        {
            if (ShouldIgnore(hits[i].collider)) continue;
            if (hits[i].distance < closestDist)
            {
                closestDist = hits[i].distance;
                hitNormal = hits[i].normal;
                hitName = hits[i].collider.name;
                found = true;
            }
        }
        return found;
    }

}