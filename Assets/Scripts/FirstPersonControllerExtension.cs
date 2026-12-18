using UnityEngine;
using StarterAssets;

/// <summary>
/// Extensão para o FirstPersonController adicionar velocidade externa (knockback, etc.)
/// Adicione este script no mesmo GameObject do FirstPersonController
/// </summary>
[RequireComponent(typeof(FirstPersonController))]
[RequireComponent(typeof(CharacterController))]
public class FirstPersonControllerExtension : MonoBehaviour
{
    private FirstPersonController _fpsController;
    private CharacterController _characterController;
    private Vector3 _externalVelocity;
    private float _externalVelocityDecay = 10f;

    private void Awake()
    {
        _fpsController = GetComponent<FirstPersonController>();
        _characterController = GetComponent<CharacterController>();
    }

    private void Update()
    {
        // Aplica velocidade externa e decai
        if (_externalVelocity.magnitude > 0.01f)
        {
            _characterController.Move(_externalVelocity * Time.deltaTime);
            _externalVelocity = Vector3.Lerp(_externalVelocity, Vector3.zero, Time.deltaTime * _externalVelocityDecay);
        }
    }

    /// <summary>
    /// Adiciona velocidade externa (knockback, impulso, etc.)
    /// </summary>
    public void AddExternalVelocity(Vector3 velocity)
    {
        _externalVelocity += velocity;
    }

    /// <summary>
    /// Define velocidade externa diretamente
    /// </summary>
    public void SetExternalVelocity(Vector3 velocity)
    {
        _externalVelocity = velocity;
    }

    /// <summary>
    /// Para toda velocidade externa
    /// </summary>
    public void StopExternalVelocity()
    {
        _externalVelocity = Vector3.zero;
    }

    public Vector3 ExternalVelocity => _externalVelocity;
}