using UnityEngine;

/// <summary>
/// Controlador da porta da Sala de Exames via Animator
/// </summary>
public class DoorController : MonoBehaviour
{
    [Header("Referências")]
    [Tooltip("Animator da porta (deve estar no mesmo GameObject ou filho)")]
    public Animator doorAnimator;
    
    [Tooltip("Nome do parâmetro trigger no Animator")]
    public string openTrigger = "Open";
    
    [Tooltip("Nome do parâmetro bool para fechar")]
    public string isOpenParam = "IsOpen";

    [Header("Configuração")]
    [Tooltip("Tag do jogador")]
    public string playerTag = "Player";
    
    [Tooltip("Distância para abrir automaticamente (se usar AutoOpen)")]
    public float autoOpenDistance = 3.0f;

    // Estado
    private bool _isOpen = false;
    private Transform _playerTransform;

    private void Awake()
    {
        // Se não foi atribuído, tenta encontrar no mesmo GameObject
        if (doorAnimator == null)
            doorAnimator = GetComponent<Animator>();
        
        if (doorAnimator == null)
            doorAnimator = GetComponentInChildren<Animator>();
        
        // Encontra o jogador
        var player = GameObject.FindGameObjectWithTag(playerTag);
        if (player != null)
            _playerTransform = player.transform;
    }

    private void Update()
    {
        if (_playerTransform == null)
        {
            var player = GameObject.FindGameObjectWithTag(playerTag);
            if (player != null)
                _playerTransform = player.transform;
        }
    }

    /// <summary>
    /// Abre a porta (chamado por script externo, ex: GameManager)
    /// </summary>
    public void OpenDoor()
    {
        if (_isOpen || doorAnimator == null) return;
        
        _isOpen = true;
        doorAnimator.SetTrigger(openTrigger);
        if (!string.IsNullOrEmpty(isOpenParam))
            doorAnimator.SetBool(isOpenParam, true);
    }

    /// <summary>
    /// Fecha a porta
    /// </summary>
    public void CloseDoor()
    {
        if (!_isOpen || doorAnimator == null) return;
        
        _isOpen = false;
        if (!string.IsNullOrEmpty(isOpenParam))
            doorAnimator.SetBool(isOpenParam, false);
    }

    /// <summary>
    /// Alterna estado da porta
    /// </summary>
    public void ToggleDoor()
    {
        if (_isOpen)
            CloseDoor();
        else
            OpenDoor();
    }

    /// <summary>
    /// Verifica se a porta está aberta
    /// </summary>
    public bool IsOpen => _isOpen;

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, 3f);
    }
}