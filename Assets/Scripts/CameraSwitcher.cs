using UnityEngine;
using StarterAssets;

/// <summary>
/// Configura a câmara de 1ª pessoa (apenas mantém referências)
/// Não alterna mais para 3ª pessoa
/// </summary>
[RequireComponent(typeof(FirstPersonController))]
public class CameraSwitcher : MonoBehaviour
{
    [Header("Câmara")]
    [Tooltip("Câmara de 1ª pessoa (Main Camera)")]
    public Camera firstPersonCamera;
    
    [Tooltip("Root da câmara para posicionamento (PlayerCameraRoot)")]
    public Transform cameraRoot;

    // Referências
    private FirstPersonController _fpsController;
    private StarterAssetsInputs _starterInputs;
    private AudioListener _firstPersonAudioListener;

    private void Awake()
    {
        _fpsController = GetComponent<FirstPersonController>();
        _starterInputs = GetComponent<StarterAssetsInputs>();

        // Encontra câmara se não atribuída
        if (firstPersonCamera == null)
            firstPersonCamera = GetComponentInChildren<Camera>();
        
        if (cameraRoot == null && firstPersonCamera != null)
            cameraRoot = firstPersonCamera.transform.parent;
        
        // Obtém AudioListener
        if (firstPersonCamera != null)
            _firstPersonAudioListener = firstPersonCamera.GetComponent<AudioListener>();

        // Configura estado inicial
        SetupFirstPerson();
        
        Debug.Log("[CameraSwitcher] Inicializado - 1ª Pessoa ativa (fixa)");
    }

    private void SetupFirstPerson()
    {
        if (firstPersonCamera == null) return;
        
        // Ativa a câmara de 1ª pessoa
        firstPersonCamera.enabled = true;
        
        if (_firstPersonAudioListener != null)
            _firstPersonAudioListener.enabled = true;
        
        // Posiciona câmara no local zerado
        if (cameraRoot != null)
        {
            cameraRoot.localPosition = Vector3.zero;
            // NÃO mexer na rotação - FirstPersonController gerencia via CinemachineCameraTarget
        }
        
        // Mostra mesh do jogador (boneco verde)
        SetPlayerMeshVisible(true);
    }

    private void SetPlayerMeshVisible(bool visible)
    {
        var capsule = transform.Find("Capsule");
        if (capsule != null)
        {
            var renderer = capsule.GetComponent<Renderer>();
            if (renderer != null)
                renderer.enabled = visible;
            
            var collider = capsule.GetComponent<Collider>();
            if (collider != null)
                collider.enabled = visible;
        }
    }
}