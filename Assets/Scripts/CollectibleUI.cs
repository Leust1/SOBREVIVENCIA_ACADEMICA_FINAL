using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

/// <summary>
/// UI simples para mostrar progresso dos colecionáveis
/// Usa apenas UnityEngine.UI.Text (sem dependência do TextMeshPro)
/// </summary>
public class CollectibleUI : MonoBehaviour
{
    [Header("UI Elements (Unity UI Text)")]
    public Text counterText;
    public Text completeText;

    [Header("UI Elements (Common)")]
    public Slider progressBar;
    public GameObject completePanel;

    [Header("Formatação")]
    public string counterFormat = "Itens: {0}/{1}";
    public string completeMessage = "Porta desbloqueada!";

    private CollectibleManager _manager;

    private void Start()
    {
        _manager = CollectibleManager.Instance;

        if (_manager != null)
        {
            _manager.OnItemCollected.AddListener(UpdateUI);
            _manager.OnAllCollected.AddListener(ShowComplete);
            UpdateUI(_manager.CollectedCount, _manager.RequiredCount);
        }

        if (completePanel != null)
            completePanel.SetActive(false);
    }

    private void UpdateUI(int current, int total)
    {
        string text = string.Format(counterFormat, current, total);

        if (counterText != null)
            counterText.text = text;

        if (progressBar != null)
            progressBar.value = (float)current / total;
    }

    private void ShowComplete()
    {
        if (completePanel != null)
            completePanel.SetActive(true);

        if (completeText != null)
            completeText.text = completeMessage;

        if (counterText != null)
            counterText.text = string.Format(counterFormat, _manager.RequiredCount, _manager.RequiredCount);

        if (progressBar != null)
            progressBar.value = 1f;
    }

    private void OnDestroy()
    {
        if (_manager != null)
        {
            _manager.OnItemCollected.RemoveListener(UpdateUI);
            _manager.OnAllCollected.RemoveListener(ShowComplete);
        }
    }
}
