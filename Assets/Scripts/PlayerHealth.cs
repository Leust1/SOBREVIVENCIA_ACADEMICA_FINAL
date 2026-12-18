using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using StarterAssets;

/// <summary>
/// Sistema de vida do jogador
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    [Header("Configuração")]
    [Tooltip("Vida máxima do jogador")]
    public float maxHealth = 100f;
    
    [Tooltip("Tempo de invulnerabilidade após levar dano (segundos)")]
    public float invincibilityTime = 1f;
    
    [Tooltip("Knockback ao levar dano")]
    public float knockbackForce = 5f;

    [Header("UI")]
    [Tooltip("Slider da barra de vida")]
    public Slider healthBar;
    
    [Tooltip("Imagem que pisca ao levar dano (opcional)")]
    public Image damageFlashImage;
    
    [Tooltip("Cor do flash de dano")]
    public Color damageFlashColor = new Color(1f, 0f, 0f, 0.3f);
    
    [Tooltip("Duração do flash")]
    public float flashDuration = 0.2f;

    [Header("Eventos")]
    public UnityEvent<float> OnHealthChanged; // current health
    public UnityEvent OnDeath;
    public UnityEvent OnDamageTaken;

    // Components
    private FirstPersonControllerExtension _fpsExtension;
    private CharacterController _characterController;
    private AudioSource _audioSource;

    // State
    private float _currentHealth;
    private bool _isInvincible = false;
    private float _invincibilityTimer = 0f;

    // Singleton
    public static PlayerHealth Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        
        _fpsExtension = GetComponent<FirstPersonControllerExtension>();
        _characterController = GetComponent<CharacterController>();
        _audioSource = GetComponent<AudioSource>();
        
        // Adiciona a extensão se não existir
        if (_fpsExtension == null)
        {
            _fpsExtension = gameObject.AddComponent<FirstPersonControllerExtension>();
        }
    }

    private void Start()
    {
        _currentHealth = maxHealth;
        OnHealthChanged?.Invoke(_currentHealth);
        UpdateHealthBar();
    }

    private void Update()
    {
        if (_isInvincible)
        {
            _invincibilityTimer -= Time.deltaTime;
            if (_invincibilityTimer <= 0f)
            {
                _isInvincible = false;
            }
        }
    }

    /// <summary>
    /// Aplica dano ao jogador
    /// </summary>
    public void TakeDamage(float amount, Vector3 hitDirection = default)
    {
        if (_isInvincible || _currentHealth <= 0) return;

        _currentHealth = Mathf.Max(0, _currentHealth - amount);
        OnHealthChanged?.Invoke(_currentHealth);
        OnDamageTaken?.Invoke();
        UpdateHealthBar();

        // Invulnerabilidade temporária
        _isInvincible = true;
        _invincibilityTimer = invincibilityTime;

        // Knockback usando a extensão
        if (hitDirection != default && _fpsExtension != null)
        {
            Vector3 knockback = hitDirection.normalized * knockbackForce;
            knockback.y = 0;
            _fpsExtension.AddExternalVelocity(knockback);
        }

        // Flash visual
        StartCoroutine(DamageFlash());

        // Verifica morte
        if (_currentHealth <= 0)
        {
            Die();
        }
    }

    private System.Collections.IEnumerator DamageFlash()
    {
        if (damageFlashImage != null)
        {
            damageFlashImage.color = damageFlashColor;
            yield return new WaitForSeconds(flashDuration);
            damageFlashImage.color = new Color(0, 0, 0, 0);
        }
    }

    /// <summary>
    /// Cura o jogador
    /// </summary>
    public void Heal(float amount)
    {
        _currentHealth = Mathf.Min(maxHealth, _currentHealth + amount);
        OnHealthChanged?.Invoke(_currentHealth);
        UpdateHealthBar();
    }

    /// <summary>
    /// Define vida diretamente
    /// </summary>
    public void SetHealth(float health)
    {
        _currentHealth = Mathf.Clamp(health, 0, maxHealth);
        OnHealthChanged?.Invoke(_currentHealth);
        UpdateHealthBar();
        
        if (_currentHealth <= 0)
            Die();
    }

    private void UpdateHealthBar()
    {
        if (healthBar != null)
        {
            healthBar.maxValue = maxHealth;
            healthBar.value = _currentHealth;
        }
    }

    private void Die()
    {
        OnDeath?.Invoke();
        
        // Desabilita controles
        var fpsController = GetComponent<FirstPersonController>();
        if (fpsController != null)
            fpsController.enabled = false;
        
        if (_characterController != null)
            _characterController.enabled = false;

        // TODO: Mostrar tela de Game Over
        Debug.Log("💀 PLAYER MORREU!");
        
        // Recarrega cena após 3 segundos
        Invoke(nameof(ReloadScene), 3f);
    }

    private void ReloadScene()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    // Propriedades públicas
    public float CurrentHealth => _currentHealth;
    public float MaxHealth => maxHealth;
    public float HealthPercent => _currentHealth / maxHealth;
    public bool IsDead => _currentHealth <= 0;

    private void OnValidate()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        invincibilityTime = Mathf.Max(0f, invincibilityTime);
    }
}