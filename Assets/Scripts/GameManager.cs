using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Gerenciador global do jogo - referências centrais e estado do jogo
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Referências de Portas")]
    [Tooltip("Controlador da porta da Sala de Exames")]
    public DoorController examRoomDoor;

    [Tooltip("AutoDoor alternativa da Sala de Exames")]
    public AutoDoor examRoomAutoDoor;

    [Header("Referências do Jogador")]
    [Tooltip("Referência ao PlayerCapsule")]
    public GameObject player;

    [Header("Colecionáveis")]
    [Tooltip("Total de livros necessários para vencer (preenchido automaticamente no Start)")]
    public int totalBooksNeeded = 0;
    
    [Tooltip("Livros coletados atualmente")]
    public int booksCollected = 0;

    [Header("Referências de UI")]
    [Tooltip("Texto da UI para mostrar progresso dos livros (formato: Livros: X/Y)")]
    public TMPro.TextMeshProUGUI livrosCounterText;

    [Tooltip("Texto do temporizador do labirinto (ex: Tempo Labirinto: 02:00)")]
    public TMPro.TextMeshProUGUI mazeTimerText;

    [Header("Referências de Gameplay")]
    [Tooltip("Gatilho que inicia o temporizador do labirinto")]
    public MazeTimerTrigger mazeTimerTrigger;

    [Header("Estado do Jogo")]
    [Tooltip("Cena do jogo principal")]
    public string gameplaySceneName = "SampleScene";
    
    [Tooltip("Cena do menu principal")]
    public string mainMenuSceneName = "MainMenu";

    [Header("Eventos Globais")]
    public UnityEvent OnGameStart;
    public UnityEvent OnGameOver;
    public UnityEvent OnVictory;

    // Estado
    internal bool _isGameActive = false;
    internal bool _hasWon = false;
    
    // Spawn do jogador no Átrio
    internal Vector3 _playerInitialPosition;
    internal Quaternion _playerInitialRotation;
    
    // Flag para saber se estamos reiniciando o jogo
    internal bool _isRestarting = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Registra callback para quando a cena carregar
        SceneManager.sceneLoaded += OnSceneLoaded;

        // Auto-encontra referências
        FindReferences();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        // Se estamos na cena de gameplay, inicializa
        if (SceneManager.GetActiveScene().name == gameplaySceneName)
        {
            InitializeGameplay();
        }
    }

    /// <summary>
    /// Callback chamado quando uma cena termina de carregar
    /// </summary>
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Se estamos reiniciando e a cena carregada é a de gameplay
        if (_isRestarting && scene.name == gameplaySceneName)
        {
            _isRestarting = false;
            
            // Re-encontra referências na nova cena
            FindReferences();
            
            // Reposiciona o player no ponto inicial do Átrio
            RepositionPlayerAtInitialSpawn();
            
            // Reinicializa o gameplay
            InitializeGameplay();
        }
    }

    /// <summary>
    /// Reposiciona o player na posição inicial salva (Átrio)
    /// Desativa temporariamente o CharacterController para evitar conflitos com Starter Assets
    /// </summary>
    private void RepositionPlayerAtInitialSpawn()
    {
        if (player == null) return;

        var characterController = player.GetComponent<CharacterController>();
        bool wasEnabled = false;
        
        // Desativa CharacterController temporariamente
        if (characterController != null && characterController.enabled)
        {
            wasEnabled = true;
            characterController.enabled = false;
        }

        // Define posição e rotação
        player.transform.SetPositionAndRotation(_playerInitialPosition, _playerInitialRotation);

        // Reativa CharacterController
        if (characterController != null && wasEnabled)
        {
            characterController.enabled = true;
        }

        Debug.Log($"[GameManager] Player reposicionado no Átrio: {_playerInitialPosition}");
    }

    private void FindReferences()
    {
        if (examRoomDoor == null && examRoomAutoDoor == null)
        {
            var doorObj = GameObject.Find("Pivo_Porta_Exames");
            if (doorObj != null)
            {
                examRoomDoor = doorObj.GetComponent<DoorController>();
                examRoomAutoDoor = doorObj.GetComponent<AutoDoor>();
            }
        }

        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player");

        // Auto-encontra o texto do temporizador se não atribuído
        if (mazeTimerText == null)
        {
            var canvas = GameObject.Find("StaminaCanvas");
            if (canvas != null)
            {
                var timerTextObj = canvas.transform.Find("Timer_Text");
                if (timerTextObj != null)
                {
                    mazeTimerText = timerTextObj.GetComponent<TMPro.TextMeshProUGUI>();
                }
            }
        }

        // Auto-encontra o MazeTimerTrigger
        if (mazeTimerTrigger == null)
        {
            mazeTimerTrigger = FindFirstObjectByType<MazeTimerTrigger>();
            if (mazeTimerTrigger != null)
            {
                // Conecta o texto do timer se não atribuído no trigger
                if (mazeTimerTrigger.timerText == null && mazeTimerText != null)
                {
                    mazeTimerTrigger.timerText = mazeTimerText;
                }
            }
        }
    }

    private void InitializeGameplay()
    {
        _isGameActive = true;
        _hasWon = false;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Salva posição e rotação iniciais do Player no Átrio
        if (player != null)
        {
            _playerInitialPosition = player.transform.position;
            _playerInitialRotation = player.transform.rotation;
        }

        // Conta automaticamente quantos CollectibleItem existem na cena
        var collectibles = FindObjectsByType<CollectibleItem>(FindObjectsSortMode.None);
        totalBooksNeeded = collectibles.Length;
        booksCollected = 0;
        UpdateBooksUI();

        // Configura o texto do temporizador (inicialmente escondido)
        if (mazeTimerText != null)
        {
            mazeTimerText.gameObject.SetActive(false);
        }

        // REMOVE TEXTO "COLECIONAVEIS" NO CANTO SUPERIOR DIREITO
        RemoveColecionaveisText();

        // Garante que a porta de exames começa trancada
        if (examRoomAutoDoor != null)
        {
            examRoomAutoDoor.ForceCloseAndLock();
        }
        else if (examRoomDoor != null)
        {
            examRoomDoor.CloseDoor();
        }

        // Auto-encontra o MazeTimerTrigger se não atribuído
        if (mazeTimerTrigger == null)
        {
            mazeTimerTrigger = FindFirstObjectByType<MazeTimerTrigger>();
            if (mazeTimerTrigger != null)
            {
                // Conecta o texto do timer se não atribuído no trigger
                if (mazeTimerTrigger.timerText == null && mazeTimerText != null)
                {
                    mazeTimerTrigger.timerText = mazeTimerText;
                }
            }
        }

        // Garante que a porta de exames começa trancada
        if (examRoomAutoDoor != null)
        {
            examRoomAutoDoor.ForceCloseAndLock();
        }
        else if (examRoomDoor != null)
        {
            examRoomDoor.CloseDoor();
        }

        OnGameStart?.Invoke();
        Debug.Log($"[GameManager] Gameplay iniciado. Livros necessários: {totalBooksNeeded}");
    }

    /// <summary>
    /// Chamado quando um livro é coletado
    /// </summary>
    public void RegisterBookCollected()
    {
        booksCollected++;
        UpdateBooksUI();
        Debug.Log($"[GameManager] Livro coletado! Progresso: {booksCollected}/{totalBooksNeeded}");
    }

    /// <summary>
    /// Atualiza o texto da UI com o progresso dos livros
    /// </summary>
    private void UpdateBooksUI()
    {
        if (livrosCounterText != null)
        {
            livrosCounterText.text = $"Livros: {booksCollected}/{totalBooksNeeded}";
        }
    }

    /// <summary>
    /// Verifica se todos os livros foram coletados
    /// </summary>
    public bool AllBooksCollected()
    {
        return booksCollected >= totalBooksNeeded;
    }

    /// <summary>
    /// Obtém mensagem de status dos livros para UI
    /// </summary>
    public string GetBooksStatusMessage()
    {
        if (AllBooksCollected())
            return "Todos os colecionáveis coletados!";
        return $"Ainda faltam colecionáveis! Apanha todos primeiro ({booksCollected}/{totalBooksNeeded}).";
    }

    /// <summary>
    /// Chamado quando todos os colecionáveis são coletados
    /// </summary>
    public void OnAllCollectiblesFound()
    {
        if (examRoomAutoDoor != null)
        {
            examRoomAutoDoor.ForceOpen();
            Debug.Log("[GameManager] Porta de Exames DESBLOQUEADA!");
        }
        else if (examRoomDoor != null)
        {
            examRoomDoor.OpenDoor();
            Debug.Log("[GameManager] Porta de Exames ABERTA!");
        }
    }

    /// <summary>
    /// Inicia o temporizador do labirinto (chamado pelo MazeTimerTrigger)
    /// </summary>
    public void StartMazeTimer()
    {
        if (mazeTimerTrigger != null)
        {
            mazeTimerTrigger.StartTimer();
        }
        else
        {
            Debug.LogWarning("[GameManager] MazeTimerTrigger não encontrado!");
        }
    }

    /// <summary>
    /// Para o temporizador do labirinto (chamado ao vencer)
    /// </summary>
    public void StopMazeTimer()
    {
        if (mazeTimerTrigger != null)
        {
            mazeTimerTrigger.StopTimer();
        }
    }

    /// <summary>
    /// Para o temporizador e esconde o texto (para reinício de jogo)
    /// </summary>
    public void ResetMazeTimer()
    {
        if (mazeTimerTrigger != null)
        {
            mazeTimerTrigger.ResetTimer();
        }
    }

    /// <summary>
    /// Chamado quando o inimigo Boss é derrotado
    /// </summary>
    public void OnBossDefeated()
    {
        _hasWon = true;
        OnVictory?.Invoke();
        Debug.Log("[GameManager] BOSS DERROTADO - VITÓRIA!");

        // Para o temporizador do labirinto
        StopMazeTimer();

        // Mostra tela de vitória após 2 segundos
        Invoke(nameof(ShowVictoryScreen), 2f);
    }

    /// <summary>
    /// Chamado quando o jogador morre (por Perseguidor ou tempo esgotado)
    /// Centraliza a lógica de morte: zera livros, atualiza UI, recarrega cena
    /// </summary>
    public void PlayerDied()
    {
        _isGameActive = false;
        OnGameOver?.Invoke();
        Debug.Log("[GameManager] PLAYER DIED - GAME OVER");

        // Para o temporizador do labirinto
        ResetMazeTimer();

        // Zera a contagem de livros e atualiza UI
        booksCollected = 0;
        UpdateBooksUI();

        // Recarrega a cena para restaurar os livros no labirinto
        // e devolve o jogador ao Menu Inicial / Átrio
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    /// <summary>
    /// Chamado quando o jogador morre (método legado - redireciona para PlayerDied)
    /// </summary>
    public void OnPlayerDeath()
    {
        PlayerDied();
    }

    private void ShowVictoryScreen()
    {
        // TODO: Mostrar UI de vitória
        Debug.Log("🏆 VOCÊ VENCEU!");
        
        // Volta ao menu após 5 segundos
        Invoke(nameof(ReturnToMainMenu), 5f);
    }

    private void ReloadGameplay()
    {
        SceneManager.LoadScene(gameplaySceneName);
    }

    public void ReturnToMainMenu()
    {
        // Para o temporizador do labirinto
        ResetMazeTimer();
        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>
    /// Reinicia o jogo - chamado pelo botão "Jogar Novamente" no painel de vitória/derrota
    /// </summary>
    public void RestartGame()
    {
        Debug.Log("[GameManager] Reiniciando jogo...");

        // Para TODAS as coroutines
        StopAllCoroutines();

        // Para o temporizador do labirinto
        ResetMazeTimer();

        // Fecha o painel de vitória se estiver aberto
        var painelVitoria = GameObject.Find("Panel_Vitoria");
        if (painelVitoria != null)
        {
            painelVitoria.SetActive(false);
        }

        // Fecha painel de derrota se estiver aberto
        var painelDerrota = GameObject.Find("Panel_Derrota");
        if (painelDerrota != null)
        {
            painelDerrota.SetActive(false);
        }

        // Bloqueia novamente o cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Reseta variáveis de estado do jogo ANTES de recarregar
        booksCollected = 0;
        _hasWon = false;
        _isGameActive = false;
        _isRestarting = false;

        // Repõe timeScale
        Time.timeScale = 1f;

        // Para TODAS as coroutines
        StopAllCoroutines();

        // Recarrega a cena - OnSceneLoaded vai reposicionar o player e reinicializar
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    /// <summary>
    /// Reativa todos os BookItem na cena (para uso quando não houver recarregamento de cena)
    /// </summary>
    public void ReactivateAllBooks()
    {
        var bookItems = FindObjectsByType<CollectibleItem>(FindObjectsSortMode.None);
        foreach (var book in bookItems)
        {
            // Reativa renderers
            var renderers = book.GetComponentsInChildren<Renderer>();
            foreach (var r in renderers) r.enabled = true;

            // Reativa colliders
            var colliders = book.GetComponentsInChildren<Collider>();
            foreach (var c in colliders) c.enabled = true;

            // Reseta o estado interno do livro
            var collectibleItem = book.GetComponent<CollectibleItem>();
            if (collectibleItem != null)
            {
                // Usa reflexão para resetar o campo privado _collected
                var field = typeof(CollectibleItem).GetField("_collected", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (field != null)
                {
                    field.SetValue(collectibleItem, false);
                }
            }

            book.gameObject.SetActive(true);
        }

        // Reseta contadores
        booksCollected = 0;
        UpdateBooksUI();

        Debug.Log($"[GameManager] {bookItems.Length} BookItems reativados. Contador zerado.");
    }

    /// <summary>
    /// Remove qualquer texto UI que contenha "COLECIONAVEIS" no canto superior direito
    /// </summary>
    private void RemoveColecionaveisText()
    {
        // Procura todos os TextMeshProUGUI na cena (inclui inativos)
        var allTexts = Resources.FindObjectsOfTypeAll<TextMeshProUGUI>();
        foreach (var text in allTexts)
        {
            if (text != null && text.gameObject.scene.isLoaded)
            {
                string textContent = text.text.ToUpper();
                // Verifica se o texto contém "COLECIONAVEIS" ou variações
                if (textContent.Contains("COLECIONAVEIS") || textContent.Contains("COLECIONÁVEIS") || textContent.Contains("COLECIONAVEIS:"))
                {
                    // Verifica se está no canto superior direito (anchors próximos a top-right)
                    var rectTransform = text.GetComponent<RectTransform>();
                    bool isTopRight = false;
                    if (rectTransform != null)
                    {
                        // Anchor superior direito tem anchorMin.x e anchorMax.x próximos a 1, anchorMin.y e anchorMax.y próximos a 1
                        isTopRight = rectTransform.anchorMin.x > 0.5f && rectTransform.anchorMax.x > 0.5f &&
                                     rectTransform.anchorMin.y > 0.5f && rectTransform.anchorMax.y > 0.5f;
                    }

                    // Também verifica pelo nome do objeto
                    bool isNamedColecionaveis = text.gameObject.name.ToUpper().Contains("COLECIONAVEIS") ||
                                                text.gameObject.name.ToUpper().Contains("COLECIONÁVEIS");

                    if (isTopRight || isNamedColecionaveis)
                    {
                        Debug.Log($"[GameManager] Removendo texto 'COLECIONAVEIS' encontrado: {text.gameObject.name}");
                        text.gameObject.SetActive(false);
                        // Também destrói para garantir que não reapareça
                        Destroy(text.gameObject);
                    }
                }
            }
        }

        // Também procura Text (Legacy UI)
        var allLegacyTexts = Resources.FindObjectsOfTypeAll<Text>();
        foreach (var text in allLegacyTexts)
        {
            if (text != null && text.gameObject.scene.isLoaded)
            {
                string textContent = text.text.ToUpper();
                if (textContent.Contains("COLECIONAVEIS") || textContent.Contains("COLECIONÁVEIS") || textContent.Contains("COLECIONAVEIS:"))
                {
                    var rectTransform = text.GetComponent<RectTransform>();
                    bool isTopRight = false;
                    if (rectTransform != null)
                    {
                        isTopRight = rectTransform.anchorMin.x > 0.5f && rectTransform.anchorMax.x > 0.5f &&
                                     rectTransform.anchorMin.y > 0.5f && rectTransform.anchorMax.y > 0.5f;
                    }

                    bool isNamedColecionaveis = text.gameObject.name.ToUpper().Contains("COLECIONAVEIS") ||
                                                text.gameObject.name.ToUpper().Contains("COLECIONÁVEIS");

                    if (isTopRight || isNamedColecionaveis)
                    {
                        Debug.Log($"[GameManager] Removendo texto legacy 'COLECIONAVEIS' encontrado: {text.gameObject.name}");
                        text.gameObject.SetActive(false);
                        Destroy(text.gameObject);
                    }
                }
            }
        }
    }

    // Propriedades
    public bool IsGameActive => _isGameActive;
    public bool HasWon => _hasWon;

    private void OnValidate()
    {
        if (string.IsNullOrEmpty(gameplaySceneName))
            gameplaySceneName = "SampleScene";
        if (string.IsNullOrEmpty(mainMenuSceneName))
            mainMenuSceneName = "MainMenu";
    }
}