using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Botão físico de vitória na Sala de Exames
/// Detecta quando o jogador olha para ele (raycast) ou se aproxima
/// Exige que todos os colecionáveis sejam coletados antes de permitir vitória
/// </summary>
public class VictoryButton : MonoBehaviour
{
    [Header("Configuração de Detecção")]
    [Tooltip("Distância máxima para detectar o botão via raycast (padrão: 3.5m)")]
    public float distanciaDeteccao = 3.5f;
    
    [Tooltip("Layer do jogador para o raycast ignorar")]
    public LayerMask layerIgnorarRaycast;

    [Header("Referências")]
    [Tooltip("Script do cronômetro do labirinto para parar ao vencer")]
    public MazeTimer mazeTimer;

    [Tooltip("Painel de vitória a ser exibido")]
    public GameObject painelVitoria;

    [Tooltip("Texto de indicação '[E] Finalizar Exame e Vencer'")]
    public TextMeshProUGUI textoInteracao;

    [Tooltip("Botão 'Jogar Novamente' no painel de vitória")]
    public Button botaoJogarNovamente;

    [Tooltip("Texto para mostrar mensagem de erro quando faltam colecionáveis")]
    public TextMeshProUGUI textoMensagemErro;

    [Header("Feedback Visual")]
    [Tooltip("Material ou cor para destacar o botão quando olhado")]
    public Material materialDestaque;

    [Tooltip("Renderer do botão para mudar material")]
    public Renderer botaoRenderer;

    [Tooltip("Cor original do botão")]
    public Color corOriginal = Color.red;

    [Tooltip("Cor quando olhado")]
    public Color corDestaque = Color.yellow;

    private bool jogadorPerto = false;
    private bool jogadorOlhando = false;
    private bool vitoriaAlcancada = false;
    private Material materialOriginal;
    private float _mensagemErroTimer = 0f;

    private void Awake()
    {
        // Esconde o texto de interação inicialmente
        if (textoInteracao != null)
        {
            textoInteracao.gameObject.SetActive(false);
        }
        
        // Esconde o painel de vitória inicialmente
        if (painelVitoria != null)
        {
            painelVitoria.SetActive(false);
        }

        // Esconde texto de mensagem de erro
        if (textoMensagemErro != null)
        {
            textoMensagemErro.gameObject.SetActive(false);
        }

        // Configura botão de jogar novamente - usa GameManager.RestartGame()
        if (botaoJogarNovamente != null)
        {
            botaoJogarNovamente.onClick.RemoveAllListeners();
            botaoJogarNovamente.onClick.AddListener(OnJogarNovamenteClicked);
        }

        // Salva material original
        if (botaoRenderer != null)
        {
            materialOriginal = botaoRenderer.material;
        }

        // Tenta encontrar o MazeTimer se não atribuído
        if (mazeTimer == null)
        {
            mazeTimer = FindFirstObjectByType<MazeTimer>();
        }
    }

    private void Update()
    {
        if (vitoriaAlcancada) return;
        
        VerificarDeteccao();
        VerificarInput();
        
        // Timer para esconder mensagem de erro
        if (_mensagemErroTimer > 0f)
        {
            _mensagemErroTimer -= Time.deltaTime;
            if (_mensagemErroTimer <= 0f && textoMensagemErro != null)
            {
                textoMensagemErro.gameObject.SetActive(false);
            }
        }
    }

    /// <summary>
    /// Verifica se o jogador está olhando para o botão via raycast da câmera
    /// </summary>
    private void VerificarDeteccao()
    {
        Camera cameraPrincipal = Camera.main;
        if (cameraPrincipal == null) return;

        // Raycast a partir do centro da tela (câmera principal)
        Ray ray = new Ray(cameraPrincipal.transform.position, cameraPrincipal.transform.forward);
        
        bool estavaOlhando = jogadorOlhando;
        jogadorOlhando = false;

        if (Physics.Raycast(ray, out RaycastHit hit, distanciaDeteccao, ~layerIgnorarRaycast))
        {
            if (hit.collider.gameObject == gameObject || hit.collider.transform.IsChildOf(transform))
            {
                jogadorOlhando = true;
            }
        }

        // Verifica proximidade (distância do jogador ao botão)
        GameObject jogador = GameObject.FindGameObjectWithTag("Player");
        if (jogador != null)
        {
            float dist = Vector3.Distance(jogador.transform.position, transform.position);
            bool estavaPerto = jogadorPerto;
            jogadorPerto = dist <= distanciaDeteccao;
            
            // Atualiza destaque visual
            AtualizarDestaqueVisual();

            // Mostra/esconde texto de interação
            bool deveMostrar = (jogadorOlhando || jogadorPerto) && !vitoriaAlcancada;
            if (textoInteracao != null)
            {
                textoInteracao.gameObject.SetActive(deveMostrar);
            }
        }
    }

    /// <summary>
    /// Atualiza o destaque visual do botão
    /// </summary>
    private void AtualizarDestaqueVisual()
    {
        if (botaoRenderer == null) return;
        
        bool destacar = jogadorOlhando || jogadorPerto;

        if (materialDestaque != null)
        {
            botaoRenderer.material = destacar ? materialDestaque : materialOriginal;
        }
        else
        {
            botaoRenderer.material.color = destacar ? corDestaque : corOriginal;
        }
    }

    /// <summary>
    /// Verifica input do jogador (tecla E ou clique no botão UI)
    /// </summary>
    private void VerificarInput()
    {
        // Verifica tecla E (novo Input System)
        bool teclaEPressionada = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        
        if (teclaEPressionada && (jogadorOlhando || jogadorPerto) && !vitoriaAlcancada)
        {
            TentarAtivarVitoria();
        }
    }

    /// <summary>
    /// Chamado quando o jogador clica no botão UI associado (OnClick)
    /// </summary>
    public void OnButtonClicked()
    {
        if (!vitoriaAlcancada && (jogadorOlhando || jogadorPerto))
        {
            TentarAtivarVitoria();
        }
    }

    /// <summary>
    /// Tenta ativar a vitória - verifica se todos os colecionáveis foram coletados
    /// </summary>
    private void TentarAtivarVitoria()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("[VictoryButton] GameManager.Instance é null!");
            return;
        }

        // Verifica se todos os livros foram coletados
        if (!GameManager.Instance.AllBooksCollected())
        {
            // Mostra mensagem de erro
            MostrarMensagemErro(GameManager.Instance.GetBooksStatusMessage());
            return;
        }

        // Todos coletados - ativa vitória
        AtivarVitoria();
    }

    /// <summary>
    /// Mostra mensagem de erro na UI por alguns segundos
    /// </summary>
    private void MostrarMensagemErro(string mensagem)
    {
        if (textoMensagemErro != null)
        {
            textoMensagemErro.text = mensagem;
            textoMensagemErro.gameObject.SetActive(true);
            _mensagemErroTimer = 3f; // Mostra por 3 segundos
        }
        Debug.Log($"[VictoryButton] {mensagem}");
    }

    /// <summary>
    /// Ativa a vitória - para cronômetro, mostra painel, desbloqueia cursor
    /// </summary>
    private void AtivarVitoria()
    {
        vitoriaAlcancada = true;
        
        // Para o cronômetro do labirinto
        if (mazeTimer != null)
        {
            mazeTimer.PararCronometro();
        }

        // Esconde texto de interação
        if (textoInteracao != null)
        {
            textoInteracao.gameObject.SetActive(false);
        }

        // Esconde mensagem de erro se visível
        if (textoMensagemErro != null)
        {
            textoMensagemErro.gameObject.SetActive(false);
        }

        // Desbloqueia cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Mostra painel de vitória
        if (painelVitoria != null)
        {
            painelVitoria.SetActive(true);
        }

        // Pausa o jogo
        Time.timeScale = 0f;

        Debug.Log("Vitória alcançada! Exame concluído.");
    }

    /// <summary>
    /// Chamado quando o botão 'Jogar Novamente' é clicado - usa GameManager.RestartGame()
    /// </summary>
    private void OnJogarNovamenteClicked()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.RestartGame();
        }
        else
        {
            // Fallback se GameManager não existir
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    /// <summary>
    /// Método público para forçar vitória (para testes ou outros scripts)
    /// </summary>
    public void ForcarVitoria()
    {
        AtivarVitoria();
    }
    
    private void OnDrawGizmosSelected()
    {
        // Desenha esfera de detecção
        Gizmos.color = new Color(1, 0, 1, 0.3f);
        Gizmos.DrawWireSphere(transform.position, distanciaDeteccao);
        
        // Desenha linha para a câmera se estiver olhando
        if (jogadorOlhando && Camera.main != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position, Camera.main.transform.position);
        }
    }
}