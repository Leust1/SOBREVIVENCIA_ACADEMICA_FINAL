using UnityEngine;

/// <summary>
/// Pickup simples de vida para o jogador
/// </summary>
public class HealthPickup : MonoBehaviour
{
    public float healAmount = 30f;
    public float respawnTime = 30f;
    public ParticleSystem healEffect;

    private bool _isActive = true;
    private Renderer _renderer;
    private Collider _collider;

    private void Awake()
    {
        _renderer = GetComponent<Renderer>();
        _collider = GetComponent<Collider>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!_isActive) return;
        
        var playerHealth = other.GetComponent<PlayerHealth>();
        if (playerHealth == null)
            playerHealth = other.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null)
        {
            playerHealth.Heal(healAmount);
            
            if (healEffect != null)
                Instantiate(healEffect, transform.position, Quaternion.identity);
            
            _isActive = false;
            if (_renderer != null) _renderer.enabled = false;
            if (_collider != null) _collider.enabled = false;
            
            Invoke(nameof(Respawn), respawnTime);
        }
    }

    private void Respawn()
    {
        _isActive = true;
        if (_renderer != null) _renderer.enabled = true;
        if (_collider != null) _collider.enabled = true;
    }
}