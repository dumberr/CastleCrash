using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Projectile))]
public class FireProjectile : MonoBehaviour
{
    [SerializeField, Min(0f)] private float igniteRadius = 0.6f;
    [SerializeField] private ParticleSystem trail;

    private Projectile projectile;

    private void Awake() => projectile = GetComponent<Projectile>();

    private void OnEnable()
    {
        projectile.Launched += OnLaunched;
        projectile.Finished += OnFinished;
    }

    private void OnDisable()
    {
        projectile.Launched -= OnLaunched;
        projectile.Finished -= OnFinished;
    }

    private void OnLaunched(Projectile p, Vector2 velocity)
    {
        if (trail != null) trail.Play(true);
    }

    private void OnFinished(Projectile p)
    {
        if (trail != null) trail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!projectile.IsLaunched || projectile.IsFinished) return;

        var hits = new List<Collider2D>();
        var filter = new ContactFilter2D { useTriggers = false };
        Physics2D.OverlapCircle(transform.position, igniteRadius, filter, hits);
        foreach (Collider2D col in hits)
        {
            Flammable f = col.GetComponentInParent<Flammable>();
            if (f != null) f.Ignite();
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, igniteRadius);
    }
#endif
}
