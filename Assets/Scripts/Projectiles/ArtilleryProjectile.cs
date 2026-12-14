using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ArtilleryProjectile : MonoBehaviour
{
    private float damage;
    private float aoeRadius;
    private GameObject source;

    private Vector3 startPos;
    private Vector3 targetAirburstPos;
    private float splitHeightY;
    private float groundWorldY;
    private float flightDuration;
    private float arcPeakHeight;

    private GameObject subProjectilePrefab;
    private GameObject impactMarkerPrefab;
    private int splitCount;
    private float spreadRadius;
    private float minSubSpacing;
    private float subFallTime;

    private GameObject vfxSplitPrefab;
    private GameObject vfxImpactPrefab;

    private float elapsed;
    private float previousY;
    private bool hasSplit;
    private bool isActive;
    private Coroutine safetyRoutine;

    public void Initialize(
        float damageAmount,
        float radius,
        Vector3 startPosition,
        Vector3 targetAirburstPos,
        float splitHeightY,
        float groundY,
        float duration,
        float peakHeight,
        GameObject subPrefab,
        GameObject markerPrefab,
        int splitAmount,
        float spread,
        float minSpacing,
        float fallTime,
        GameObject splitVfx,
        GameObject impactVfx,
        GameObject sourceObject = null)
    {
        damage = damageAmount;
        aoeRadius = radius;
        source = sourceObject;

        startPos = startPosition;
        this.targetAirburstPos = targetAirburstPos;
        this.splitHeightY = splitHeightY;
        groundWorldY = groundY;
        flightDuration = Mathf.Max(0.05f, duration);
        arcPeakHeight = peakHeight;

        subProjectilePrefab = subPrefab;
        impactMarkerPrefab = markerPrefab;
        splitCount = Mathf.Max(1, splitAmount);
        spreadRadius = Mathf.Max(0.1f, spread);
        minSubSpacing = Mathf.Max(0f, minSpacing);
        subFallTime = Mathf.Max(0.05f, fallTime);

        vfxSplitPrefab = splitVfx;
        vfxImpactPrefab = impactVfx;

        elapsed = 0f;
        hasSplit = false;
        isActive = true;

        transform.position = startPos;
        previousY = startPos.y;

        if (safetyRoutine != null) StopCoroutine(safetyRoutine);
        safetyRoutine = StartCoroutine(SafetyDespawn(10f));
    }

    private void Update()
    {
        if (!isActive || hasSplit) return;

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / flightDuration);

        Vector3 nextPos = EvaluateTrajectory(t);

        Vector3 moveDelta = nextPos - transform.position;
        if (moveDelta.sqrMagnitude > 0.0001f)
        {
            transform.forward = moveDelta.normalized;
        }

        // Aufplatzen, sobald die feste World-Y-Split-Höhe erreicht oder überschritten wird
        bool crossedUpward = previousY < splitHeightY && nextPos.y >= splitHeightY;
        bool alreadyAtOrAbove = nextPos.y >= splitHeightY && t >= 0.25f;

        if (crossedUpward || alreadyAtOrAbove || t >= 1f)
        {
            Vector3 burstPos = new Vector3(nextPos.x, Mathf.Max(nextPos.y, splitHeightY), nextPos.z);
            transform.position = burstPos;
            SplitAtFixedHeight(burstPos);
            return;
        }

        transform.position = nextPos;
        previousY = nextPos.y;
    }

    private Vector3 EvaluateTrajectory(float t)
    {
        Vector3 pos = Vector3.Lerp(startPos, targetAirburstPos, t);
        pos.y += Mathf.Sin(t * Mathf.PI) * arcPeakHeight;
        return pos;
    }

    private void SplitAtFixedHeight(Vector3 burstPos)
    {
        if (hasSplit) return;
        hasSplit = true;
        isActive = false;

        if (vfxSplitPrefab != null)
        {
            ObjectPoolManager.SpawnObject(
                vfxSplitPrefab,
                burstPos,
                Quaternion.identity,
                ObjectPoolManager.PoolType.ParticleSystems
            );
        }

        // Punkt direkt unter dem Split auf Bodenhöhe (unabhängig vom Spieler)
        Vector3 underSplitGroundCenter = new Vector3(burstPos.x, groundWorldY, burstPos.z);
        List<Vector3> impactPoints = GenerateSpacedImpactPoints(underSplitGroundCenter, splitCount, spreadRadius, minSubSpacing);

        for (int i = 0; i < impactPoints.Count; i++)
        {
            Vector3 impactSpot = impactPoints[i];

            // 1. Bodenmarkierung spawnen, sobald das Sub-Projektil losfliegt
            if (impactMarkerPrefab != null)
            {
                GameObject markerObj = ObjectPoolManager.SpawnObject(
                    impactMarkerPrefab,
                    impactSpot + Vector3.up * 0.02f,
                    Quaternion.identity,
                    ObjectPoolManager.PoolType.GameObjects
                );

                if (markerObj != null && markerObj.TryGetComponent(out ArtilleryImpactMarker marker))
                {
                    marker.Initialize(subFallTime, aoeRadius);
                }
            }

            // 2. Sub-Projektil losfliegen lassen
            if (subProjectilePrefab != null)
            {
                GameObject subObj = ObjectPoolManager.SpawnObject(
                    subProjectilePrefab,
                    burstPos,
                    Quaternion.identity,
                    ObjectPoolManager.PoolType.Projectiles
                );

                if (subObj != null && subObj.TryGetComponent(out SubArtilleryProjectile subProj))
                {
                    Vector3 fallVel = CalculateBallisticVelocity(burstPos, impactSpot, subFallTime);
                    subProj.Initialize(damage, aoeRadius, fallVel, vfxImpactPrefab, source);
                }
            }
        }

        ReturnToPool();
    }

    private List<Vector3> GenerateSpacedImpactPoints(Vector3 center, int count, float radius, float minSpacing)
    {
        List<Vector3> chosenPoints = new List<Vector3>(count);
        const int maxAttemptsPerPoint = 25;

        for (int i = 0; i < count; i++)
        {
            Vector3 bestCandidate = Vector3.zero;
            float bestMinDistSq = -1f;
            bool foundValid = false;

            for (int attempt = 0; attempt < maxAttemptsPerPoint; attempt++)
            {
                Vector2 offset2D = Random.insideUnitCircle * radius;
                Vector3 candidate = new Vector3(center.x + offset2D.x, center.y, center.z + offset2D.y);

                float nearestDistSq = float.MaxValue;
                for (int j = 0; j < chosenPoints.Count; j++)
                {
                    float dx = candidate.x - chosenPoints[j].x;
                    float dz = candidate.z - chosenPoints[j].z;
                    float dSq = dx * dx + dz * dz;
                    if (dSq < nearestDistSq)
                    {
                        nearestDistSq = dSq;
                    }
                }

                if (chosenPoints.Count == 0 || nearestDistSq >= minSpacing * minSpacing)
                {
                    bestCandidate = candidate;
                    foundValid = true;
                    break;
                }

                if (nearestDistSq > bestMinDistSq)
                {
                    bestMinDistSq = nearestDistSq;
                    bestCandidate = candidate;
                }
            }

            if (!foundValid && chosenPoints.Count == 0)
            {
                Vector2 offset2D = Random.insideUnitCircle * radius;
                bestCandidate = new Vector3(center.x + offset2D.x, center.y, center.z + offset2D.y);
            }

            chosenPoints.Add(bestCandidate);
        }

        return chosenPoints;
    }

    private Vector3 CalculateBallisticVelocity(Vector3 start, Vector3 end, float time)
    {
        Vector3 displacement = end - start;
        Vector3 vel = displacement / time;
        vel.y += 0.5f * Mathf.Abs(Physics.gravity.y) * time;
        return vel;
    }

    private IEnumerator SafetyDespawn(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (isActive && !hasSplit)
        {
            ReturnToPool();
        }
    }

    private void ReturnToPool()
    {
        isActive = false;
        if (safetyRoutine != null)
        {
            StopCoroutine(safetyRoutine);
            safetyRoutine = null;
        }
        ObjectPoolManager.ReturnObjectToPool(gameObject, ObjectPoolManager.PoolType.Projectiles);
    }

    private void OnDisable()
    {
        isActive = false;
        if (safetyRoutine != null)
        {
            StopCoroutine(safetyRoutine);
            safetyRoutine = null;
        }
    }
}