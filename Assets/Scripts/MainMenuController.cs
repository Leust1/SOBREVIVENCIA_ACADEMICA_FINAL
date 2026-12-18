using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;
using StarterAssets;

/// <summary>
/// Controlador do Menu Principal - 100% automático
/// Encontra TUDO via código, liga botões pelo texto, gerencia cursor/inputs
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [Header("Configuração")]
    [Tooltip("Duração da perseguição em segundos")]
    public float chaseDuration = 60f;

    // Estado
    private Vector3 _atriumSpawnPosition;
    private Quaternion _atriumSpawnRotation;
    private bool _spawnSaved = false;

    // Referências (preenchidas automaticamente)
    private GameObject _mainMenuPanel;
    private GameObject _howToPlayPanel;
    private GameObject _victoryPanel;
    private GameObject _defeatPanel;
    private FirstPersonController _playerController;
    private StarterAssetsInputs _playerInputs;
    private ChaserController _chaserController;
    private GameObject _player;
    private CharacterController _playerCC;

    private void Awake()
    {
        // 1. Auto-encontra TUDO na cena (inclui objetos inativos)
        AutoFindAllReferences();

        // 2. Liga botões automaticamente pelo texto
        ConnectButtonsByText();

        // 3. Configura canvas/raycast/canvasgroup
        SetupCanvasAndPanels();
    }

    private void Start()
    {
        InitializeMenuState();
        
        // Garante que variáveis de estado do jogo estão resetadas no início
        if (GameManager.Instance != null)
        {
            GameManager.Instance.booksCollected = 0;
            GameManager.Instance._hasWon = false;
            GameManager.Instance._isGameActive = false;
            GameManager.Instance._isRestarting = false;
        }
    }

    private void Update()
    {
        // Enquanto menu aberto, FORÇA cursor livre e desabilita StarterAssetsInputs.cursorLocked
        bool menuVisible = (_mainMenuPanel != null && _mainMenuPanel.activeSelf) ||
                          (_howToPlayPanel != null && _howToPlayPanel.activeSelf);

        if (menuVisible)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            // Impede Starter Assets de prender cursor ao clicar na Game view
            if (_playerInputs != null)
            {
                var field = _playerInputs.GetType().GetField("cursorLocked",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
                if (field != null) field.SetValue(_playerInputs, false);

                var prop = _playerInputs.GetType().GetProperty("cursorLocked");
                if (prop != null && prop.CanWrite) prop.SetValue(_playerInputs, false);
            }

            // Mantém controllers desativados
            if (_playerController != null && _playerController.enabled) _playerController.enabled = false;
            if (_playerInputs != null && _playerInputs.enabled) _playerInputs.enabled = false;
            if (_chaserController != null && _chaserController.enabled) _chaserController.enabled = false;
        }
    }

    private void AutoFindAllReferences()
    {
        // Canvas pai
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;

        // Painéis (procura por nome no Canvas)
        _mainMenuPanel = FindInCanvas(canvas, "Panel_MenuInicio");
        _howToPlayPanel = FindInCanvas(canvas, "Panel_Mecanicas");
        _victoryPanel = FindInCanvas(canvas, "Panel_Vitoria");
        _defeatPanel = FindInCanvas(canvas, "Panel_Derrota");

        // Player e componentes
        _player = GameObject.FindGameObjectWithTag("Player");
        if (_player != null)
        {
            _playerController = _player.GetComponent<FirstPersonController>();
            _playerInputs = _player.GetComponent<StarterAssetsInputs>();
            _playerCC = _player.GetComponent<CharacterController>();
        }

        // Perseguidor
        var perseguidor = GameObject.Find("Perseguidor");
        if (perseguidor != null) _chaserController = perseguidor.GetComponent<ChaserController>();

        // Salva ponto de spawn no Átrio
        if (_player != null)
        {
            _atriumSpawnPosition = _player.transform.position;
            _atriumSpawnRotation = _player.transform.rotation;
            _spawnSaved = true;
        }
        else
        {
            // Tenta encontrar chão do Átrio
            var chaoAtrio = GameObject.Find("Chao_Atrio");
            if (chaoAtrio != null)
            {
                var bounds = chaoAtrio.GetComponent<Renderer>()?.bounds ?? chaoAtrio.GetComponent<Collider>()?.bounds;
                if (bounds.HasValue)
                {
                    _atriumSpawnPosition = new Vector3(bounds.Value.center.x, bounds.Value.max.y + 0.1f, bounds.Value.center.z);
                    _atriumSpawnRotation = Quaternion.identity;
                    _spawnSaved = true;
                }
            }
        }
    }

    private GameObject FindInCanvas(Canvas canvas, string name)
    {
        // Procura no canvas (inclui inativos)
        var t = canvas.transform.Find(name);
        if (t != null) return t.gameObject;

        // Fallback: busca global (Resources.FindObjectsOfTypeAll pega inativos)
        var all = Resources.FindObjectsOfTypeAll<GameObject>();
        foreach (var obj in all)
        {
            if (obj.name == name && obj.scene.isLoaded)
                return obj;
        }
        return null;
    }

      private void ConnectButtonsByText()
    {
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;

        // Painel Menu Principal - botões em ButtonsContainer
        var menuPanel = _mainMenuPanel ?? FindInCanvas(canvas, "Panel_MenuInicio");
        if (menuPanel != null)
        {
            var container = menuPanel.transform.Find("ButtonsContainer");
            if (container != null)
            {
                foreach (Transform child in container)
                {
                    var btn = child.GetComponent<Button>();
                    if (btn == null) continue;

                    var txt = child.GetComponentInChildren<TextMeshProUGUI>(true);
                    var text = txt != null ? txt.text.ToLower() : child.name.ToLower();

                    // ORDEM CRÍTICA: verifica "mecan"/"como" ANTES de "jogar"/"iniciar"
                    if (text.Contains("mecan") || text.Contains("como"))
                        Connect(btn, OpenHowToPlay);
                    else if (text.Contains("jogar") || text.Contains("iniciar"))
                        Connect(btn, StartGame);
                    else if (text.Contains("sair"))
                        Connect(btn, QuitGame);
                }
            }
        }

        // Painel Mecânicas - botão Voltar
        var mecPanel = FindInCanvas(canvas, "Panel_Mecanicas");
        if (mecPanel != null)
        {
            var btnVoltar = mecPanel.transform.Find("Btn_Voltar")?.GetComponent<Button>();
            if (btnVoltar == null)
                btnVoltar = FindButtonByText(mecPanel, "voltar");
            Connect(btnVoltar, CloseHowToPlay);
        }

        // Painel Vitória - Jogar Novamente
        var vitoriaPanel = FindInCanvas(canvas, "Panel_Vitoria");
        if (vitoriaPanel != null)
        {
            var btn = vitoriaPanel.transform.Find("BotaoJogarNovamente")?.GetComponent<Button>();
            if (btn == null) btn = FindButtonByText(vitoriaPanel, "jogar novamente");
            Connect(btn, ReturnToMainMenu);
        }

        // Painel Derrota - Reiniciar
        var derrotaPanel = FindInCanvas(canvas, "Panel_Derrota");
        if (derrotaPanel != null)
        {
            var btn = derrotaPanel.transform.Find("BotaoReiniciar")?.GetComponent<Button>();
            if (btn == null) btn = FindButtonByText(derrotaPanel, "jogar novamente");
            Connect(btn, ReturnToMainMenu);
        }
    }

    private Button FindButtonByText(GameObject panel, string textContains)
    {
        var buttons = panel.GetComponentsInChildren<Button>(true);
        foreach (var btn in buttons)
        {
            var txt = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (txt != null && txt.text.ToLower().Contains(textContains))
                return btn;
        }
        return null;
    }

    private void Connect(Button btn, UnityAction action)
    {
        if (btn != null && action != null)
        {
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => {
                Debug.Log($"[MainMenuController] Botão clicado: {btn.name} -> {action.Method.Name}");
                action.Invoke();
            });
            btn.interactable = true;
            Debug.Log($"[MainMenuController] Conectado: {btn.name} -> {action.Method.Name}");
        }
        else if (btn == null)
        {
            Debug.LogWarning($"[MainMenuController] Botão nulo ao tentar conectar {action?.Method.Name}");
        }
    }
    private void SetupCanvasAndPanels()
    {
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;

        // Garante GraphicRaycaster
        if (canvas.GetComponent<GraphicRaycaster>() == null)
            canvas.gameObject.AddComponent<GraphicRaycaster>();

        // Desabilita raycastTarget em HUD/imagens não-botão
        var allImages = canvas.GetComponentsInChildren<Image>(true);
        foreach (var img in allImages)
        {
            var name = img.gameObject.name;
            if (name == "Background" || name == "Fill" || name == "Fade_Image" ||
                name.Contains("Stamina") || name.Contains("Bar") || name.Contains("Counter") ||
                name.Contains("Progress") || name.Contains("Timer") || name.Contains("Objective"))
            {
                img.raycastTarget = false;
            }
        }

        // CanvasGroups e cores
        EnsurePanelSetup(_mainMenuPanel);
        EnsurePanelSetup(FindInCanvas(canvas, "Panel_Mecanicas"));
        EnsurePanelSetup(FindInCanvas(canvas, "Panel_Vitoria"));
        EnsurePanelSetup(FindInCanvas(canvas, "Panel_Derrota"));
    }

    private void EnsurePanelSetup(GameObject panel)
    {
        if (panel == null) return;
        var img = panel.GetComponent<Image>();
        if (img != null) img.color = new Color(0.05f, 0.05f, 0.15f, 1f);
        var cg = panel.GetComponent<CanvasGroup>();
        if (cg == null) cg = panel.AddComponent<CanvasGroup>();
        cg.interactable = true; cg.blocksRaycasts = true; cg.alpha = 1f;
        var rt = panel.GetComponent<RectTransform>();
        if (rt != null) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; }
    }
    private void InitializeMenuState()
    {
        // Ativa/desativa painéis
        if (_mainMenuPanel != null) { _mainMenuPanel.SetActive(true); _mainMenuPanel.transform.SetAsLastSibling(); }
        var canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            var mec = FindInCanvas(canvas, "Panel_Mecanicas");
            var vit = FindInCanvas(canvas, "Panel_Vitoria");
            var der = FindInCanvas(canvas, "Panel_Derrota");
            if (mec != null) mec.SetActive(false);
            if (vit != null) vit.SetActive(false);
            if (der != null) der.SetActive(false);
        }

        // Desativa controllers
        SetGameplayControllersActive(false);

        // Cursor livre
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        // Salva spawn se não salvo
        if (!_spawnSaved && _player != null)
        {
            _atriumSpawnPosition = _player.transform.position;
            _atriumSpawnRotation = _player.transform.rotation;
            _spawnSaved = true;
        }

        Debug.Log("[MainMenuController] Menu 100% automático inicializado");
    }

    private void SetGameplayControllersActive(bool active)
    {
        if (_playerController != null) _playerController.enabled = active;
        if (_playerInputs != null) _playerInputs.enabled = active;
        if (_chaserController != null) _chaserController.enabled = active;
    }
    private void RepositionPlayerAtAtrium()
    {
        if (_player == null) _player = GameObject.FindGameObjectWithTag("Player");
        if (_playerCC == null && _player != null) _playerCC = _player.GetComponent<CharacterController>();

        if (_player != null && _spawnSaved)
        {
            bool wasEnabled = false;
            if (_playerCC != null && _playerCC.enabled) { wasEnabled = true; _playerCC.enabled = false; }

            _player.transform.SetPositionAndRotation(_atriumSpawnPosition, _atriumSpawnRotation);

            if (_playerCC != null && wasEnabled) _playerCC.enabled = true;

            Debug.Log($"[MainMenuController] Player reposicionado no Átrio: {_atriumSpawnPosition}");
        }
        else
        {
            // Fallback: tenta encontrar chão do Átrio
            var chaoAtrio = GameObject.Find("Chao_Atrio");
            if (chaoAtrio != null)
            {
                var bounds = chaoAtrio.GetComponent<Renderer>()?.bounds ?? chaoAtrio.GetComponent<Collider>()?.bounds;
                if (bounds.HasValue)
                {
                    var pos = new Vector3(bounds.Value.center.x, bounds.Value.max.y + 0.1f, bounds.Value.center.z);
                    if (_playerCC != null) _playerCC.enabled = false;
                    _player.transform.SetPositionAndRotation(pos, Quaternion.identity);
                    if (_playerCC != null) _playerCC.enabled = true;
                }
            }
        }
    }
    public void StartGame()
    {
        Debug.Log("[MainMenuController] Iniciando jogo...");

        RepositionPlayerAtAtrium();

        // Esconde menus
        if (_mainMenuPanel != null) _mainMenuPanel.SetActive(false);
        var canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            var mec = FindInCanvas(canvas, "Panel_Mecanicas");
            var vit = FindInCanvas(canvas, "Panel_Vitoria");
            var der = FindInCanvas(canvas, "Panel_Derrota");
            if (mec != null) mec.SetActive(false);
            if (vit != null) vit.SetActive(false);
            if (der != null) der.SetActive(false);
        }

        // Ativa gameplay
        SetGameplayControllersActive(true);
        if (_playerInputs != null)
        {
            var field = _playerInputs.GetType().GetField("cursorLocked", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            if (field != null) field.SetValue(_playerInputs, true);
            var prop = _playerInputs.GetType().GetProperty("cursorLocked");
            if (prop != null && prop.CanWrite) prop.SetValue(_playerInputs, true);
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Inicia perseguição
        if (_chaserController != null)
        {
            var method = _chaserController.GetType().GetMethod("StartChase");
            if (method != null) method.Invoke(_chaserController, new object[] { chaseDuration });
            else
            {
                var field = _chaserController.GetType().GetField("chaseTime");
                if (field != null) field.SetValue(_chaserController, chaseDuration);
                var prop = _chaserController.GetType().GetProperty("ChaseTime");
                if (prop != null && prop.CanWrite) prop.SetValue(_chaserController, chaseDuration);
            }
        }

        Debug.Log("[MainMenuController] Jogo iniciado!");
    }

    public void ReturnToMainMenu()
    {
        Debug.Log("[MainMenuController] Retornando ao menu principal...");

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Usa o RestartGame do GameManager que faz o reset completo
        if (GameManager.Instance != null)
        {
            GameManager.Instance.RestartGame();
        }
        else
        {
            // Fallback caso GameManager não esteja disponível
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    public void OpenHowToPlay()
    {
        if (_mainMenuPanel != null) _mainMenuPanel.SetActive(false);
        var canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            var mec = FindInCanvas(canvas, "Panel_Mecanicas");
            if (mec != null) { mec.SetActive(true); mec.transform.SetAsLastSibling(); }
        }
    }

    public void CloseHowToPlay()
    {
        var canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            var mec = FindInCanvas(canvas, "Panel_Mecanicas");
            if (mec != null) mec.SetActive(false);
        }
        if (_mainMenuPanel != null) { _mainMenuPanel.SetActive(true); _mainMenuPanel.transform.SetAsLastSibling(); }
    }

    public void QuitGame()
    {
        Debug.Log("[MainMenuController] Saindo do jogo...");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnValidate()
    {
        if (chaseDuration <= 0f) chaseDuration = 60f;
    }
}