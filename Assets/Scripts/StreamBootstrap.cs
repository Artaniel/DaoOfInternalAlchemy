using UnityEngine;

/// <summary>
/// Single entry point for the stream experiment scene.
/// Owns initialization order and per-frame order.
/// </summary>
public sealed class StreamBootstrap : MonoBehaviour
{
    [SerializeField] StreamParticleManager _particleManager;
    [SerializeField] StreamParticleSpawner _particleSpawner;
    [SerializeField] StreamParticleRenderer _particleRenderer;
    [SerializeField] StreamInput _streamInput;
    [SerializeField] StreamPhysicsConfig _physicsConfig;

    void Awake()
    {
        Initialize();
    }

    void Update()
    {
        _streamInput.Tick();
        _particleManager.Tick(Time.deltaTime);
        _particleRenderer.Render();
    }

    void Initialize()
    {
        _particleManager.Initialize(_particleSpawner.ParticleCount, _physicsConfig);
        _particleSpawner.Build(_particleManager);
        _particleRenderer.Initialize(_particleManager);
        _streamInput.Initialize(_particleManager);

        Debug.Log("[StreamBootstrap] Stream scene initialized.");
    }
}
