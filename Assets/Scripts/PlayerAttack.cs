using UnityEngine;
using UnityEngine.InputSystem;
using StarterAssets;

/// <summary>
/// Sistema de ataque do jogador (melee)
/// Pressione Botão Esquerdo do Mouse para atacar
/// </summary>
[RequireComponent(typeof(FirstPersonController))]
[RequireComponent(typeof(FirstPersonControllerExtension))]
public class PlayerAttack : MonoBehaviour
{
    [Header("Configuração de Ataque")]
    [Tooltip("Dano do ataque")]
    public float attackDamage = 35f;
    
    [Tooltip("Alcance do ataque")]
    public float attackRange = 2.5f;
    
    [Tooltip("Cooldown entre ataques (segundos)")]
    public float attackCooldown = 0.8f;
    
    [Tooltip("Raio do hitbox (esfera)")]
    public float hitSphereRadius = 0.5f;

    [Header("Visual")]
    [Tooltip("Layer do inimigo")]
    public LayerMask enemyLayer;
    
    [Tooltip("Efeito de acerto")]
    public ParticleSystem hitEffect;
    
    [Tooltip("Som de ataque")]
    public AudioClip attackSound;
    
    [Tooltip("Som de acerto no inimigo")]
    public AudioClip hitEnemySound;

    [Header("Camera Shake (opcional)")]
    public float cameraShakeIntensity = 0.2f;
    public float cameraShakeDuration = 0.1f;

    // Components
    private FirstPersonController _fpsController;
    private FirstPersonControllerExtension _fpsExtension;
    private StarterAssetsInputs _starterInputs;
    private Camera _playerCamera;
    private AudioSource _audioSource;

    // State
    private float _lastAttackTime = -999f;
    private bool _isAttacking = false;

    private void Awake()
    {
        _fpsController = GetComponent<FirstPersonController>();
        _fpsExtension = GetComponent<FirstPersonControllerExtension>();
        _starterInputs = GetComponent<StarterAssetsInputs>();
        _playerCamera = GetComponentInChildren<Camera>();
        _audioSource = GetComponent<AudioSource>();
        
        if (_audioSource == null)
            _audioSource = gameObject.AddComponent<AudioSource>();
        
        // Garante que a layer Enemy existe
        if (enemyLayer.value == 0)
        {
            enemyLayer = LayerMask.GetMask("Default");
        }
    }

    private void Update()
    {
        // Verifica input de ataque (Botão Esquerdo do Mouse)
        bool attackPressed = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        if (attackPressed && CanAttack())
        {
            Attack();
        }
    }

    private bool CanAttack()
    {
        return Time.time - _lastAttackTime >= attackCooldown && !_isAttacking;
    }

    private void Attack()
    {
        _lastAttackTime = Time.time;
        _isAttacking = true;

        // Som de ataque
        if (_audioSource != null && attackSound != null)
            _audioSource.PlayOneShot(attackSound);

        // Raycast/SphereCast para detectar inimigos
        Vector3 origin = _playerCamera.transform.position;
        Vector3 direction = _playerCamera.transform.forward;

        // SphereCast para hitbox mais generoso
        if (Physics.SphereCast(origin, hitSphereRadius, direction, out RaycastHit hit, attackRange, enemyLayer))
        {
            // Verifica se acertou um inimigo
            var enemy = hit.transform.GetComponent<Enemy>();
            if (enemy == null)
                enemy = hit.transform.GetComponentInParent<Enemy>();

            if (enemy != null)
            {
                // Calcula direção do hit (do jogador para o inimigo)
                Vector3 hitDirection = (enemy.transform.position - transform.position).normalized;
                hitDirection.y = 0;

                // Aplica dano
                enemy.TakeDamage(attackDamage, hitDirection);

                // Feedback visual/sonoro
                OnHitEnemy(hit.point, hit.normal);
            }
        }
        else
        {
            // Ataque no vazio - feedback visual apenas
            OnHitAir();
        }

        // Reset attacking state após frame
        StartCoroutine(ResetAttacking());
    }

    private System.Collections.IEnumerator ResetAttacking()
    {
        yield return new WaitForEndOfFrame();
        _isAttacking = false;
    }

    private void OnHitEnemy(Vector3 hitPoint, Vector3 hitNormal)
    {
        // Partículas
        if (hitEffect != null)
        {
            var effect = Instantiate(hitEffect, hitPoint, Quaternion.LookRotation(hitNormal));
            Destroy(effect.gameObject, 2f);
        }

        // Som de acerto
        if (_audioSource != null && hitEnemySound != null)
            _audioSource.PlayOneShot(hitEnemySound);

        // Camera shake simples
        StartCoroutine(CameraShake());
    }

    private void OnHitAir()
    {
        // Feedback visual opcional para ataque no vazio
        Debug.Log("💨 Ataque no vazio");
    }

    private System.Collections.IEnumerator CameraShake()
    {
        if (_playerCamera == null) yield break;

        Vector3 originalPos = _playerCamera.transform.localPosition;
        float elapsed = 0f;

        while (elapsed < cameraShakeDuration)
        {
            float intensity = cameraShakeIntensity * (1f - elapsed / cameraShakeDuration);
            _playerCamera.transform.localPosition = originalPos + Random.insideUnitSphere * intensity;
            elapsed += Time.deltaTime;
            yield return null;
        }

        _playerCamera.transform.localPosition = originalPos;
    }

    private void OnDrawGizmosSelected()
    {
        if (_playerCamera == null) return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(_playerCamera.transform.position + _playerCamera.transform.forward * attackRange, hitSphereRadius);
        
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(_playerCamera.transform.position, _playerCamera.transform.forward * attackRange);
    }
}