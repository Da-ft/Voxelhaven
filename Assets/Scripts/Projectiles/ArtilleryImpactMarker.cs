using UnityEngine;
using System.Collections;

public class ArtilleryImpactMarker : MonoBehaviour
{
    [SerializeField] private bool scaleToAoeDiameter = true;
    private Coroutine despawnRoutine;
    private Vector3 initialScale;

    private void Awake()
    {
        initialScale = transform.localScale;
    }

    public void Initialize(float duration, float aoeRadius)
    {
        if (scaleToAoeDiameter)
        {
            float diameter = Mathf.Max(0.1f, aoeRadius * 2f);
            transform.localScale = new Vector3(diameter, initialScale.y, diameter);
        }
        else
        {
            transform.localScale = initialScale;
        }

        if (despawnRoutine != null) StopCoroutine(despawnRoutine);
        despawnRoutine = StartCoroutine(DespawnAfter(Mathf.Max(0.05f, duration)));
    }

    private IEnumerator DespawnAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        despawnRoutine = null;
        transform.localScale = initialScale;
        ObjectPoolManager.ReturnObjectToPool(gameObject, ObjectPoolManager.PoolType.GameObjects);
    }

    private void OnDisable()
    {
        if (despawnRoutine != null)
        {
            StopCoroutine(despawnRoutine);
            despawnRoutine = null;
        }
        transform.localScale = initialScale;
    }
}