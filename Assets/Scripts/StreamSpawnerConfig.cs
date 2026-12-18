using UnityEngine;

[CreateAssetMenu(menuName = "Dao/Stream/Spawner Config")]
public sealed class StreamSpawnerConfig : ScriptableObject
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
    public float InnerRadius => _innerRadius;
    public float OuterRadius => _outerRadius;
    public float MinSpeed => _minSpeed;
    public float MaxSpeed => _maxSpeed;
}
