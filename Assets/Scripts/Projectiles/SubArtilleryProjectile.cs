using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class SubArtilleryProjectile : MonoBehaviour
{
    private float damage;
    private float aoeRadius;
    private GameObject source;
    private GameObject vfxImpactPrefab;

    private Rigidbody rb;
    private bool hasExploded;
    private bool isActive;
    private Coroutine lifetimeRoutine;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public void Initialize(
        float damageAmount,
        float radius,
        Vector3 fallVelocity,
        GameObject impactVfx,
        GameObject sourceObject = null)
    {
        damage = damageAmount;
        aoeRadius = radius;
        source = sourceObject;
        vfxImpactPrefab = impactVfx;

        hasExploded = false;
        isActive = true;

        rb.useGravity = true;
        rb.isKinematic = false;
        rb.linearVelocity = fallVelocity;

        if (lifetimeRoutine != null) StopCoroutine(lifetimeRoutine);
        lifetimeRoutine = StartCoroutine(LifetimeDespawn(6f));
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!isActive || hasExploded || other.CompareTag("Enemy") || other.isTrigger) return;
        Explode();
    }

    private void Explode()
    {
        if (hasExploded) return;
        hasExploded = true;
        isActive = false;

        if (vfxImpactPrefab != null)
        {
            ObjectPoolManager.SpawnObject(
                vfxImpactPrefab,
                transform.position,
                Quaternion.identity,
                ObjectPoolManager.PoolType.ParticleSystems
            );
        }

        Collider[] hitColliders = Physics.OverlapSphere(transform.position, aoeRadius);
        foreach (Collider hit in hitColliders)
        {
            if (hit.CompareTag("Player") && hit.TryGetComponent(out IDamageable damageable))
            {
                DamageInfo info = new DamageInfo
                {
                    amount = damage,
                    isCritical = false,
                    knockback = 0f,
                    source = source
                };

                damageable.TakeDamage(info);
            }
        }

        ReturnToPool();
    }

    private IEnumerator LifetimeDespawn(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (isActive && !hasExploded)
        {
            ReturnToPool();
        }
    }

    private void ReturnToPool()
    {
        isActive = false;
        if (lifetimeRoutine != null)
        {
            StopCoroutine(lifetimeRoutine);
            lifetimeRoutine = null;
        }

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        ObjectPoolManager.ReturnObjectToPool(gameObject, ObjectPoolManager.PoolType.Projectiles);
    }

    private void OnDisable()
    {
        isActive = false;
        if (lifetimeRoutine != null)
        {
            StopCoroutine(lifetimeRoutine);
            lifetimeRoutine = null;
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1, 0.4f, 0f, 0.3f);
        Gizmos.DrawSphere(transform.position, aoeRadius);
    }
}