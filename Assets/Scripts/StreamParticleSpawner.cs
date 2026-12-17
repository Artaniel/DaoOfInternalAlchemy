using Unity.Mathematics;
using UnityEngine;

/// <summary>
/// Spawns the initial particle cloud for the stream experiment.
/// </summary>
public sealed class StreamParticleSpawner : MonoBehaviour
{
    [Tooltip("Number of particles to spawn. Must fit the manager capacity.")]
    [SerializeField] int _particleCount = 10000;
    [Tooltip("Inner radius of the spawn ring, in world units.")]
    [SerializeField] float _innerRadius = 1.5f;
    [Tooltip("Outer radius of the spawn ring, in world units.")]
    [SerializeField] float _outerRadius = 4.5f;
    [Tooltip("Minimum initial speed, in world units per second.")]
    [SerializeField] float _minSpeed = 0.1f;
    [Tooltip("Maximum initial speed, in world units per second.")]
    [SerializeField] float _maxSpeed = 0.6f;

    public int ParticleCount => _particleCount;

    public void Build(StreamParticleManager particleManager)
    {
        for (int i = 0; i < _particleCount; i++)
        {
            float angle = UnityEngine.Random.value * 2f * Mathf.PI;
            float radius = Mathf.Lerp(_innerRadius, _outerRadius, UnityEngine.Random.value);
            float2 position = new float2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);

            float direction = UnityEngine.Random.value * 2f * Mathf.PI;
            float speed = Mathf.Lerp(_minSpeed, _maxSpeed, UnityEngine.Random.value);
            float2 velocity = new float2(Mathf.Cos(direction), Mathf.Sin(direction)) * speed;

            byte element = (byte)UnityEngine.Random.Range(0, StreamParticleData.ElementCount);
            particleManager.Spawn(i, position, velocity, element);
        }
    }
}
