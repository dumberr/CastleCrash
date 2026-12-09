using UnityEngine;

/// <summary>
/// Animatii (Sprint 3) — soldatii, cavalerii si regele respira (idle) si tresar cand sunt loviti.
///
/// Animator-ul sta pe copilul Visual, care contine toate sprite-urile inamicului.
/// Corpul fizic (Rigidbody2D + collider) ramane pe radacina, deci animatia nu
/// misca fizica. Loviturile vin din evenimentul Enemy.Hit.
///
/// Parametri Animator: Hit (trigger).
/// </summary>
[RequireComponent(typeof(Enemy))]
public class EnemyAnimator : MonoBehaviour
{
    private static readonly int HitHash = Animator.StringToHash("Hit");
    private static readonly int IdleHash = Animator.StringToHash("Idle");

    [Tooltip("Animator-ul de pe copilul Visual. Gol = cautat in copii.")]
    [SerializeField] private Animator animator;
    [Tooltip("Fiecare inamic incepe idle-ul din alt punct, ca sa nu respire toti la fel.")]
    [SerializeField] private bool randomizeIdlePhase = true;
    [Tooltip("Viteza idle-ului variaza putin de la un inamic la altul.")]
    [SerializeField] private Vector2 idleSpeedRange = new Vector2(0.9f, 1.1f);

    private Enemy enemy;

    private void Awake()
    {
        enemy = GetComponent<Enemy>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    private void OnEnable() => enemy.Hit += OnHit;
    private void OnDisable() => enemy.Hit -= OnHit;

    private void Start()
    {
        if (animator == null) return;
        animator.speed = Random.Range(idleSpeedRange.x, idleSpeedRange.y);
        if (randomizeIdlePhase) animator.Play(IdleHash, 0, Random.value);
    }

    private void OnHit(Enemy _, float impactSpeed)
    {
        if (animator != null && animator.isActiveAndEnabled) animator.SetTrigger(HitHash);
    }
}
