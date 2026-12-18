using System.Collections.Generic;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

/// <summary>
/// Owns stream particles and advances a simple sticky-channel simulation.
/// </summary>
public sealed class StreamParticleManager : MonoBehaviour
{
    readonly List<StreamChannel> _channels = new List<StreamChannel>(16);
    readonly List<int> _emptyCell = new List<int>(0);

    NativeArray<StreamParticleData> _particles;
    List<int>[] _spatialCells;
    int _gridWidth;
    int _gridHeight;
    float _gridCellSize;
    float _gridWorldHalfSize;
    float _gridChannelRadius;
    bool _spatialDirty = true;
    StreamPhysicsConfig _config;

    public bool IsInitialized { get; private set; }
    public int Capacity => _particles.Length;
    public NativeArray<StreamParticleData> Particles => _particles;
    public int ActiveCount;
    public float WorldHalfSize => _config.WorldHalfSize;
    public int ChannelCount => _channels.Count;

    public void Initialize(int capacity, StreamPhysicsConfig config)
    {
        if (IsInitialized && _particles.IsCreated)
        {
            return;
        }

        _config = config;
        _particles = new NativeArray<StreamParticleData>(capacity, Allocator.Persistent, NativeArrayOptions.ClearMemory);
        ActiveCount = 0;
        IsInitialized = _config != null;

        if (_config == null)
        {
            Debug.LogError("[StreamParticleManager] Missing StreamPhysicsConfig.");
            return;
        }

        Debug.Log($"[StreamParticleManager] Initialized {capacity} particles.");
    }

    public void AddChannel(StreamChannel channel)
    {
        if (channel == null || !channel.IsValid)
        {
            return;
        }

        _channels.Add(channel);
        _spatialDirty = true;
    }

    public void ClearChannels()
    {
        _channels.Clear();
        _spatialCells = null;
        _spatialDirty = true;

        if (!_particles.IsCreated)
        {
            return;
        }

        for (int i = 0; i < ActiveCount; i++)
        {
            StreamParticleData particle = _particles[i];
            if (particle.StreamId >= 0)
            {
                particle.StreamId = -1;
                _particles[i] = particle;
            }
        }
    }

    public void Tick(float deltaTime)
    {
        if (!IsInitialized || !_particles.IsCreated || _config == null)
        {
            return;
        }

        float delta = math.min(deltaTime, 0.05f);
        if (delta <= 0f)
        {
            return;
        }

        EnsureSpatialIndex();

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
        if (particle.CaptureCooldown > 0f)
        {
            particle.CaptureCooldown -= delta;
        }

        float minDriftSpeed = _config.MinDriftSpeed;
        float speed = math.length(particle.Velocity);
        if (speed > minDriftSpeed)
        {
            float dampedSpeed = speed * math.exp(-_config.FreeDrag * delta);
            if (dampedSpeed < minDriftSpeed)
            {
                dampedSpeed = minDriftSpeed;
            }

            particle.Velocity *= dampedSpeed / speed;
        }

        particle.Velocity = LimitSpeed(particle.Velocity, _config.FreeSpeedLimit);
        particle.Position += particle.Velocity * delta;
        particle.Position = Wrap(particle.Position);

        TryCapture(ref particle);
    }

    void TryCapture(ref StreamParticleData particle)
    {
        if (particle.CaptureCooldown > 0f || _channels.Count == 0)
        {
            return;
        }

        List<int> candidates = GetCell(particle.Position);
        if (candidates == null || candidates.Count == 0)
        {
            return;
        }

        int bestChannel = -1;
        int bestSegment = -1;
        float bestT = 0f;
        float bestOffset = 0f;
        float bestScore = float.MaxValue;

        for (int c = 0; c < candidates.Count; c++)
        {
            int packed = candidates[c];
            int channelIndex = packed >> 16;
            int segmentIndex = packed & 0xFFFF;

            if (channelIndex < 0 || channelIndex >= _channels.Count)
            {
                continue;
            }

            StreamChannel channel = _channels[channelIndex];
            if (segmentIndex < 0 || segmentIndex >= channel.SegmentCount)
            {
                continue;
            }

            channel.ProjectSegment(particle.Position, segmentIndex, out float segmentT, out float offset, out float distance);
            if (distance > channel.Radius)
            {
                continue;
            }

            // Do not capture near channel ends to avoid snap-back/re-capture artifacts.
            float endMargin = channel.EndCaptureMargin;
            float arcLength = channel.GetArcLength(segmentIndex, segmentT);
            if (arcLength < endMargin || arcLength > channel.TotalLength - endMargin)
            {
                continue;
            }

            float score = distance / math.max(channel.Radius, 0.001f);
            if (score < bestScore)
            {
                bestScore = score;
                bestChannel = channelIndex;
                bestSegment = segmentIndex;
                bestT = segmentT;
                bestOffset = offset;
            }
        }

        if (bestChannel < 0)
        {
            return;
        }

        // Capture by reference only: keep world position/velocity, no teleport.
        particle.StreamId = (sbyte)bestChannel;
        particle.SegmentIndex = bestSegment;
        particle.SegmentT = bestT;
        particle.Offset = bestOffset;
    }

    void EnsureSpatialIndex()
    {
        float cellSize = math.max(0.1f, _config.SpatialCellSize);
        float worldHalfSize = _config.WorldHalfSize;
        float channelRadius = _channels.Count > 0 ? _channels[0].Radius : 0f;
        bool configChanged = math.abs(cellSize - _gridCellSize) > 0.0001f
            || math.abs(worldHalfSize - _gridWorldHalfSize) > 0.0001f
            || math.abs(channelRadius - _gridChannelRadius) > 0.0001f;
        if (!_spatialDirty && !configChanged)
        {
            return;
        }

        _spatialDirty = false;
        _gridCellSize = cellSize;
        _gridWorldHalfSize = worldHalfSize;
        _gridChannelRadius = channelRadius;
        _gridWidth = math.max(1, (int)math.ceil((worldHalfSize * 2f) / _gridCellSize));
        _gridHeight = _gridWidth;

        int cellCount = _gridWidth * _gridHeight;
        _spatialCells = new List<int>[cellCount];
        for (int i = 0; i < cellCount; i++)
        {
            _spatialCells[i] = null;
        }

        for (int channelIndex = 0; channelIndex < _channels.Count; channelIndex++)
        {
            StreamChannel channel = _channels[channelIndex];
            for (int segmentIndex = 0; segmentIndex < channel.SegmentCount; segmentIndex++)
            {
                AddSegmentToGrid(channelIndex, segmentIndex, channel);
            }
        }
    }

    void AddSegmentToGrid(int channelIndex, int segmentIndex, StreamChannel channel)
    {
        // Use segment endpoints expanded by radius.
        if (!channel.Evaluate(segmentIndex, 0f, out float2 a, out _, out _))
        {
            return;
        }

        if (!channel.Evaluate(segmentIndex, 1f, out float2 b, out _, out _))
        {
            return;
        }

        float radius = channel.Radius;
        float2 min = math.min(a, b) - new float2(radius, radius);
        float2 max = math.max(a, b) + new float2(radius, radius);

        int minX = WorldToCell(min.x);
        int maxX = WorldToCell(max.x);
        int minY = WorldToCell(min.y);
        int maxY = WorldToCell(max.y);

        int packed = (channelIndex << 16) | (segmentIndex & 0xFFFF);
        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                int cellIndex = y * _gridWidth + x;
                List<int> cell = _spatialCells[cellIndex];
                if (cell == null)
                {
                    cell = new List<int>(4);
                    _spatialCells[cellIndex] = cell;
                }

                cell.Add(packed);
            }
        }
    }

    List<int> GetCell(float2 position)
    {
        if (_spatialCells == null)
        {
            return _emptyCell;
        }

        int x = WorldToCell(position.x);
        int y = WorldToCell(position.y);
        if (x < 0 || x >= _gridWidth || y < 0 || y >= _gridHeight)
        {
            return _emptyCell;
        }

        return _spatialCells[y * _gridWidth + x] ?? _emptyCell;
    }

    int WorldToCell(float value)
    {
        float normalized = (value + _gridWorldHalfSize) / _gridCellSize;
        int cell = (int)math.floor(normalized);
        return math.clamp(cell, 0, _gridWidth - 1);
    }

    void UpdateCaptured(ref StreamParticleData particle, float delta)
    {
        int channelIndex = particle.StreamId;
        if (channelIndex < 0 || channelIndex >= _channels.Count)
        {
            Release(ref particle);
            return;
        }

        StreamChannel channel = _channels[channelIndex];
        if (!channel.IsValid)
        {
            Release(ref particle);
            return;
        }

        if (!ProjectLocal(channel, particle.Position, particle.SegmentIndex, out int segmentIndex, out float segmentT, out float offset, out float distance))
        {
            Release(ref particle);
            return;
        }

        float endMargin = channel.EndCaptureMargin;
        float arcLength = channel.GetArcLength(segmentIndex, segmentT);
        if (endMargin > 0f && (arcLength < endMargin || arcLength > channel.TotalLength - endMargin))
        {
            Release(ref particle);
            return;
        }

        float releaseRadius = channel.ReleaseRadius;
        if (distance > releaseRadius)
        {
            Release(ref particle);
            return;
        }

        if (!channel.Evaluate(segmentIndex, segmentT, out _, out float2 direction, out float2 normal))
        {
            Release(ref particle);
            return;
        }

        float tangentialVelocity = math.dot(particle.Velocity, direction);
        float lateralVelocity = math.dot(particle.Velocity, normal);

        float flowBlend = 1f - math.exp(-channel.FlowInfluence * delta);
        tangentialVelocity = math.lerp(tangentialVelocity, channel.FlowSpeed, flowBlend);

        float radius = channel.Radius;
        float deadZone = radius * 0.4f;
        float absOffset = math.abs(offset);
        float pull = 0f;
        if (absOffset > deadZone)
        {
            float sign = offset > 0f ? 1f : -1f;
            float penetration = (absOffset - deadZone) / math.max(radius - deadZone, 0.001f);
            pull = -sign * penetration * channel.PullStrength;
        }

        lateralVelocity += pull * delta;
        lateralVelocity *= math.exp(-channel.LateralDamping * delta);

        particle.Velocity = direction * tangentialVelocity + normal * lateralVelocity;
        particle.Position += particle.Velocity * delta;

        float2 wrappedPosition = Wrap(particle.Position);
        bool wrapped = math.lengthsq(wrappedPosition - particle.Position) > 0.0001f;
        particle.Position = wrappedPosition;

        particle.SegmentIndex = segmentIndex;
        particle.SegmentT = segmentT;
        particle.Offset = offset;

        if (wrapped)
        {
            // Boundary crossing breaks channel ownership; release and let normal wrapping rules apply.
            Release(ref particle);
        }
    }

    bool ProjectLocal(StreamChannel channel, float2 position, int hintSegmentIndex, out int bestSegmentIndex, out float bestSegmentT, out float bestOffset, out float bestDistance)
    {
        bestSegmentIndex = -1;
        bestSegmentT = 0f;
        bestOffset = 0f;
        bestDistance = float.MaxValue;

        int min = math.max(0, hintSegmentIndex - 2);
        int max = math.min(channel.SegmentCount - 1, hintSegmentIndex + 2);
        for (int i = min; i <= max; i++)
        {
            channel.ProjectSegment(position, i, out float t, out float offset, out float distance);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestSegmentIndex = i;
                bestSegmentT = t;
                bestOffset = offset;
            }
        }

        if (bestSegmentIndex >= 0)
        {
            return true;
        }

        return channel.Project(position, out bestSegmentIndex, out bestSegmentT, out bestOffset, out bestDistance);
    }

    void Release(ref StreamParticleData particle)
    {
        particle.StreamId = -1;
        particle.CaptureCooldown = 0.25f;
    }

    internal void Spawn(int index, float2 position, float2 velocity, byte element)
    {
        _particles[index] = new StreamParticleData
        {
            Position = position,
            Velocity = velocity,
            SegmentT = 0f,
            Offset = 0f,
            SegmentIndex = 0,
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
        float worldHalfSize = _config.WorldHalfSize;
        float size = worldHalfSize * 2f;
        float wrapped = (value + worldHalfSize) % size;
        if (wrapped < 0f)
        {
            wrapped += size;
        }

        return wrapped - worldHalfSize;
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
