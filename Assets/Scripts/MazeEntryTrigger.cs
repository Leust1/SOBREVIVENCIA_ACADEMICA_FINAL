using UnityEngine;

/// <summary>
/// Trigger que inicia o cronômetro de 2 minutos quando o jogador entra no labirinto
/// </summary>
public class MazeEntryTrigger : MonoBehaviour
{
    [Header("Configuração do Cronômetro")]
    [Tooltip("Tempo em segundos para o cronômetro (padrão: 120 = 2 minutos)")]
    public float tempoLimite = 120f;
    
    [Header("Referências")]
    [Tooltip("Script do cronômetro que será iniciado")]
    public MazeTimer mazeTimer;
    
    private bool jaAtivado = false;

    private void OnTriggerEnter(Collider other)
    {
        if (jaAtivado) return;
        
        if (other.CompareTag("Player"))
        {
            jaAtivado = true;
            
            if (mazeTimer != null)
            {
                mazeTimer.IniciarCronometro(tempoLimite);
            }
            else
            {
                // Tenta encontrar o MazeTimer na cena
                var timer = FindFirstObjectByType<MazeTimer>();
                if (timer != null)
                {
                    timer.IniciarCronometro(tempoLimite);
                }
                else
                {
                    Debug.LogError("MazeTimer não encontrado na cena!");
                }
            }
            
            // Desativa o trigger após ativação
            gameObject.SetActive(false);
        }
    }
    
    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0, 1, 0, 0.3f);
        var collider = GetComponent<BoxCollider>();
        if (collider != null)
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(collider.center, collider.size);
        }
    }
}