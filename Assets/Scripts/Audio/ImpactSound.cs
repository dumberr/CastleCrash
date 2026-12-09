using UnityEngine;

/// <summary>
/// Sunetele unui corp fizic: impact (volum dupa viteza loviturii), spargere si explozie.
///
/// AudioManager il adauga automat pe blocuri, inamici si proiectile, deci nu trebuie
/// pus manual. Se poate pune pe un prefab ca sa fortati alt material decat cel ghicit.
///
/// Cand se lovesc doua corpuri care au ImpactSound, se aude unul singur: cel cu
/// prioritatea mai mare (inamic > bloc > proiectil), ca sticla lovita de o piatra
/// sa sune a sticla.
/// </summary>
[DisallowMultipleComponent]
public class ImpactSound : MonoBehaviour
{
    [Tooltip("Auto = ghicit dupa tipul inamicului / numele materialului fizic.")]
    [SerializeField] private SurfaceMaterial material = SurfaceMaterial.Auto;
    [Tooltip("Sub aceasta viteza relativa impactul nu se aude (blocuri care se aseaza).")]
    [SerializeField, Min(0f)] private float minImpactSpeed = 1.5f;
    [Tooltip("De la aceasta viteza in sus sunetul are volum maxim.")]
    [SerializeField, Min(0.1f)] private float fullVolumeSpeed = 12f;
    [Tooltip("Pauza minima intre doua impacturi ale aceluiasi corp.")]
    [SerializeField, Min(0f)] private float cooldown = 0.12f;

    public SurfaceMaterial Material { get; private set; }
    /// <summary>Inamic 2, bloc 1, proiectil 0.</summary>
    public int Priority { get; private set; }

    private PhysicsBlock block;
    private ExplosiveProjectile explosive;
    private float lastImpactTime = -10f;
    private bool explosionPlayed;

    /// <summary>Adauga componenta daca lipseste.</summary>
    public static ImpactSound Ensure(GameObject go)
    {
        if (go == null) return null;
        var sound = go.GetComponent<ImpactSound>();
        return sound != null ? sound : go.AddComponent<ImpactSound>();
    }

    private void Awake()
    {
        block = GetComponent<PhysicsBlock>();
        explosive = GetComponent<ExplosiveProjectile>();

        Material = material != SurfaceMaterial.Auto ? material : SurfaceMaterials.Detect(gameObject);
        Priority = GetComponent<Enemy>() != null ? 2 : block != null ? 1 : 0;
    }

    private void OnEnable()
    {
        if (block != null) block.Broken += OnBroken;
    }

    private void OnDisable()
    {
        if (block != null) block.Broken -= OnBroken;
    }

    private void Update()
    {
        // Butoiul exploziv nu are eveniment propriu, deci urmarim starea lui.
        if (explosive == null || explosionPlayed || !explosive.HasExploded) return;
        explosionPlayed = true;
        AudioManager.PlayExplosionAt(transform.position);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (explosive != null) return; // butoiul explodeaza la impact; se aude explozia

        float speed = collision.relativeVelocity.magnitude;
        if (speed < minImpactSpeed || Time.time - lastImpactTime < cooldown) return;

        var other = collision.collider.GetComponentInParent<ImpactSound>();
        if (other != null && !ShouldPlayAgainst(other)) return;

        lastImpactTime = Time.time;
        Vector2 point = collision.contactCount > 0 ? collision.GetContact(0).point : (Vector2)transform.position;
        float intensity = Mathf.InverseLerp(minImpactSpeed, fullVolumeSpeed, speed);
        AudioManager.PlayImpactAt(Material, point, intensity);
    }

    private bool ShouldPlayAgainst(ImpactSound other)
    {
        if (other.Priority != Priority) return Priority > other.Priority;
        return GetInstanceID() > other.GetInstanceID();
    }

    private void OnBroken(PhysicsBlock _)
    {
        AudioManager.PlayBreakAt(Material, transform.position);
    }
}
