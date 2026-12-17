using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

/// <summary>
/// Owns stream particles and advances a simple sticky-channel simulation.
/// </summary>
public sealed class StreamParticleManager : MonoBehaviour
{
    [Tooltip("World half-size used for wrapping free particles.")]
    [SerializeField] float _worldHalfSize = 5f;
    [Tooltip("Maximum speed for free particles, in world units per second.")]
    [SerializeField] float _freeSpeedLimit = 2f;
    [Tooltip("Drag applied to free particles, 1/s.")]
    [SerializeField] float _freeDrag = 0.2f;

    NativeArray<StreamParticleData> _particles;
    StreamChannel _channel;

    public bool IsInitialized { get; private set; }
    public int Capacity => _particles.Length;
    public NativeArray<StreamParticleData> Particles => _particles;
    public int ActiveCount;
    public float WorldHalfSize => _worldHalfSize;

    public void Initialize(int capacity, StreamChannel channel)
    {
        if (IsInitialized && _particles.IsCreated)
        {
            return;
        }

        _channel = channel;
        _particles = new NativeArray<StreamParticleData>(capacity, Allocator.Persistent, NativeArrayOptions.ClearMemory);
        ActiveCount = 0;
        IsInitialized = true;

        Debug.Log($"[StreamParticleManager] Initialized {capacity} particles.");
    }

    public void Tick(float deltaTime)
    {
        if (!IsInitialized || !_particles.IsCreated)
        {
            return;
        }

        float delta = math.min(deltaTime, 0.05f);
        if (delta <= 0f)
        {
            return;
        }

        for (int i = 0; i < ActiveCount; i++)
        {
            StreamParticleData particle = _particles[i];
            if (particle.StreamId >= 0)
            {
                UpdateCaptured(ref particle, delta);
            }
            else
            {
                UpdateFree(ref particle, delta);
            }

            _particles[i] = particle;
        }
    }

    void UpdateFree(ref StreamParticleData particle, float delta)
    {
        float dragFactor = math.exp(-_freeDrag * delta);
        particle.Velocity *= dragFactor;
        particle.Velocity = LimitSpeed(particle.Velocity, _freeSpeedLimit);
        particle.Position += particle.Velocity * delta;
        particle.Position = Wrap(particle.Position);

        TryCapture(ref particle);
    }

    void TryCapture(ref StreamParticleData particle)
    {
        if (_channel == null)
        {
            return;
        }

        _channel.Project(particle.Position, out float t, out float offset);
        if (t < 0f || t > 1f)
        {
            return;
        }

        float radius = _channel.Radius;
        if (math.abs(offset) > radius)
        {
            return;
        }

        particle.StreamId = 0;
        particle.T = t;
        particle.Offset = offset;
        particle.Position = _channel.Evaluate(particle.T, particle.Offset);
    }

    void UpdateCaptured(ref StreamParticleData particle, float delta)
    {
        if (_channel == null)
        {
            Release(ref particle);
            return;
        }

        float length = _channel.Length;
        if (length <= 1e-5f)
        {
            Release(ref particle);
            return;
        }

        float2 direction = _channel.Direction;
        float2 normal = _channel.Normal;

        float tangentialVelocity = math.dot(particle.Velocity, direction);
        float lateralVelocity = math.dot(particle.Velocity, normal);

        // Flow gently nudges tangential speed toward the channel target, without overwriting it.
        float flowBlend = 1f - math.exp(-_channel.FlowInfluence * delta);
        tangentialVelocity = math.lerp(tangentialVelocity, _channel.FlowSpeed, flowBlend);

        // Soft wall near corridor edges, dead zone in the middle so particles can float inside.
        float radius = _channel.Radius;
        float deadZone = radius * 0.4f;
        float absOffset = math.abs(particle.Offset);
        float pull = 0f;
        if (absOffset > deadZone)
        {
            float sign = particle.Offset > 0f ? 1f : -1f;
            float penetration = (absOffset - deadZone) / math.max(radius - deadZone, 0.001f);
            pull = -sign * penetration * _channel.PullStrength;
        }

        lateralVelocity += pull * delta;
        lateralVelocity *= math.exp(-_channel.LateralDamping * delta);

        particle.Offset += lateralVelocity * delta;
        particle.T += (tangentialVelocity * delta) / length;

        if (_channel.Loop)
        {
            if (particle.T > 1f)
            {
                particle.T -= math.floor(particle.T);
            }
            else if (particle.T < 0f)
            {
                particle.T -= math.floor(particle.T);
            }
        }
        else if (particle.T < 0f || particle.T > 1f)
        {
            particle.Velocity = direction * tangentialVelocity + normal * lateralVelocity;
            Release(ref particle);
            return;
        }

        float releaseRadius = _channel.ReleaseRadius;
        if (math.abs(particle.Offset) > releaseRadius)
        {
            particle.Velocity = direction * tangentialVelocity + normal * lateralVelocity;
            Release(ref particle);
            return;
        }

        particle.Position = _channel.Evaluate(particle.T, particle.Offset);
        particle.Velocity = direction * tangentialVelocity + normal * lateralVelocity;
    }

    void Release(ref StreamParticleData particle)
    {
        particle.StreamId = -1;
    }

    internal void Spawn(int index, float2 position, float2 velocity, byte element)
    {
        _particles[index] = new StreamParticleData
        {
            Position = position,
            Velocity = velocity,
            T = 0f,
            Offset = 0f,
            Element = element,
            StreamId = -1,
        };

        ActiveCount++;
    }

    float2 LimitSpeed(float2 velocity, float maxSpeed)
    {
        float speedSquared = math.lengthsq(velocity);
        if (speedSquared <= maxSpeed * maxSpeed)
        {
            return velocity;
        }

        return velocity * (maxSpeed / math.sqrt(speedSquared));
    }

    float2 Wrap(float2 position)
    {
        return new float2(WrapCoordinate(position.x), WrapCoordinate(position.y));
    }

    float WrapCoordinate(float value)
    {
        float size = _worldHalfSize * 2f;
        float wrapped = (value + _worldHalfSize) % size;
        if (wrapped < 0f)
        {
            wrapped += size;
        }

        return wrapped - _worldHalfSize;
    }

    void OnDestroy()
    {
        if (_particles.IsCreated)
        {
            _particles.Dispose();
        }

        IsInitialized = false;
    }
}
