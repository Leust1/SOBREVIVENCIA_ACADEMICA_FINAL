using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Gerencia o menu principal e tutorial
/// </summary>
public class MainMenuManager : MonoBehaviour
{
    [Header("Panels")]
    [Tooltip("Painel do menu principal")]
    public GameObject mainMenuPanel;
    
    [Tooltip("Painel do tutorial")]
    public GameObject tutorialPanel;
    
    [Tooltip("Painel de configurações (opcional)")]
    public GameObject settingsPanel;
    
    [Tooltip("Painel de créditos (opcional)")]
    public GameObject creditsPanel;

    [Header("Menu Buttons")]
    public Button playButton;
    public Button tutorialButton;
    public Button settingsButton;
    public Button creditsButton;
    public Button quitButton;

    [Header("Tutorial Buttons")]
    public Button tutorialBackButton;
    public Button tutorialNextButton;
    public Button tutorialPrevButton;

    [Header("Tutorial Content")]
    public GameObject[] tutorialPages; // Cada página do tutorial
    public TextMeshProUGUI tutorialPageCounter; // "1/5"
    public Image[] tutorialImages; // Imagens opcionais por página

    [Header("Audio")]
    public AudioClip clickSound;
    public AudioClip hoverSound;
    private AudioSource _audioSource;

    private int _currentTutorialPage = 0;

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null)
            _audioSource = gameObject.AddComponent<AudioSource>();
        
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;
    }

    private void Start()
    {
        ShowMainMenu();
        SetupButtons();
    }

    private void SetupButtons()
    {
        playButton?.onClick.AddListener(() => { PlayClickSound(); StartGame(); });
        tutorialButton?.onClick.AddListener(() => { PlayClickSound(); ShowTutorial(); });
        settingsButton?.onClick.AddListener(() => { PlayClickSound(); ShowSettings(); });
        creditsButton?.onClick.AddListener(() => { PlayClickSound(); ShowCredits(); });
        quitButton?.onClick.AddListener(() => { PlayClickSound(); QuitGame(); });

        tutorialBackButton?.onClick.AddListener(() => { PlayClickSound(); ShowMainMenu(); });
        tutorialNextButton?.onClick.AddListener(() => { PlayClickSound(); NextTutorialPage(); });
        tutorialPrevButton?.onClick.AddListener(() => { PlayClickSound(); PreviousTutorialPage(); });
    }

    private void PlayClickSound()
    {
        if (_audioSource != null && clickSound != null)
            _audioSource.PlayOneShot(clickSound);
    }

    // === MENU NAVIGATION ===

    public void ShowMainMenu()
    {
        SetPanelActive(mainMenuPanel, true);
        SetPanelActive(tutorialPanel, false);
        SetPanelActive(settingsPanel, false);
        SetPanelActive(creditsPanel, false);
    }

    public void ShowTutorial()
    {
        SetPanelActive(mainMenuPanel, false);
        SetPanelActive(tutorialPanel, true);
        SetPanelActive(settingsPanel, false);
        SetPanelActive(creditsPanel, false);
        
        _currentTutorialPage = 0;
        UpdateTutorialPage();
    }

    public void ShowSettings()
    {
        SetPanelActive(mainMenuPanel, false);
        SetPanelActive(tutorialPanel, false);
        SetPanelActive(settingsPanel, true);
        SetPanelActive(creditsPanel, false);
    }

    public void ShowCredits()
    {
        SetPanelActive(mainMenuPanel, false);
        SetPanelActive(tutorialPanel, false);
        SetPanelActive(settingsPanel, false);
        SetPanelActive(creditsPanel, true);
    }

    private void SetPanelActive(GameObject panel, bool active)
    {
        if (panel != null)
            panel.SetActive(active);
    }

    // === TUTORIAL NAVIGATION ===

    public void NextTutorialPage()
    {
        if (tutorialPages == null || tutorialPages.Length == 0) return;
        
        _currentTutorialPage = Mathf.Min(_currentTutorialPage + 1, tutorialPages.Length - 1);
        UpdateTutorialPage();
    }

    public void PreviousTutorialPage()
    {
        if (tutorialPages == null || tutorialPages.Length == 0) return;
        
        _currentTutorialPage = Mathf.Max(_currentTutorialPage - 1, 0);
        UpdateTutorialPage();
    }

    private void UpdateTutorialPage()
    {
        if (tutorialPages == null || tutorialPages.Length == 0) return;

        for (int i = 0; i < tutorialPages.Length; i++)
        {
            if (tutorialPages[i] != null)
                tutorialPages[i].SetActive(i == _currentTutorialPage);
        }

        if (tutorialPageCounter != null)
        {
            tutorialPageCounter.text = $"{_currentTutorialPage + 1} / {tutorialPages.Length}";
        }

        if (tutorialPrevButton != null)
            tutorialPrevButton.interactable = _currentTutorialPage > 0;
        
        if (tutorialNextButton != null)
            tutorialNextButton.interactable = _currentTutorialPage < tutorialPages.Length - 1;
    }

    // === GAME ACTIONS ===

    public void StartGame()
    {
        SceneManager.LoadScene("SampleScene");
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public static void LoadMainMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
}