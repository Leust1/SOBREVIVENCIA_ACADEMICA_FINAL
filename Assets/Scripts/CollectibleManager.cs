using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Gerencia colecionáveis do labirinto e desbloqueia a porta final
/// </summary>
public class CollectibleManager : MonoBehaviour
{
    [Header("Configuração")]
    [Tooltip("Total de itens necessários para desbloquear")]
    public int totalItemsRequired = 3;

    [Header("Referências")]
    [Tooltip("Porta final a desbloquear (Exam Room)")]
    public DoorController finalDoor;

    [Tooltip("AutoDoor alternativa se não usar DoorController")]
    public AutoDoor finalAutoDoor;

    [Header("UI Feedback")]
    [Tooltip("Canvas/UI para mostrar progresso")]
    public UnityEvent<int, int> OnItemCollected; // current, total
    public UnityEvent OnAllCollected;

    // Singleton
    public static CollectibleManager Instance { get; private set; }

    // Estado
    private HashSet<int> _collectedIDs = new HashSet<int>();
    private int _totalCollected = 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        // Tenta encontrar a porta final automaticamente se não atribuída
        if (finalDoor == null && finalAutoDoor == null)
        {
            var examDoor = GameObject.Find("Pivo_Porta_Exames");
            if (examDoor != null)
            {
                finalDoor = examDoor.GetComponent<DoorController>();
                finalAutoDoor = examDoor.GetComponent<AutoDoor>();
            }
        }

        // Garante que a porta começa trancada
        LockFinalDoor();

        Debug.Log($"[CollectibleManager] Iniciado. Itens necessários: {totalItemsRequired}");
    }

    /// <summary>
    /// Chamado quando um item é coletado
    /// </summary>
    public void CollectItem(int id, string name)
    {
        if (_collectedIDs.Contains(id))
            return; // Já coletado

        _collectedIDs.Add(id);
        _totalCollected++;

        Debug.Log($"[CollectibleManager] Coletado: {name} (ID: {id}) - Progresso: {_totalCollected}/{totalItemsRequired}");

        // Callback UI
        OnItemCollected?.Invoke(_totalCollected, totalItemsRequired);

        // Verifica se completou
        if (_totalCollected >= totalItemsRequired)
        {
            UnlockFinalDoor();
            OnAllCollected?.Invoke();
        }
    }

    /// <summary>
    /// Tranca a porta final
    /// </summary>
    private void LockFinalDoor()
    {
        if (finalDoor != null)
        {
            finalDoor.CloseDoor();
            // O DoorController usa Animator, então a porta fica fechada
            Debug.Log("[CollectibleManager] Porta final trancada (DoorController)");
        }
        else if (finalAutoDoor != null)
        {
            finalAutoDoor.ForceCloseAndLock();
            Debug.Log("[CollectibleManager] Porta final trancada (AutoDoor ForceCloseAndLock)");
        }
        else
        {
            Debug.LogWarning("[CollectibleManager] Nenhuma porta final atribuída!");
        }
    }

    /// <summary>
    /// Desbloqueia a porta final
    /// </summary>
    private void UnlockFinalDoor()
    {
        if (finalDoor != null)
        {
            finalDoor.OpenDoor();
            Debug.Log("[CollectibleManager] Porta final DESBLOQUEADA! (DoorController)");
        }
        else if (finalAutoDoor != null)
        {
            finalAutoDoor.ForceOpen();
            Debug.Log("[CollectibleManager] Porta final DESBLOQUEADA! (AutoDoor ForceOpen)");
        }

        // Efeito visual/sonoro de desbloqueio
        TriggerUnlockEffects();
    }

    private void TriggerUnlockEffects()
    {
        // Pode adicionar partículas, som, UI, etc.
        Debug.Log("🔓 PORTAS DESABLOQUEADA! Todos os itens coletados!");
    }

    /// <summary>
    /// Verifica se um item já foi coletado
    /// </summary>
    public bool IsCollected(int id) => _collectedIDs.Contains(id);

    /// <summary>
    /// Progresso atual
    /// </summary>
    public int CollectedCount => _totalCollected;
    public int RequiredCount => totalItemsRequired;
    public float Progress => (float)_totalCollected / totalItemsRequired;

    private void OnDrawGizmosSelected()
    {
        if (finalDoor != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position, finalDoor.transform.position);
        }
        if (finalAutoDoor != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position, finalAutoDoor.transform.position);
        }
    }
}
