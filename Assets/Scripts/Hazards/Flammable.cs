using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PhysicsBlock))]
public class Flammable : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float burnDuration = 5f;
    [SerializeField, Min(0f)] private float damagePerSecond = 5f;
    [SerializeField, Min(0.1f)] private float spreadInterval = 1f;
    [SerializeField, Range(0f, 1f)] private float spreadChance = 0.5f;
    [SerializeField, Min(0f)] private float spreadDistance = 0.1f;
    [SerializeField] private ParticleSystem fireEffect;
    [SerializeField, Min(0f)] private float flamesPerUnit = 45f;

    public bool IsBurning { get; private set; }
    public bool IsBurnt { get; private set; }

    private PhysicsBlock block;
    private SpriteRenderer sr;
    private ParticleSystem fx;
    private float burnLeft;
    private float spreadTimer;

    private void Awake()
    {
        block = GetComponent<PhysicsBlock>();
        sr = GetComponent<SpriteRenderer>();
    }

    public void Ignite()
    {
        if (IsBurning || IsBurnt) return;
        IsBurning = true;
        burnLeft = burnDuration;
        spreadTimer = spreadInterval;

        if (fireEffect == null) return;
        fx = Instantiate(fireEffect, transform);
        fx.transform.localPosition = Vector3.zero;
        fx.transform.localRotation = Quaternion.identity;
        Vector2 size = VisualSize();
        var shape = fx.shape;
        shape.scale = new Vector3(size.x / Mathf.Abs(transform.lossyScale.x), size.y / Mathf.Abs(transform.lossyScale.y), 0.01f);
        var emission = fx.emission;
        emission.rateOverTime = Mathf.Max(6f, size.x * size.y * flamesPerUnit);
        fx.Play(true);
    }

    private void Update()
    {
        if (!IsBurning) return;

        block.TakeDamage(damagePerSecond * Time.deltaTime);
        if (!this) return;

        spreadTimer -= Time.deltaTime;
        if (spreadTimer <= 0f)
        {
            spreadTimer = spreadInterval;
            Spread();
        }

        burnLeft -= Time.deltaTime;
        if (burnLeft <= 0f) Extinguish();
    }

    private void Spread()
    {
        Collider2D own = GetComponent<Collider2D>();
        if (own == null) return;
        var hits = new List<Collider2D>();
        var filter = new ContactFilter2D { useTriggers = false };
        Vector2 size = (Vector2)own.bounds.size + Vector2.one * (spreadDistance * 2f);
        Physics2D.OverlapBox(own.bounds.center, size, 0f, filter, hits);
        foreach (Collider2D col in hits)
        {
            if (col == own) continue;
            Flammable other = col.GetComponentInParent<Flammable>();
            if (other != null && other != this && Random.value < spreadChance) other.Ignite();
        }
    }

    private void Extinguish()
    {
        IsBurning = false;
        IsBurnt = true;
        if (fx == null) return;
        fx.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        Destroy(fx.gameObject, 2f);
    }

    private Vector2 VisualSize()
    {
        if (sr == null || sr.sprite == null) return Vector2.one;
        if (sr.drawMode != SpriteDrawMode.Simple) return sr.size;
        Vector3 s = transform.lossyScale;
        return Vector2.Scale(sr.sprite.bounds.size, new Vector2(Mathf.Abs(s.x), Mathf.Abs(s.y)));
    }
}
