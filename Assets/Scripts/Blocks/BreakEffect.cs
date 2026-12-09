using UnityEngine;

[RequireComponent(typeof(PhysicsBlock))]
public class BreakEffect : MonoBehaviour
{
    [SerializeField] private ParticleSystem effect;
    [SerializeField, Min(0.01f)] private float referenceArea = 0.3f;
    [SerializeField] private Vector2 countScaleRange = new(0.6f, 4f);

    private PhysicsBlock block;
    private SpriteRenderer sr;

    private void Awake()
    {
        block = GetComponent<PhysicsBlock>();
        sr = GetComponent<SpriteRenderer>();
    }

    private void OnEnable() => block.Broken += OnBroken;
    private void OnDisable() => block.Broken -= OnBroken;

    private void OnBroken(PhysicsBlock _)
    {
        if (effect == null) return;

        Vector2 size = VisualSize();
        Vector3 center = sr != null ? sr.bounds.center : transform.position;
        ParticleSystem fx = Instantiate(effect, center, transform.rotation);

        float k = Mathf.Clamp(size.x * size.y / referenceArea, countScaleRange.x, countScaleRange.y);
        foreach (ParticleSystem ps in fx.GetComponentsInChildren<ParticleSystem>())
        {
            var shape = ps.shape;
            if (shape.enabled && shape.shapeType == ParticleSystemShapeType.Box)
                shape.scale = new Vector3(size.x, size.y, 0.01f);

            var emission = ps.emission;
            for (int i = 0; i < emission.burstCount; i++)
            {
                ParticleSystem.Burst burst = emission.GetBurst(i);
                burst.count = Mathf.Max(1f, burst.count.constant * k);
                emission.SetBurst(i, burst);
            }
        }
        fx.Play(true);
    }

    private Vector2 VisualSize()
    {
        if (sr == null || sr.sprite == null) return Vector2.one;
        if (sr.drawMode != SpriteDrawMode.Simple) return sr.size;
        Vector3 s = transform.lossyScale;
        return Vector2.Scale(sr.sprite.bounds.size, new Vector2(Mathf.Abs(s.x), Mathf.Abs(s.y)));
    }
}
