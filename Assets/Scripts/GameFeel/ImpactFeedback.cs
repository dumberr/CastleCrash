using UnityEngine;

/// <summary>
/// Trimite loviturile unui corp catre GameFeel (screen shake / hitstop).
/// GameFeel il adauga automat pe proiectile (la lansare) si pe blocuri.
///
/// Forta impactului = viteza relativa x masa. Cand se lovesc doua blocuri conteaza masa
/// celui mai usor, ca o scandura care atinge un bloc de piatra sa nu cutremure ecranul.
/// </summary>
[DisallowMultipleComponent]
public class ImpactFeedback : MonoBehaviour
{
    private GameFeel owner;
    private bool isProjectile;
    private Rigidbody2D body;
    private ExplosiveProjectile explosive;
    private bool explosionReported;

    public static void Attach(GameObject go, GameFeel owner, bool isProjectile)
    {
        if (go == null) return;
        var fb = go.GetComponent<ImpactFeedback>();
        if (fb == null) fb = go.AddComponent<ImpactFeedback>();
        fb.owner = owner;
        fb.isProjectile = isProjectile;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        explosive = GetComponent<ExplosiveProjectile>();
    }

    private void Update()
    {
        // ExplosiveProjectile nu are eveniment propriu, deci urmarim starea lui.
        if (explosive == null || explosionReported || !explosive.HasExploded) return;
        explosionReported = true;
        if (owner != null) owner.ReportExplosion();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (owner == null || explosive != null) return; // butoiul: conteaza explozia

        float speed = collision.relativeVelocity.magnitude;
        float mass = body != null ? body.mass : 1f;

        if (!isProjectile)
        {
            // Lovit de proiectil: impactul il raporteaza proiectilul (cu hitstop).
            if (collision.collider.GetComponentInParent<Projectile>() != null) return;
            // Doua blocuri: raporteaza unul singur.
            var other = collision.collider.GetComponentInParent<ImpactFeedback>();
            if (other != null && !other.isProjectile && other.GetInstanceID() > GetInstanceID()) return;

            Rigidbody2D otherBody = collision.rigidbody;
            if (otherBody != null) mass = Mathf.Min(mass, otherBody.mass);
        }

        owner.ReportImpact(isProjectile, speed * mass);
    }
}
