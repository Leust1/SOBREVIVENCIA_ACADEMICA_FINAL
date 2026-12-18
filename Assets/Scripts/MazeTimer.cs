using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

/// <summary>
/// Gerencia o cronômetro de 2 minutos do labirinto
/// </summary>
public class MazeTimer : MonoBehaviour
{
    [Header("UI do Cronômetro")]
    [Tooltip("TextMeshProUGUI para exibir o tempo (ex: 'Tempo Labirinto: 02:00')")]
    public TextMeshProUGUI timerText;
    
    [Header("Configuração")]
    [Tooltip("Tempo inicial em segundos")]
    public float tempoInicial = 120f;
    
    [Header("Painel de Derrota")]
    [Tooltip("Painel que aparece quando o tempo acaba")]
    public GameObject painelDerrota;
    
    [Tooltip("Texto no painel de derrota")]
    public TextMeshProUGUI textoDerrota;
    
    [Tooltip("Botão para reiniciar a cena no painel de derrota")]
    public UnityEngine.UI.Button botaoReiniciarDerrota;

    private float tempoAtual;
    private bool cronometroAtivo = false;
    private bool jogoTerminado = false;

    private void Awake()
    {
        // Esconde o texto do timer inicialmente
        if (timerText != null)
        {
            timerText.gameObject.SetActive(false);
        }
        
        // Esconde o painel de derrota inicialmente
        if (painelDerrota != null)
        {
            painelDerrota.SetActive(false);
        }
        
        // Configura botão de reiniciar
        if (botaoReiniciarDerrota != null)
        {
            botaoReiniciarDerrota.onClick.AddListener(ReiniciarCena);
        }
    }

    private void Update()
    {
        if (!cronometroAtivo || jogoTerminado) return;

        tempoAtual -= Time.deltaTime;
        
        if (tempoAtual <= 0f)
        {
            tempoAtual = 0f;
            TempoEsgotado();
        }
        
        AtualizarUI();
    }

    /// <summary>
    /// Inicia o cronômetro com o tempo especificado
    /// </summary>
    public void IniciarCronometro(float tempo)
    {
        if (jogoTerminado) return;
        
        tempoInicial = tempo;
        tempoAtual = tempoInicial;
        cronometroAtivo = true;
        jogoTerminado = false;
        
        // Mostra o texto do timer
        if (timerText != null)
        {
            timerText.gameObject.SetActive(true);
        }
        
        AtualizarUI();
        Debug.Log($"Cronômetro do labirinto iniciado: {tempoInicial} segundos");
    }

    /// <summary>
    /// Para o cronômetro (chamado quando o jogador vence)
    /// </summary>
    public void PararCronometro()
    {
        cronometroAtivo = false;
        jogoTerminado = true;
        
        // Esconde o texto do timer
        if (timerText != null)
        {
            timerText.gameObject.SetActive(false);
        }
        
        Debug.Log("Cronômetro parado - jogador venceu!");
    }

    /// <summary>
    /// Chamado quando o tempo chega a zero
    /// </summary>
    private void TempoEsgotado()
    {
        cronometroAtivo = false;
        jogoTerminado = true;
        
        // Esconde o timer
        if (timerText != null)
        {
            timerText.gameObject.SetActive(false);
        }
        
        // Mostra painel de derrota
        if (painelDerrota != null)
        {
            painelDerrota.SetActive(true);
            
            if (textoDerrota != null)
            {
                textoDerrota.text = "Tempo Esgotado!\nVocê não chegou a tempo à Sala de Exames.";
            }
        }
        
        // Desbloqueia cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        
        // Pausa o jogo
        Time.timeScale = 0f;
        
        Debug.Log("Tempo esgotado - Derrota!");
    }

    /// <summary>
    /// Atualiza a UI do cronômetro
    /// </summary>
    private void AtualizarUI()
    {
        if (timerText == null) return;
        
        int minutos = Mathf.FloorToInt(tempoAtual / 60f);
        int segundos = Mathf.FloorToInt(tempoAtual % 60f);
        
        timerText.text = $"Tempo Labirinto: {minutos:00}:{segundos:00}";
    }

    /// <summary>
    /// Reinicia a cena atual
    /// </summary>
    public void ReiniciarCena()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    
    /// <summary>
    /// Retorna o tempo restante (para outros scripts)
    /// </summary>
    public float GetTempoRestante()
    {
        return tempoAtual;
    }
    
    /// <summary>
    /// Verifica se o cronômetro está ativo
    /// </summary>
    public bool EstaAtivo()
    {
        return cronometroAtivo && !jogoTerminado;
    }
}