using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

/// <summary>
/// Inimigo básico que persegue o jogador e pode ser atingido
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Collider))]
public class Enemy : MonoBehaviour
{
    [Header("Stats")]
    [Tooltip("Vida máxima do inimigo")]
    public float maxHealth = 100f;
    
    [Tooltip("Dano que o inimigo causa ao jogador")]
    public float damage = 20f;
    
    [Tooltip("Intervalo entre ataques (segundos)")]
    public float attackCooldown = 1.5f;

    [Header("Movimento")]
    [Tooltip("Velocidade de perseguição")]
    public float chaseSpeed = 3.5f;
    
    [Tooltip("Distância para começar a perseguir")]
    public float detectionRange = 15f;
    
    [Tooltip("Distância para atacar")]
    public float attackRange = 2f;
    
    [Tooltip("Distância para desistir de perseguir")]
    public float giveUpRange = 25f;

    [Header("Visual")]
    [Tooltip("Material quando leva dano (flash vermelho)")]
    public Material hitMaterial;
    
    [Tooltip("Duração do flash de dano")]
    public float hitFlashDuration = 0.1f;
    
    [Tooltip("Partículas de morte")]
    public ParticleSystem deathEffect;
    
    [Tooltip("Som de morte")]
    public AudioClip deathSound;
    
    [Tooltip("Som de ataque")]
    public AudioClip attackSound;
    
    [Tooltip("Som de levar dano")]
    public AudioClip hitSound;

    [Header("Eventos")]
    public UnityEvent OnDeath;
    public UnityEvent<float> OnHealthChanged;

    // Components
    private NavMeshAgent _agent;
    private Renderer _renderer;
    private Material _originalMaterial;
    private Collider _collider;
    private AudioSource _audioSource;

    // State
    private float _currentHealth;
    private Transform _playerTransform;
    private float _lastAttackTime;
    private bool _isDead = false;
    private bool _isChasing = false;
    private EnemyState _currentState = EnemyState.Idle;

    private enum EnemyState
    {
        Idle,
        Chasing,
        Attacking,
        Dead
    }

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _renderer = GetComponentInChildren<Renderer>();
        _collider = GetComponent<Collider>();
        _audioSource = GetComponent<AudioSource>();
        
        if (_renderer != null)
            _originalMaterial = _renderer.material;
        
        _agent.speed = chaseSpeed;
        _agent.stoppingDistance = attackRange * 0.8f;
        _agent.autoBraking = true;
    }

    private void Start()
    {
        _currentHealth = maxHealth;
        OnHealthChanged?.Invoke(_currentHealth);
        
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
            _playerTransform = player.transform;
    }

    private void Update()
    {
        if (_isDead || _playerTransform == null) return;
        
        if (_playerTransform == null)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) _playerTransform = player.transform;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, _playerTransform.position);

        switch (_currentState)
        {
            case EnemyState.Idle:
                if (distanceToPlayer <= detectionRange)
                {
                    _currentState = EnemyState.Chasing;
                    _isChasing = true;
                }
                break;

            case EnemyState.Chasing:
                if (distanceToPlayer > giveUpRange)
                {
                    _currentState = EnemyState.Idle;
                    _isChasing = false;
                    _agent.ResetPath();
                }
                else if (distanceToPlayer <= attackRange)
                {
                    _currentState = EnemyState.Attacking;
                    _agent.ResetPath();
                }
                else
                {
                    _agent.SetDestination(_playerTransform.position);
                }
                break;

            case EnemyState.Attacking:
                if (distanceToPlayer > attackRange * 1.2f)
                {
                    _currentState = EnemyState.Chasing;
                }
                else
                {
                    Vector3 lookPos = _playerTransform.position;
                    lookPos.y = transform.position.y;
                    transform.LookAt(lookPos);
                    TryAttack();
                }
                break;
        }
    }

    private void TryAttack()
    {
        if (Time.time - _lastAttackTime >= attackCooldown)
        {
            _lastAttackTime = Time.time;
            Attack();
        }
    }

    private void Attack()
    {
        if (_audioSource != null && attackSound != null)
            _audioSource.PlayOneShot(attackSound);

        Vector3 direction = (_playerTransform.position - transform.position).normalized;
        direction.y = 0;
        
        if (Physics.Raycast(transform.position + Vector3.up, direction, out RaycastHit hit, attackRange + 0.5f))
        {
            if (hit.transform.CompareTag("Player"))
            {
                var playerHealth = hit.transform.GetComponent<PlayerHealth>();
                if (playerHealth != null)
                {
                    playerHealth.TakeDamage(damage);
                }
                else
                {
                    var ph = hit.transform.GetComponentInParent<PlayerHealth>();
                    ph?.TakeDamage(damage);
                }
            }
        }
    }

    public void TakeDamage(float amount, Vector3 hitDirection = default)
    {
        if (_isDead) return;

        _currentHealth = Mathf.Max(0, _currentHealth - amount);
        OnHealthChanged?.Invoke(_currentHealth);

        StartCoroutine(HitFlash());

        if (_audioSource != null && hitSound != null)
            _audioSource.PlayOneShot(hitSound);

        if (hitDirection != default && _agent != null)
        {
            _agent.velocity = hitDirection * 3f;
        }

        if (_currentHealth <= 0)
        {
            Die();
        }
        else if (!_isChasing)
        {
            _currentState = EnemyState.Chasing;
            _isChasing = true;
        }
    }

    private System.Collections.IEnumerator HitFlash()
    {
        if (_renderer != null && hitMaterial != null)
        {
            _renderer.material = hitMaterial;
            yield return new WaitForSeconds(hitFlashDuration);
            if (!_isDead && _renderer != null)
                _renderer.material = _originalMaterial;
        }
    }

    private void Die()
    {
        _isDead = true;
        _currentState = EnemyState.Dead;
        _isChasing = false;

        if (_agent != null)
            _agent.enabled = false;
        
        if (_collider != null)
            _collider.enabled = false;

        if (deathEffect != null)
            Instantiate(deathEffect, transform.position, Quaternion.identity);

        if (_audioSource != null && deathSound != null)
            AudioSource.PlayClipAtPoint(deathSound, transform.position);

        OnDeath?.Invoke();

        if (_renderer != null)
            _renderer.enabled = false;

        Destroy(gameObject, 3f);
    }

    public void KillInstantly()
    {
        TakeDamage(maxHealth * 10);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        
        Gizmos.color = Color.gray;
        Gizmos.DrawWireSphere(transform.position, giveUpRange);
    }
}