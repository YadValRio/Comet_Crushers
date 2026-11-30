using UnityEngine;

/// <summary>
/// A short burst of glowing sparks that fly outward, shrink and disappear.
/// </summary>
public class HitEffect : MonoBehaviour
{
    const float Lifetime = 0.35f;

    static Material sparkMaterial;

    Vector3 velocity;
    float startSize;
    float age;

    public static void Burst(Vector3 position, int count, float size, float speed)
    {
        for (int i = 0; i < count; i++)
        {
            var spark = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spark.name = "Spark";
            spark.transform.SetPositionAndRotation(position, Random.rotation);
            spark.transform.localScale = Vector3.one * size;

            // sparks are visual only, so they must not block shots
            var collider = spark.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);

            var renderer = spark.GetComponent<Renderer>();
            if (sparkMaterial == null)
            {
                var color = new Color(1f, 0.6f, 0.1f);
                sparkMaterial = new Material(renderer.sharedMaterial) { color = color };
                sparkMaterial.EnableKeyword("_EMISSION");
                sparkMaterial.SetColor("_EmissionColor", color * 2f);
            }
            renderer.sharedMaterial = sparkMaterial;

            var effect = spark.AddComponent<HitEffect>();
            effect.velocity = Random.onUnitSphere * Random.Range(speed * 0.5f, speed);
            effect.startSize = size;
        }
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= Lifetime)
        {
            Destroy(gameObject);
            return;
        }

        transform.position += velocity * Time.deltaTime;
        transform.localScale = Vector3.one * (startSize * (1f - age / Lifetime));
    }
}
