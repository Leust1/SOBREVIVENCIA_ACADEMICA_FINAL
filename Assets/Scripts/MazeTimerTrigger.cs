using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

/// <summary>
/// Gatilho que inicia o temporizador de 2 minutos ao entrar no labirinto
/// </summary>
public class MazeTimerTrigger : MonoBehaviour
{
    [Header("Configuração")]
    [Tooltip("Duração do temporizador em segundos (padrão: 180s = 3 minutos)")]
    public float timerDuration = 180f;

    [Header("Referências UI")]
    [Tooltip("Texto MeshProUGUI para mostrar o tempo (ex: Tempo Labirinto: 02:00)")]
    public TextMeshProUGUI timerText;

    [Header("Configuração do Gatilho")]
    [Tooltip("Tag do jogador (padrão: Player)")]
    public string playerTag = "Player";

    // Estado
    private float _currentTime;
    private bool _timerActive = false;
    private Coroutine _timerCoroutine;

    private void Awake()
    {
        // Garante que o collider é trigger
        var collider = GetComponent<Collider>();
        if (collider != null)
        {
            collider.isTrigger = true;
        }
        else
        {
            var bc = gameObject.AddComponent<BoxCollider>();
            bc.isTrigger = true;
        }

        // Desativa MeshRenderer se existir (gatilho invisível)
        var meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer != null)
        {
            meshRenderer.enabled = false;
        }

        // Auto-encontra o timerText se não atribuído
        if (timerText == null)
        {
            var canvas = GameObject.Find("StaminaCanvas");
            if (canvas != null)
            {
                var timerTextObj = canvas.transform.Find("Timer_Text");
                if (timerTextObj != null)
                {
                    timerText = timerTextObj.GetComponent<TMPro.TextMeshProUGUI>();
                }
            }
        }

        // Esconde o texto inicialmente
        if (timerText != null)
        {
            timerText.gameObject.SetActive(false);
            // Atualiza display inicial para mostrar 03:00 (timerDuration = 180s = 3 min)
            UpdateTimerDisplay();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Não inicia o timer aqui - o timer só deve iniciar quando a porta abrir
        // Este trigger serve apenas para detectar se o jogador está na área do labirinto
    }

    private bool IsPlayer(Collider other)
    {
        return other.CompareTag(playerTag) 
            || other.GetComponent<StarterAssets.FirstPersonController>() != null
            || other.GetComponentInParent<StarterAssets.FirstPersonController>() != null
            || other.GetComponent<StarterAssets.StarterAssetsInputs>() != null
            || other.GetComponentInParent<StarterAssets.StarterAssetsInputs>() != null;
    }

    public void StartTimer()
    {
        _timerActive = true;
        _currentTime = timerDuration;
        
        // Mostra o texto do timer
        if (timerText != null)
        {
            timerText.gameObject.SetActive(true);
            UpdateTimerDisplay();
        }

        // Inicia a coroutine
        _timerCoroutine = StartCoroutine(TimerCoroutine());
        
        Debug.Log($"[MazeTimerTrigger] Temporizador de {timerDuration}s iniciado!");
    }

    private System.Collections.IEnumerator TimerCoroutine()
    {
        while (_timerActive && _currentTime > 0)
        {
            yield return new WaitForSeconds(1f);
            
            if (!_timerActive) break;
            
            _currentTime--;
            UpdateTimerDisplay();

            // Verifica se o tempo acabou
            if (_currentTime <= 0)
            {
                TimeUp();
                break;
            }
        }
    }

    private void UpdateTimerDisplay()
    {
        if (timerText != null)
        {
            int minutes = Mathf.FloorToInt(_currentTime / 60);
            int seconds = Mathf.FloorToInt(_currentTime % 60);
            timerText.text = string.Format("Tempo Labirinto: {0:00}:{1:00}", minutes, seconds);
        }
    }

    private void TimeUp()
    {
        _timerActive = false;
        
        if (timerText != null)
        {
            timerText.text = "Tempo Labirinto: 00:00";
        }

        Debug.Log("[MazeTimerTrigger] TEMPO ESGOTADO! GAME OVER");

        // Chama Game Over no GameManager (centralizado no PlayerDied)
        if (GameManager.Instance != null)
        {
            GameManager.Instance.PlayerDied();
        }
        else
        {
            // Fallback: recarrega a cena
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }
    }

    /// <summary>
    /// Para o temporizador (chamado quando o jogador vence)
    /// </summary>
    public void StopTimer()
    {
        _timerActive = false;
        
        if (_timerCoroutine != null)
        {
            StopCoroutine(_timerCoroutine);
            _timerCoroutine = null;
        }

        // Esconde o texto do timer
        if (timerText != null)
        {
            timerText.gameObject.SetActive(false);
        }

        Debug.Log("[MazeTimerTrigger] Temporizador parado (vitória)");
    }

    /// <summary>
    /// Para o temporizador e esconde o texto (para reinício de jogo)
    /// </summary>
    public void ResetTimer()
    {
        StopTimer();
        _currentTime = timerDuration;
    }

    private void OnDrawGizmos()
    {
        // Desenha o gatilho no editor
        var collider = GetComponent<BoxCollider>();
        if (collider != null)
        {
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.3f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(collider.center, collider.size);
        }
    }
}