using UnityEngine;
using UnityEngine.AI;
using StarterAssets;

/// <summary>
/// Collectible item that the player must find in the labyrinth
/// </summary>
public class CollectibleItem : MonoBehaviour
{
    [Header("Configuração")]
    [Tooltip("ID único deste colecionável (0, 1, 2)")]
    public int collectibleID = 0;

    [Tooltip("Nome exibido na UI")]
    public string displayName = "Item";

    [Tooltip("Efeito de partículas ao coletar")]
    public ParticleSystem collectEffect;

    [Tooltip("Som ao coletar")]
    public AudioClip collectSound;

    [Header("Visual")]
    [Tooltip("Rotação automática")]
    public bool rotate = true;
    public float rotationSpeed = 90f;

    [Tooltip("Flutuação vertical")]
    public bool floatAnimation = true;
    public float floatAmplitude = 0.3f;
    public float floatSpeed = 2f;

    private Vector3 _startPosition;
    private bool _collected = false;
    private Transform _originalParent = null;

    private void Start()
    {
        _startPosition = transform.position;

        // REMOVE COMPONENTES DE MOVIMENTO INDDESEJADOS (corrige colecionáveis que andam)
        RemoveUnwantedMovementComponents();

        // Garante que tem collider trigger
        var collider = GetComponent<Collider>();
        if (collider != null)
            collider.isTrigger = true;
        else
        {
            var bc = gameObject.AddComponent<BoxCollider>();
            bc.isTrigger = true;
        }

        // FORÇA ANIMAÇÕES ATIVAS (corrige colecionáveis parados)
        rotate = true;
        floatAnimation = true;
        if (rotationSpeed <= 0f) rotationSpeed = 90f;
        if (floatAmplitude <= 0f) floatAmplitude = 0.3f;
        if (floatSpeed <= 0f) floatSpeed = 2f;

        // Tag para detecção - só atribui se a tag "Collectible" existir no projeto
        if (string.IsNullOrEmpty(gameObject.tag) || gameObject.tag == "Untagged")
        {
            try
            {
                gameObject.tag = "Collectible";
            }
            catch (UnityException)
            {
                // Tag "Collectible" não existe no projeto - usa "Untagged" e compara por componente
                Debug.LogWarning("[CollectibleItem] Tag 'Collectible' não existe no projeto. Adicione em Project Settings > Tags and Layers.");
            }
        }
    }

    /// <summary>
    /// Remove componentes de movimento que podem estar anexados incorretamente aos colecionáveis
    /// </summary>
    private void RemoveUnwantedMovementComponents()
    {
        // Remove NavMeshAgent (faz o objeto andar pelo NavMesh)
        var navAgent = GetComponent<NavMeshAgent>();
        if (navAgent != null)
        {
            Debug.LogWarning($"[CollectibleItem] Removendo NavMeshAgent indesejado do colecionável '{gameObject.name}'");
            Destroy(navAgent);
        }

        // Remove Enemy script (faz perseguir o jogador)
        var enemy = GetComponent<Enemy>();
        if (enemy != null)
        {
            Debug.LogWarning($"[CollectibleItem] Removendo Enemy script indesejado do colecionável '{gameObject.name}'");
            Destroy(enemy);
        }

        // Remove ChaserController (faz perseguir o jogador no átrio)
        var chaser = GetComponent<ChaserController>();
        if (chaser != null)
        {
            Debug.LogWarning($"[CollectibleItem] Removendo ChaserController indesejado do colecionável '{gameObject.name}'");
            Destroy(chaser);
        }

        // Remove CharacterController (movimento com colisão)
        var charController = GetComponent<CharacterController>();
        if (charController != null)
        {
            Debug.LogWarning($"[CollectibleItem] Removendo CharacterController indesejado do colecionável '{gameObject.name}'");
            Destroy(charController);
        }

        // Remove Rigidbody (física pode fazer cair/rolar)
        var rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            Debug.LogWarning($"[CollectibleItem] Removendo Rigidbody indesejado do colecionável '{gameObject.name}'");
            Destroy(rb);
        }

        // NOVO: Remove Animator (pode ter animações de movimento)
        var animator = GetComponent<Animator>();
        if (animator != null)
        {
            Debug.LogWarning($"[CollectibleItem] Removendo Animator indesejado do colecionável '{gameObject.name}'");
            Destroy(animator);
        }

        // NOVO: Remove Animation (legacy animation component)
        var legacyAnim = GetComponent<Animation>();
        if (legacyAnim != null)
        {
            Debug.LogWarning($"[CollectibleItem] Removendo Animation (legacy) indesejado do colecionável '{gameObject.name}'");
            Destroy(legacyAnim);
        }

        // NOVO: Remove qualquer script que contenha "Move", "Chase", "Follow", "Patrol", "Wander", "AI" no nome
        var allScripts = GetComponents<MonoBehaviour>();
        foreach (var script in allScripts)
        {
            if (script == null) continue;
            string scriptName = script.GetType().Name.ToLower();
            if (scriptName.Contains("move") || scriptName.Contains("chase") || 
                scriptName.Contains("follow") || scriptName.Contains("patrol") ||
                scriptName.Contains("wander") || scriptName.Contains("ai") ||
                scriptName.Contains("nav") || scriptName.Contains("agent"))
            {
                // Não remove este script (CollectibleItem) nem scripts de UI
                if (script is CollectibleItem) continue;
                
                Debug.LogWarning($"[CollectibleItem] Removendo script de movimento suspeito '{script.GetType().Name}' do colecionável '{gameObject.name}'");
                Destroy(script);
            }
        }

        // NOVO: Se o pai tem movimento, desanexa o colecionável para evitar que seja arrastado
        if (transform.parent != null)
        {
            var parentMover = transform.parent.GetComponentInParent<NavMeshAgent>();
            var parentEnemy = transform.parent.GetComponentInParent<Enemy>();
            var parentChaser = transform.parent.GetComponentInParent<ChaserController>();
            var parentAnim = transform.parent.GetComponentInParent<Animator>();
            var parentCC = transform.parent.GetComponentInParent<CharacterController>();
            var parentRB = transform.parent.GetComponentInParent<Rigidbody>();

            bool parentHasMovement = parentMover != null || parentEnemy != null || parentChaser != null || 
                                    parentAnim != null || parentCC != null || parentRB != null;

            if (parentHasMovement)
            {
                _originalParent = transform.parent;
                
                // Guarda a posição mundial atual antes de desanexar
                Vector3 worldPos = transform.position;
                Quaternion worldRot = transform.rotation;
                
                // Desanexa do pai
                transform.SetParent(null, true);
                
                // Restaura posição/rotação mundial
                transform.SetPositionAndRotation(worldPos, worldRot);
                
                Debug.LogWarning($"[CollectibleItem] Colecionável '{gameObject.name}' desanexado de pai com componentes de movimento para evitar que ande junto.");
            }
        }
    }

    private void Update()
    {
        if (_collected) return;

        // Rotação
        if (rotate)
            transform.Rotate(0f, rotationSpeed * Time.deltaTime, 0f, Space.World);

        // Flutuação
        if (floatAnimation)
        {
            float y = _startPosition.y + Mathf.Sin(Time.time * floatSpeed) * floatAmplitude;
            transform.position = new Vector3(transform.position.x, y, transform.position.z);
        }
    }

    private void LateUpdate()
    {
        if (_collected) return;

        // SEGURANÇA: Se algo moveu o colecionável horizontalmente (X/Z), força volta à posição original
        // Mantém apenas a flutuação vertical (Y) que é controlada por este script
        Vector3 currentPos = transform.position;
        float expectedY = _startPosition.y;
        if (floatAnimation)
        {
            expectedY += Mathf.Sin(Time.time * floatSpeed) * floatAmplitude;
        }

        // Se a posição X ou Z mudou significativamente (mais que 0.01), corrige
        if (Mathf.Abs(currentPos.x - _startPosition.x) > 0.01f || 
            Mathf.Abs(currentPos.z - _startPosition.z) > 0.01f)
        {
            transform.position = new Vector3(_startPosition.x, expectedY, _startPosition.z);
            Debug.LogWarning($"[CollectibleItem] Posição X/Z corrigida para '{gameObject.name}' - algo tentou movê-lo horizontalmente!");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_collected) return;

        // Verifica se é o jogador - por tag OU por componente FirstPersonController (Starter Assets)
        bool isPlayer = other.CompareTag("Player") 
            || other.GetComponent<FirstPersonController>() != null 
            || other.GetComponentInParent<FirstPersonController>() != null
            || other.GetComponent<StarterAssetsInputs>() != null
            || other.GetComponentInParent<StarterAssetsInputs>() != null;

        if (isPlayer)
        {
            Collect(other.gameObject);
        }
    }

    private void Collect(GameObject player)
    {
        _collected = true;

        // Notifica o CollectibleManager (para porta)
        CollectibleManager.Instance?.CollectItem(collectibleID, displayName);

        // Notifica o GameManager (para contador de livros/UI)
        GameManager.Instance?.RegisterBookCollected();

        // Efeitos
        if (collectEffect != null)
            Instantiate(collectEffect, transform.position, Quaternion.identity);

        if (collectSound != null)
            AudioSource.PlayClipAtPoint(collectSound, transform.position);

        // Desativa visual
        var renderers = GetComponentsInChildren<Renderer>();
        foreach (var r in renderers) r.enabled = false;

        var colliders = GetComponentsInChildren<Collider>();
        foreach (var c in colliders) c.enabled = false;

        // Destrói após um tempo
        Destroy(gameObject, 1f);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, 1f);
        #if UNITY_EDITOR
        UnityEditor.Handles.Label(transform.position + Vector3.up * 1.5f, $"Collectible {collectibleID}: {displayName}");
        #endif
    }
}
