using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PhysicsBlock))]
public class PowderBarrel : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float radius = 2f;
    [SerializeField, Min(0f)] private float maxDamage = 50f;
    [SerializeField, Min(0f)] private float maxForce = 10f;
    [SerializeField, Range(0f, 1f)] private float upwardsModifier = 0.3f;
    [SerializeField] private GameObject explosionEffect;

    public bool HasExploded { get; private set; }

    private PhysicsBlock block;
    private GameFeel feel;

    private void Awake() => block = GetComponent<PhysicsBlock>();
    private void Start() => feel = FindFirstObjectByType<GameFeel>();
    private void OnEnable() => block.Broken += OnBroken;
    private void OnDisable() => block.Broken -= OnBroken;

    private void OnBroken(PhysicsBlock _) => Explode();

    private void Explode()
    {
        if (HasExploded) return;
        HasExploded = true;

        Vector2 center = transform.position;
        if (explosionEffect != null) Instantiate(explosionEffect, center, Quaternion.identity);
        if (feel != null) feel.ReportExplosion(); // shake + hitstop
        AudioManager.PlayExplosionAt(center);

        var hits = new List<Collider2D>(); // nu static: lant
        var filter = new ContactFilter2D { useTriggers = false };
        Physics2D.OverlapCircle(center, radius, filter, hits);

        var damaged = new HashSet<PhysicsBlock>();
        var pushed = new HashSet<Rigidbody2D>();
        foreach (Collider2D col in hits)
        {
            if (col == null || col.gameObject == gameObject) continue;

            float k = 1f - Mathf.Clamp01(Vector2.Distance(center, col.ClosestPoint(center)) / radius);
            if (k <= 0f) continue;

            Rigidbody2D body = col.attachedRigidbody;
            if (body != null && body.bodyType == RigidbodyType2D.Dynamic && pushed.Add(body))
            {
                Vector2 dir = body.worldCenterOfMass - center;
                if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
                dir = (dir.normalized + Vector2.up * upwardsModifier).normalized;
                body.WakeUp();
                body.AddForce(dir * (maxForce * k), ForceMode2D.Impulse);
            }

            PhysicsBlock other = col.GetComponentInParent<PhysicsBlock>();
            if (other != null && other != block && damaged.Add(other))
                other.TakeDamage(maxDamage * k);
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.4f, 0f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
#endif
}
