using UnityEngine;
using UnityEngine.UI;
using StarterAssets;

/// <summary>
/// Sistema de estamina para o jogador First Person
/// </summary>
[RequireComponent(typeof(FirstPersonController))]
[RequireComponent(typeof(StarterAssetsInputs))]
public class PlayerStamina : MonoBehaviour
{
    [Header("Configurações de Estamina")]
    [Tooltip("Estamina máxima do jogador")]
    public float maxStamina = 100f;
    
    [Tooltip("Estamina mínima necessária para poder correr novamente")]
    public float minStaminaToSprint = 20f;
    
    [Tooltip("Taxa de gasto de estamina por segundo ao correr")]
    public float staminaDrainRate = 25f;
    
    [Tooltip("Taxa de regeneração de estamina por segundo quando não corre")]
    public float staminaRegenRate = 15f;
    
    [Tooltip("Delay antes de começar a regenerar após parar de correr")]
    public float regenDelay = 0.5f;

    [Header("Referências UI")]
    [Tooltip("Slider da barra de estamina (opcional)")]
    public Slider staminaBar;

    // Referências aos componentes
    private FirstPersonController _fpsController;
    private StarterAssetsInputs _starterInputs;
    
    // Estado da estamina
    private float _currentStamina;
    private bool _isSprinting;
    private bool _sprintBlocked;
    private float _timeSinceLastSprint;
    private bool _wasSprintingLastFrame;
    
    // Sprint speed original
    private float _originalSprintSpeed;

    // Propriedades públicas para UI
    public float CurrentStamina => _currentStamina;
    public float MaxStamina => maxStamina;
    public float StaminaPercent => _currentStamina / maxStamina;
    public bool IsSprintBlocked => _sprintBlocked;

    private void Awake()
    {
        _fpsController = GetComponent<FirstPersonController>();
        _starterInputs = GetComponent<StarterAssetsInputs>();
        
        if (_fpsController == null)
            Debug.LogError("[PlayerStamina] FirstPersonController não encontrado!", this);
            
        if (_starterInputs == null)
            Debug.LogError("[PlayerStamina] StarterAssetsInputs não encontrado!", this);

        // Guarda o sprint speed original
        _originalSprintSpeed = _fpsController.SprintSpeed;
        
        _currentStamina = maxStamina;
        UpdateStaminaBar();
    }

    private void Update()
    {
        if (_fpsController == null || _starterInputs == null) return;

        // Verifica se o jogador está a tentar correr
        bool wantsToSprint = _starterInputs.sprint;
        bool isMoving = _starterInputs.move.magnitude > 0.1f;
        bool canSprint = wantsToSprint && isMoving && !_sprintBlocked && _currentStamina > 0;

        _isSprinting = canSprint;

        // Controla sprint via SprintSpeed: MoveSpeed = desativado, original = ativado
        if (_sprintBlocked || _currentStamina <= 0)
        {
            _fpsController.SprintSpeed = _fpsController.MoveSpeed; // Sprint vira velocidade normal
        }
        else
        {
            _fpsController.SprintSpeed = _originalSprintSpeed;
        }

        if (_isSprinting)
        {
            // Gasta estamina
            _currentStamina = Mathf.Max(0, _currentStamina - staminaDrainRate * Time.deltaTime);
            _timeSinceLastSprint = 0f;
            
            // Bloqueia sprint se estamina chegar a 0
            if (_currentStamina <= 0)
            {
                _sprintBlocked = true;
            }
        }
        else
        {
            // Regenera estamina após delay
            _timeSinceLastSprint += Time.deltaTime;
            
            if (_timeSinceLastSprint >= regenDelay)
            {
                _currentStamina = Mathf.Min(maxStamina, _currentStamina + staminaRegenRate * Time.deltaTime);
                
                // Desbloqueia sprint quando recuperar estamina mínima
                if (_sprintBlocked && _currentStamina >= minStaminaToSprint)
                {
                    _sprintBlocked = false;
                }
            }
        }

        // Atualiza UI
        UpdateStaminaBar();
        
        _wasSprintingLastFrame = _isSprinting;
    }

    private void UpdateStaminaBar()
    {
        if (staminaBar != null)
        {
            staminaBar.maxValue = maxStamina;
            staminaBar.value = _currentStamina;
            
            // Opcional: muda cor baseada no estado
            var fillImage = staminaBar.fillRect?.GetComponent<Image>();
            if (fillImage != null)
            {
                if (_sprintBlocked)
                    fillImage.color = Color.red;
                else if (_isSprinting)
                    fillImage.color = Color.yellow;
                else
                    fillImage.color = Color.green;
            }
        }
    }

    /// <summary>
    /// Método público para forçar atualização da barra (útil se a barra for atribuída depois)
    /// </summary>
    public void RefreshStaminaBar()
    {
        UpdateStaminaBar();
    }

    /// <summary>
    /// Adiciona estamina (para power-ups, etc.)
    /// </summary>
    public void AddStamina(float amount)
    {
        _currentStamina = Mathf.Min(maxStamina, _currentStamina + amount);
        if (_sprintBlocked && _currentStamina >= minStaminaToSprint)
        {
            _sprintBlocked = false;
        }
        UpdateStaminaBar();
    }

    /// <summary>
    /// Reseta estamina para máximo
    /// </summary>
    public void ResetStamina()
    {
        _currentStamina = maxStamina;
        _sprintBlocked = false;
        _timeSinceLastSprint = 0f;
        UpdateStaminaBar();
    }

    private void OnValidate()
    {
        // Garante valores mínimos válidos
        maxStamina = Mathf.Max(1f, maxStamina);
        minStaminaToSprint = Mathf.Clamp(minStaminaToSprint, 0f, maxStamina);
        staminaDrainRate = Mathf.Max(0f, staminaDrainRate);
        staminaRegenRate = Mathf.Max(0f, staminaRegenRate);
        regenDelay = Mathf.Max(0f, regenDelay);
    }
}