using UnityEngine;

/// <summary>
/// Porta automática que abre quando o jogador se aproxima
/// SEMPRE abre para o lado OPPOSTO ao jogador
/// </summary>
public class AutoDoor : MonoBehaviour
{
    [Header("Configuração de Abertura")]
    [Tooltip("Distância máxima para detetar o jogador")]
    public float detectionRadius = 3.0f;
    
    [Tooltip("Velocidade de rotação da porta (graus por segundo)")]
    public float rotationSpeed = 180f;
    
    [Tooltip("Ângulo de abertura (graus)")]
    public float openAngle = 90f;
    
    [Tooltip("Inverter direção de abertura (fallback se lógica de dot product falhar)")]
    public bool invertOpenDirection = false;
    
    [Tooltip("Tag do jogador")]
    public string playerTag = "Player";

    // Estado
    private Quaternion _closedRotation;
    private Quaternion _openRotation;
    private bool _isOpening = false;
    private bool _isClosing = false;
    private Transform _playerTransform;
    
    // Controle externo (para CollectibleManager)
    private bool _externallyLocked = false;
    private bool _forceOpen = false;

    private void Awake()
    {
        // Guarda rotação fechada (0°)
        _closedRotation = transform.localRotation;
        
        // Inicialmente assume abertura padrão (+90°)
        _openRotation = transform.localRotation * Quaternion.Euler(0f, openAngle, 0f);
        
        // Encontra o jogador
        var player = GameObject.FindGameObjectWithTag(playerTag);
        if (player != null)
            _playerTransform = player.transform;
    }

    private void Update()
    {
        // Interpola rotação SEMPRE (mesmo quando trancado/forçado)
        if (_isOpening)
        {
            transform.localRotation = Quaternion.RotateTowards(transform.localRotation, _openRotation, rotationSpeed * Time.deltaTime);
            if (transform.localRotation == _openRotation)
                _isOpening = false;
        }
        else if (_isClosing)
        {
            transform.localRotation = Quaternion.RotateTowards(transform.localRotation, _closedRotation, rotationSpeed * Time.deltaTime);
            if (transform.localRotation == _closedRotation)
                _isClosing = false;
        }

        // Se forçado a abrir externamente, mantém aberta
        if (_forceOpen)
        {
            if (!_isOpening && transform.localRotation != _openRotation)
            {
                _isOpening = true;
                _isClosing = false;
            }
            return;
        }

        // Se trancada externamente, mantém fechada
        if (_externallyLocked)
        {
            if (!_isClosing && transform.localRotation != _closedRotation)
            {
                _isClosing = true;
                _isOpening = false;
            }
            return;
        }

        if (_playerTransform == null)
        {
            // Tenta encontrar o jogador novamente
            var player = GameObject.FindGameObjectWithTag(playerTag);
            if (player != null)
                _playerTransform = player.transform;
        }

        if (_playerTransform == null) return;

        // Verifica distância do jogador ao centro da porta
        float distance = Vector3.Distance(_playerTransform.position, transform.position);

        bool playerInRange = distance <= detectionRadius;

        if (playerInRange && !_isOpening && transform.localRotation == _closedRotation)
        {
            // Jogador entrou no raio - abre a porta
            OpenDoor();
        }
        else if (!playerInRange && !_isClosing && transform.localRotation == _openRotation)
        {
            // Jogador saiu do raio - fecha a porta
            CloseDoor();
        }
    }

    private void OpenDoor()
    {
        // SEMPRE abre para o lado OPPOSTO ao jogador
        // Calcula direção do jogador relativo à porta (apenas no plano XZ)
        Vector3 toPlayer = (_playerTransform.position - transform.position);
        toPlayer.y = 0f; // Ignora diferença de altura
        toPlayer.Normalize();
        Vector3 doorForward = transform.forward;
        doorForward.y = 0f; // Ignora inclinação da porta
        doorForward.Normalize();
        
        // Dot product no plano XZ: >0 = jogador na frente da porta, <0 = jogador atrás da porta
        float dot = Vector3.Dot(toPlayer, doorForward);
        
        // SEMPRE abre para o lado OPPOSTO ao jogador:
        // - Se jogador está na frente (dot > 0), porta abre para TRÁS (-90°)
        // - Se jogador está atrás (dot < 0), porta abre para FRENTE (+90°)
        float angle = (dot > 0) ? -openAngle : openAngle;
        
        // Aplica invertOpenDirection como override (fallback)
        if (invertOpenDirection)
            angle = -angle;
        
        _openRotation = transform.localRotation * Quaternion.Euler(0f, angle, 0f);
        
        _isOpening = true;
        _isClosing = false;
    }

    private void CloseDoor()
    {
        _isClosing = true;
        _isOpening = false;
    }

    /// <summary>
    /// Força a porta a abrir e permanecer aberta (chamado pelo CollectibleManager)
    /// </summary>
    public void ForceOpen()
    {
        _forceOpen = true;
        _externallyLocked = false;
        
        // Recalcula rotação de abertura para direção padrão (+90°)
        _openRotation = transform.localRotation * Quaternion.Euler(0f, openAngle, 0f);
        _isOpening = true;
        _isClosing = false;
    }

    /// <summary>
    /// Força a porta a fechar e permanecer fechada/trancada
    /// </summary>
    public void ForceCloseAndLock()
    {
        _externallyLocked = true;
        _forceOpen = false;
        _isClosing = true;
        _isOpening = false;
    }

    /// <summary>
    /// Desbloqueia a porta para funcionar normalmente (detecção de jogador)
    /// </summary>
    public void Unlock()
    {
        _externallyLocked = false;
        _forceOpen = false;
    }

    /// <summary>
    /// Verifica se a porta está aberta
    /// </summary>
    public bool IsOpen => transform.localRotation == _openRotation;

    /// <summary>
    /// Verifica se a porta está fechada
    /// </summary>
    public bool IsClosed => transform.localRotation == _closedRotation;

    private void OnDrawGizmosSelected()
    {
        // Desenha raio de deteção
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
        
        // Desenha forward da porta
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(transform.position, transform.forward * 2f);
        
        // Desenha direção de abertura
        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position, transform.rotation * Quaternion.Euler(0f, openAngle, 0f) * Vector3.forward * 2f);
    }
}