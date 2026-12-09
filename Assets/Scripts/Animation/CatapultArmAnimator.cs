using UnityEngine;

/// <summary>
/// Animatii (Sprint 3) — bratul catapultei se arunca inainte la lansare si revine.
///
/// Animator-ul sta pe obiectul ArmSwing (copil al lui ArmPivot): ArmPivot e rotit de
/// CatapultAiming dupa unghiul de tintire, iar ArmSwing adauga miscarea de aruncare
/// peste el, deci animatia nu se bate cap in cap cu tintirea.
///
/// Parametri Animator: Launch (trigger), FacingLeft (bool — clipul e oglindit).
/// </summary>
[RequireComponent(typeof(ProjectileLauncher))]
public class CatapultArmAnimator : MonoBehaviour
{
    private static readonly int LaunchHash = Animator.StringToHash("Launch");
    private static readonly int FacingLeftHash = Animator.StringToHash("FacingLeft");

    [Tooltip("Animator-ul de pe ArmSwing. Gol = cautat in copii.")]
    [SerializeField] private Animator animator;

    private ProjectileLauncher launcher;

    private void Awake()
    {
        launcher = GetComponent<ProjectileLauncher>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    private void OnEnable() => launcher.ProjectileLaunched += OnLaunched;
    private void OnDisable() => launcher.ProjectileLaunched -= OnLaunched;

    private void Start()
    {
        if (animator != null && launcher.Aiming != null)
            animator.SetBool(FacingLeftHash, !launcher.Aiming.FacingRight);
    }

    private void OnLaunched(Projectile projectile)
    {
        if (animator == null || !animator.isActiveAndEnabled) return;
        animator.SetBool(FacingLeftHash, !launcher.Aiming.FacingRight);
        animator.SetTrigger(LaunchHash);
    }
}
