using UnityEngine;

[CreateAssetMenu(fileName = "EnemyProfile", menuName = "ScriptableObjects/Enemy Artillery Profile")]
public class EnemyArtilleryProfile : EnemyProfileSO
{
    [Header("Artillery & Sub-Projectile Settings")]
    public GameObject projectileAOE;
    public GameObject subProjectilePrefab;
    public GameObject impactMarkerPrefab;

    [Tooltip("VFX Prefabs")]
    public GameObject vfxMuzzleSpawn;
    public GameObject vfxAirburstSplit;
    public GameObject vfxSubImpact;

    [Header("Ballistics & Prediction")]
    [Tooltip("Min Range")]
    public float minRange = 5.0f;

    [Tooltip("Base Flight Estimation")]
    public float flightTime = 1.2f;

    [Tooltip("Height of the Split above Ground")]
    public float splitWorldY = 9f;

    [Tooltip("Additional overarch above split point")]
    public float arcPeakHeight = 2.0f;

    [Header("Split & AOE Settings")]
    public int splitCount = 6;

    [Tooltip("Spread around the estimated player pos")]
    public float spreadRadius = 4f;

    [Tooltip("Min distance between ground prediction(X,Z) of subprojectiles")]
    public float minSubSpacing = 1.4f;

    [Tooltip("Airtime between split and impact")]
    public float subFallTime = 0.65f;

    [Tooltip("Radius of the explosion")]
    public float aoeRadius = 3.5f;

    [Tooltip("Ground height of World Axis (Y)")]
    public float groundWorldY = 0.0f;

    public override void ExecuteAttack(EnemyBrain enemy)
    {
        if (projectileAOE == null || enemy == null || enemy.PlayerTarget == null) return;

        Vector3 spawnPos = enemy.transform.position + Vector3.up * 1.5f;
        Vector3 playerPos = enemy.PlayerTarget.position;
        Vector3 playerVelocity = Player.Instance != null ? Player.Instance.AvatarVelocity : Vector3.zero;

        // movement prediction
        float t = Mathf.Max(0.1f, flightTime);
        Vector3 predictedPos = playerPos + playerVelocity * t;

        // min range to player
        Vector2 enemyXZ = new Vector2(enemy.transform.position.x, enemy.transform.position.z);
        Vector2 targetXZ = new Vector2(predictedPos.x, predictedPos.z);
        Vector2 toTargetXZ = targetXZ - enemyXZ;
        float distXZ = toTargetXZ.magnitude;

        if (distXZ < minRange)
        {
            Vector2 dirXZ = distXZ > 0.0001f ? toTargetXZ / distXZ : new Vector2(enemy.transform.forward.x, enemy.transform.forward.z).normalized;
            if (dirXZ.sqrMagnitude < 0.0001f) dirXZ = Vector2.right;
            targetXZ = enemyXZ + dirXZ * minRange;
        }

        // destination from fixed world split height
        Vector3 airburstTargetPos = new Vector3(targetXZ.x, splitWorldY, targetXZ.y);

        if (vfxMuzzleSpawn != null)
        {
            ObjectPoolManager.SpawnObject(
                vfxMuzzleSpawn,
                spawnPos,
                Quaternion.identity,
                ObjectPoolManager.PoolType.ParticleSystems
            );
        }

        GameObject projObj = ObjectPoolManager.SpawnObject(
            projectileAOE,
            spawnPos,
            Quaternion.identity,
            ObjectPoolManager.PoolType.Projectiles
        );

        if (projObj != null && projObj.TryGetComponent(out ArtilleryProjectile artilleryProj))
        {
            artilleryProj.Initialize(
                damageAmount: damage,
                radius: aoeRadius,
                startPosition: spawnPos,
                targetAirburstPos: airburstTargetPos,
                splitHeightY: splitWorldY,
                groundY: groundWorldY,
                duration: t,
                peakHeight: arcPeakHeight,
                subPrefab: subProjectilePrefab,
                markerPrefab: impactMarkerPrefab,
                splitAmount: splitCount,
                spread: spreadRadius,
                minSpacing: minSubSpacing,
                fallTime: subFallTime,
                splitVfx: vfxAirburstSplit,
                impactVfx: vfxSubImpact,
                sourceObject: enemy.gameObject
            );
        }
    }
}