using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// Controla o Perseguidor na fase de perseguição de 60 segundos no Átrio e Corredor
/// </summary>
public class ChaserController : MonoBehaviour
{
    [Header("Configuração de Perseguição")]
    [Tooltip("Velocidade de perseguição (mais lento que SprintSpeed do jogador = 6.0)")]
    public float chaseSpeed = 2.8f;
    
    [Tooltip("Distância mínima para parar de perseguir (evita tremido)")]
    public float stopDistance = 1.5f;
    
    [Tooltip("Duração da perseguição em segundos")]
    public float chaseDuration = 60f;
    
    [Tooltip("Distância para detectar captura do jogador")]
    public float catchDistance = 1.1f;

    [Header("Gravidade")]
    [Tooltip("Gravidade aplicada ao perseguidor")]
    public float gravity = -15.0f;

    [Header("Zonas de Perseguição (Átrio + Corredor)")]
    [Tooltip("Centro do Átrio")]
    public Vector3 atriumCenter = new Vector3(0f, 0f, 0f);
    
    [Tooltip("Tamanho do Átrio (X, Z)")]
    public Vector2 atriumSize = new Vector2(24f, 16f);
    
    [Tooltip("Centro do Corredor")]
    public Vector3 corridorCenter = new Vector3(0f, 0f, 24f);
    
    [Tooltip("Tamanho do Corredor (X, Z)")]
    public Vector2 corridorSize = new Vector2(6f, 32f);

    [Header("Referências")]
    [Tooltip("Porta da Sala 1 (Labirinto) para desbloquear no fim")]
    public AutoDoor sala1Door;
    
    [Tooltip("Texto de objetivo na UI (opcional)")]
    public UnityEngine.UI.Text objectiveText;
    
    [Tooltip("Mensagem quando a perseguição termina")]
    public string successMessage = "Sobreviveste! Entra no Labirinto!";
    
    [Tooltip("Mensagem durante a perseguição")]
    public string chaseMessage = "Foge! O Perseguidor vem atrás de ti!";

    // Estado
    private Transform _playerTransform;
    private CharacterController _characterController;
    private CapsuleCollider _triggerCollider;
    private bool _isChasing = false;
    private bool _chaseEnded = false;
    private float _chaseTimer = 0f;
    private Coroutine _chaseCoroutine;
    private float _verticalVelocity = 0f;
    private const float _terminalVelocity = -53.0f;

    private void Awake()
    {
        // Reset das variáveis de estado do Perseguidor (importante para reiniciar o jogo)
        _isChasing = false;
        _chaseEnded = false;
        _chaseTimer = 0f;
        _chaseCoroutine = null;
        _verticalVelocity = 0f;
        _isChasing = false;
        _chaseEnded = false;
        _chaseTimer = 0f;
        _chaseCoroutine = null;
        _verticalVelocity = 0f;

        // Encontra o jogador
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
            _playerTransform = player.transform;

        // CharacterController para movimento sem atravessar paredes
        _characterController = GetComponent<CharacterController>();
        if (_characterController == null)
            _characterController = gameObject.AddComponent<CharacterController>();
        
        _characterController.height = 1.8f;
        _characterController.radius = 0.4f;
        _characterController.center = new Vector3(0f, 0.9f, 0f);
        _characterController.stepOffset = 0.3f;
        _characterController.slopeLimit = 45f;

        // Trigger collider para detectar toque no jogador (segundo colisor fino)
        _triggerCollider = GetComponent<CapsuleCollider>();
        if (_triggerCollider == null)
            _triggerCollider = gameObject.AddComponent<CapsuleCollider>();
        
        _triggerCollider.isTrigger = true;
        _triggerCollider.height = 1.8f;
        _triggerCollider.radius = 0.5f; // Raio ligeiramente maior para detecção
        _triggerCollider.center = new Vector3(0f, 0.9f, 0f);

        // Remove qualquer NavMeshAgent existente para evitar conflito
        var navMeshAgent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (navMeshAgent != null)
            Destroy(navMeshAgent);

        // Remove qualquer Rigidbody existente para evitar conflito
        var rigidbody = GetComponent<Rigidbody>();
        if (rigidbody != null)
            Destroy(rigidbody);

        // Tenta encontrar a porta da Sala 1 automaticamente
        if (sala1Door == null)
        {
            var doorPivot = GameObject.Find("Edificio_Universidade/Pivo_Porta_Sala1");
            if (doorPivot != null)
                sala1Door = doorPivot.GetComponent<AutoDoor>();
        }

        // Tenta encontrar texto de objetivo na UI
        if (objectiveText == null)
        {
            var canvas = GameObject.Find("StaminaCanvas");
            if (canvas != null)
            {
                var texts = canvas.GetComponentsInChildren<UnityEngine.UI.Text>(true);
                foreach (var t in texts)
                {
                    if (t.name.ToLower().Contains("objective") || t.name.ToLower().Contains("goal") || t.name.ToLower().Contains("missao"))
                    {
                        objectiveText = t;
                        break;
                    }
                }
            }
        }
    }

    private void Start()
    {
        // Garante que a porta da Sala 1 começa TRANCADA
        if (sala1Door != null)
        {
            sala1Door.ForceCloseAndLock();
            Debug.Log("[ChaserController] Porta da Sala 1 trancada no início");
        }

        // Atualiza UI inicial
        UpdateObjectiveText(chaseMessage);

        // Inicia a perseguição
        _chaseCoroutine = StartCoroutine(ChaseRoutine());
    }

    private IEnumerator ChaseRoutine()
    {
        _isChasing = true;
        _chaseTimer = chaseDuration;

        Debug.Log($"[ChaserController] PERSEGUIÇÃO INICIADA - {chaseDuration} segundos");

        while (_isChasing && _chaseTimer > 0f && !_chaseEnded)
        {
            yield return new WaitForSeconds(1f);
            
            if (!_chaseEnded)
            {
                _chaseTimer -= 1f;
                
                // Verifica se o jogador ainda está na zona de perseguição
                if (!IsPlayerInChaseZone())
                {
                    Debug.Log("[ChaserController] Jogador saiu da zona de perseguição - perseguição pausada");
                    // Não para o timer, apenas pausa o movimento
                }
            }
        }

        if (!_chaseEnded)
        {
            EndChase();
        }
    }

    private void Update()
    {
        if (!_isChasing || _chaseEnded || _playerTransform == null)
            return;

        // Só persegue se o jogador estiver na zona (Átrio ou Corredor)
        if (IsPlayerInChaseZone())
        {
            ChasePlayer();
            
            // Verificação extra de distância para capturar jogador (fallback)
            float distanceToPlayer = Vector3.Distance(transform.position, _playerTransform.position);
            if (distanceToPlayer < catchDistance)
            {
                OnCatchPlayer();
            }
        }
        // Jogador fora da zona - para mas não reseta timer (apenas não move)
    }

    private void LateUpdate()
    {
        // Garante que o Perseguidor nunca enterra no chão (topo do chão = Y=0.1f)
        if (_characterController != null && _characterController.isGrounded)
        {
            var pos = transform.position;
            if (pos.y < 0.1f)
            {
                pos.y = 0.1f;
                transform.position = pos;
            }
            // Também garante que verticalVelocity não acumule gravidade negativa
            if (_verticalVelocity < -2f)
                _verticalVelocity = -2f;
        }
    }


    private bool IsPlayerInChaseZone()
    {
        if (_playerTransform == null) return false;
        
        Vector3 playerPos = _playerTransform.position;
        
        // Verifica Átrio
        bool inAtrium = Mathf.Abs(playerPos.x - atriumCenter.x) <= atriumSize.x / 2f &&
                        Mathf.Abs(playerPos.z - atriumCenter.z) <= atriumSize.y / 2f;
        
        // Verifica Corredor
        bool inCorridor = Mathf.Abs(playerPos.x - corridorCenter.x) <= corridorSize.x / 2f &&
                          Mathf.Abs(playerPos.z - corridorCenter.z) <= corridorSize.y / 2f;
        
        return inAtrium || inCorridor;
    }

    private void ChasePlayer()
    {
        if (_characterController == null || _playerTransform == null) return;

        // Calcula direção para o jogador (apenas horizontal)
        Vector3 direction = (_playerTransform.position - transform.position);
        direction.y = 0f; // Ignora diferença de altura
        
        float distance = direction.magnitude;
        
        // Se já está muito perto, para de perseguir (evita tremido)
        if (distance < stopDistance)
            return;
        
        direction = direction.normalized;

        // Aplica gravidade
        if (_characterController.isGrounded)
        {
            if (_verticalVelocity < 0f)
                _verticalVelocity = -2f; // Pequeno valor negativo para manter grounded
        }
        else
        {
            // Aplica gravidade ao longo do tempo
            if (_verticalVelocity > _terminalVelocity)
                _verticalVelocity += gravity * Time.deltaTime;
        }

        // Move usando CharacterController (colide com paredes)
        Vector3 moveVector = direction * chaseSpeed * Time.deltaTime;
        moveVector.y = _verticalVelocity * Time.deltaTime;
        
        _characterController.Move(moveVector);

        // Rotaciona para olhar na direção do movimento (suavemente)
        if (direction != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 10f * Time.deltaTime);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!_isChasing || _chaseEnded) return;
        
        // Verifica se colidiu com o jogador (via trigger collider)
        if (other.CompareTag("Player") || other.GetComponent<StarterAssets.FirstPersonController>() != null)
        {
            OnCatchPlayer();
        }
    }

    private void OnCatchPlayer()
    {
        Debug.Log("[ChaserController] JOGADOR CAPTURADO! GAME OVER");
        
        _chaseEnded = true;
        _isChasing = false;
        
        if (_chaseCoroutine != null)
            StopCoroutine(_chaseCoroutine);

        // Chama GameManager para Game Over (centralizado no PlayerDied)
        if (GameManager.Instance != null)
        {
            GameManager.Instance.PlayerDied();
        }
        else
        {
            // Fallback: recarrega cena diretamente
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    private void EndChase()
    {
        _chaseEnded = true;
        _isChasing = false;

        if (_chaseCoroutine != null)
            StopCoroutine(_chaseCoroutine);

        // Para o perseguidor (apenas para de mover, mantém CharacterController ativo para colisão)
        _verticalVelocity = 0f;

        // DESBLOQUEIA a porta da Sala 1
        if (sala1Door != null)
        {
            sala1Door.Unlock();
            sala1Door.ForceOpen(); // Abre automaticamente
            Debug.Log("[ChaserController] Porta da Sala 1 DESBLOQUEADA e ABERTA!");
        }

        // Inicia o temporizador do labirinto quando a porta abre
        if (GameManager.Instance != null && GameManager.Instance.mazeTimerTrigger != null)
        {
            GameManager.Instance.mazeTimerTrigger.StartTimer();
            Debug.Log("[ChaserController] Temporizador do labirinto INICIADO!");
        }
        else
        {
            // Fallback: procura o MazeTimerTrigger na cena
            var mazeTimer = FindFirstObjectByType<MazeTimerTrigger>();
            if (mazeTimer != null)
            {
                mazeTimer.StartTimer();
                Debug.Log("[ChaserController] Temporizador do labirinto INICIADO (fallback)!");
            }
        }

        // Atualiza UI
        UpdateObjectiveText(successMessage);

        Debug.Log("[ChaserController] PERSEGUIÇÃO TERMINADA - Porta da Sala 1 aberta!");
    }

    private void UpdateObjectiveText(string message)
    {
        if (objectiveText != null)
        {
            objectiveText.text = message;
            objectiveText.gameObject.SetActive(true);
        }
        else
        {
            Debug.Log($"[ChaserController] Objetivo: {message}");
        }
    }

    private void OnDrawGizmosSelected()
    {
        // Desenha zona do Átrio
        Gizmos.color = new Color(1f, 0f, 0f, 0.2f);
        Gizmos.DrawCube(new Vector3(atriumCenter.x, 0.5f, atriumCenter.z), 
                       new Vector3(atriumSize.x, 1f, atriumSize.y));
        
        // Desenha zona do Corredor
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.2f);
        Gizmos.DrawCube(new Vector3(corridorCenter.x, 0.5f, corridorCenter.z), 
                       new Vector3(corridorSize.x, 1f, corridorSize.y));
        
        // Desenha raio de captura do jogador
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.9f, catchDistance);
        
        // Desenha CharacterController bounds
        Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
        Gizmos.DrawWireCube(transform.position + Vector3.up * 0.9f, new Vector3(0.8f, 1.8f, 0.8f));
    }
}