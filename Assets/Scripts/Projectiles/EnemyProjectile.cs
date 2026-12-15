using UnityEngine;
using System.Collections;

public class EnemyProjectile : MonoBehaviour
{
    private float damage;
    private float speed;
    private GameObject source;
    private bool isInitialized = false;
    private Coroutine lifetimeRoutine;

    public void Initialize(float damageAmount, float moveSpeed, GameObject sourceObject = null, float lifetime = 5f)
    {
        damage = damageAmount;
        speed = moveSpeed;
        source = sourceObject;
        isInitialized = true;

        if (lifetimeRoutine != null) StopCoroutine(lifetimeRoutine);
        lifetimeRoutine = StartCoroutine(DespawnAfterLifetime(lifetime));
    }

    private void Update()
    {
        if (!isInitialized) return;

        transform.position += transform.forward * speed * Time.deltaTime;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!isInitialized) return;

        if (other.CompareTag("Player") && other.TryGetComponent(out IDamageable damageable))
        {
            DamageInfo info = new DamageInfo
            {
                amount = damage,
                isCritical = false,
                knockback = 0f,
                source = source
            };

            damageable.TakeDamage(info);
            ReturnToPool();
        }
        else if (!other.isTrigger)
        {
            ReturnToPool();
        }
    }

    private IEnumerator DespawnAfterLifetime(float delay)
    {
        yield return new WaitForSeconds(delay);
        ReturnToPool();
    }

    private void ReturnToPool()
    {
        isInitialized = false;
        if (lifetimeRoutine != null)
        {
            StopCoroutine(lifetimeRoutine);
            lifetimeRoutine = null;
        }
        ObjectPoolManager.ReturnObjectToPool(gameObject, ObjectPoolManager.PoolType.Projectiles);
    }

    private void OnDisable()
    {
        isInitialized = false;
        if (lifetimeRoutine != null)
        {
            StopCoroutine(lifetimeRoutine);
            lifetimeRoutine = null;
        }
    }
}