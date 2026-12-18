using Unity.Mathematics;
using UnityEngine;

/// <summary>
/// Spawns the initial particle cloud for the stream experiment.
/// </summary>
public sealed class StreamParticleSpawner : MonoBehaviour
{
    [SerializeField] StreamSpawnerConfig _config;

    public int ParticleCount => _config != null ? _config.ParticleCount : 0;

    public void Build(StreamParticleManager particleManager)
    {
        if (_config == null)
        {
            Debug.LogError("[StreamParticleSpawner] Missing StreamSpawnerConfig.");
            return;
        }

        int count = _config.ParticleCount;
        float innerRadius = _config.InnerRadius;
        float outerRadius = _config.OuterRadius;
        float minSpeed = _config.MinSpeed;
        float maxSpeed = _config.MaxSpeed;

        for (int i = 0; i < count; i++)
        {
            float angle = UnityEngine.Random.value * 2f * Mathf.PI;
            float radius = Mathf.Lerp(innerRadius, outerRadius, UnityEngine.Random.value);
            float2 position = new float2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);

            float direction = UnityEngine.Random.value * 2f * Mathf.PI;
            float speed = Mathf.Lerp(minSpeed, maxSpeed, UnityEngine.Random.value);
            float2 velocity = new float2(Mathf.Cos(direction), Mathf.Sin(direction)) * speed;

            byte element = (byte)UnityEngine.Random.Range(0, StreamParticleData.ElementCount);
            particleManager.Spawn(i, position, velocity, element);
        }
    }
}
