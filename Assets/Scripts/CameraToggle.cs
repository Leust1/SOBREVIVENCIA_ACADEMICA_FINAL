using UnityEngine;
using UnityEngine.InputSystem;
using StarterAssets;

/// <summary>
/// Alterna entre visão de primeira pessoa e terceira pessoa com a tecla C
/// </summary>
[RequireComponent(typeof(FirstPersonController))]
public class CameraToggle : MonoBehaviour
{
    [Header("Configuração de Câmara")]
    [Tooltip("Câmara principal do jogador")]
    public Camera playerCamera;
    
    [Tooltip("Root da câmara (PlayerCameraRoot)")]
    public Transform cameraRoot;
    
    [Tooltip("Distância da câmara em terceira pessoa")]
    public float thirdPersonDistance = 3f;
    
    [Tooltip("Altura da câmara em terceira pessoa")]
    public float thirdPersonHeight = 1.5f;
    
    [Tooltip("Suavização da transição")]
    public float transitionSpeed = 10f;

    [Header("Tecla de Alternância")]
    [Tooltip("Tecla para alternar (padrão: C)")]
    public Key toggleKey = Key.C;

    // Estado
    private bool _isFirstPerson = true;
    private Vector3 _firstPersonLocalPos;
    private Quaternion _firstPersonLocalRot;
    private Vector3 _targetLocalPos;
    private Quaternion _targetLocalRot;
    
    // Referências
    private FirstPersonController _fpsController;
    private StarterAssetsInputs _starterInputs;

    private void Awake()
    {
        _fpsController = GetComponent<FirstPersonController>();
        _starterInputs = GetComponent<StarterAssetsInputs>();

        // Encontra a câmara se não atribuída
        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>();
        
        if (cameraRoot == null && playerCamera != null)
            cameraRoot = playerCamera.transform.parent;

        // Guarda posição/rotação original (primeira pessoa)
        if (cameraRoot != null)
        {
            _firstPersonLocalPos = cameraRoot.localPosition;
            _firstPersonLocalRot = cameraRoot.localRotation;
        }

        // Posição inicial alvo
        _targetLocalPos = _firstPersonLocalPos;
        _targetLocalRot = _firstPersonLocalRot;
    }

    private void Update()
    {
        // Verifica tecla C usando o novo Input System
        if (Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame)
        {
            ToggleCamera();
            Debug.Log($"[CameraToggle] Modo: {(_isFirstPerson ? "1ª Pessoa" : "3ª Pessoa")}");
        }

        // Suaviza transição da câmara
        if (cameraRoot != null)
        {
            cameraRoot.localPosition = Vector3.Lerp(cameraRoot.localPosition, _targetLocalPos, Time.deltaTime * transitionSpeed);
            cameraRoot.localRotation = Quaternion.Slerp(cameraRoot.localRotation, _targetLocalRot, Time.deltaTime * transitionSpeed);
        }
    }

    private void ToggleCamera()
    {
        _isFirstPerson = !_isFirstPerson;

        if (_isFirstPerson)
        {
            // Volta para primeira pessoa
            _targetLocalPos = _firstPersonLocalPos;
            _targetLocalRot = _firstPersonLocalRot;
            
            // Reativa controlo de rato do FirstPersonController
            if (_fpsController != null)
            {
                _fpsController.enabled = true;
            }
            
            // Esconde o mesh do jogador (capsule) em primeira pessoa
            SetPlayerMeshVisible(false);
        }
        else
        {
            // Vai para terceira pessoa (atrás do jogador)
            _targetLocalPos = new Vector3(0, thirdPersonHeight, -thirdPersonDistance);
            _targetLocalRot = Quaternion.Euler(15f, 0f, 0f); // Olha ligeiramente para baixo
            
            // Em 3ª pessoa, o FirstPersonController controla a rotação do CORPO (via mouse)
            // mas a posição/rotação da CÂMARA é controlada por este script (Lerp)
            if (_fpsController != null)
            {
                _fpsController.enabled = true; // Mantém ativo para movimento do corpo
            }
            
            // Mostra o mesh do jogador em terceira pessoa
            SetPlayerMeshVisible(true);
        }
    }

    private void SetPlayerMeshVisible(bool visible)
    {
        // Procura o mesh do capsule (filho "Capsule")
        var capsule = transform.Find("Capsule");
        if (capsule != null)
        {
            var renderer = capsule.GetComponent<Renderer>();
            if (renderer != null)
                renderer.enabled = visible;
            
            // Também esconde/mostra colliders se necessário
            var collider = capsule.GetComponent<Collider>();
            if (collider != null)
                collider.enabled = visible;
        }
    }

    /// <summary>
    /// Força modo primeira pessoa
    /// </summary>
    public void SetFirstPerson()
    {
        if (!_isFirstPerson) ToggleCamera();
    }

    /// <summary>
    /// Força modo terceira pessoa
    /// </summary>
    public void SetThirdPerson()
    {
        if (_isFirstPerson) ToggleCamera();
    }
}