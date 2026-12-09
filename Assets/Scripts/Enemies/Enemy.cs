using System;
using System.Collections;
using UnityEngine;

public enum EnemyType { Soldier, Knight, King }

/// <summary>
/// Inamic (Sprint 3) — soldatii Regelui Nebun si Regele.
///
/// Viata si damage-ul vin din PhysicsBlock, iar conditia de victorie din LevelTarget
/// (ambele pe acelasi obiect). Componenta asta doar identifica tipul inamicului si
/// semnaleaza loviturile puternice (evenimentul Hit), ca sa se poata lega animatii
/// si sunete. Vizualul e format din copii cu SpriteRenderer, fara collider.
/// </summary>
[RequireComponent(typeof(PhysicsBlock), typeof(LevelTarget))]
public class Enemy : MonoBehaviour
{
    [SerializeField] private EnemyType type = EnemyType.Soldier;

    [Header("Lovitura")]
    [Tooltip("Sub aceasta viteza relativa impactul nu conteaza ca lovitura (ca minImpactSpeed din PhysicsBlock).")]
    [SerializeField, Min(0f)] private float hitThreshold = 1.5f;

    [Header("Flash la lovitura")]
    [SerializeField] private bool flashOnHit = true;
    [SerializeField] private Color flashColor = Color.white;
    [SerializeField, Min(0f)] private float flashDuration = 0.1f;

    /// <summary>Inamicul a fost lovit (viteza relativa a impactului). Se apeleaza si la lovitura fatala.</summary>
    public event Action<Enemy, float> Hit;

    public EnemyType Type => type;

    private SpriteRenderer[] renderers;
    private Color[] baseColors;
    private Coroutine flashRoutine;

    private void Awake()
    {
        renderers = GetComponentsInChildren<SpriteRenderer>();
        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) baseColors[i] = renderers[i].color;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        float impactSpeed = collision.relativeVelocity.magnitude;
        if (impactSpeed < hitThreshold) return;

        Hit?.Invoke(this, impactSpeed);
        if (flashOnHit && flashDuration > 0f && isActiveAndEnabled)
        {
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(Flash());
        }
    }

    private IEnumerator Flash()
    {
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) renderers[i].color = flashColor;

        yield return new WaitForSeconds(flashDuration);

        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) renderers[i].color = baseColors[i];
        flashRoutine = null;
    }
}
