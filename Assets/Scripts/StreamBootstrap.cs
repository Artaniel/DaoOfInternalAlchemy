using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Single entry point for the stream experiment scene.
/// Owns initialization order, per-frame order, and drawing input.
/// </summary>
public sealed class StreamBootstrap : MonoBehaviour
{
    [SerializeField] StreamParticleManager _particleManager;
    [SerializeField] StreamParticleSpawner _particleSpawner;
    [SerializeField] StreamParticleRenderer _particleRenderer;
    [SerializeField] Camera _camera;

    [Header("Drawing")]
    [Tooltip("Minimum world distance between recorded points while drawing.")]
    [SerializeField] float _minPointDistance = 0.15f;
    [Tooltip("Channel corridor radius in world units.")]
    [SerializeField] float _channelRadius = 0.7f;
    [Tooltip("Target flow speed along created channels, in world units per second.")]
    [SerializeField] float _flowSpeed = 2f;
    [Tooltip("How strongly flow nudges particles along the channel, 1/s.")]
    [SerializeField] float _flowInfluence = 2f;
    [Tooltip("How strongly particles are pushed back near corridor edges.")]
    [SerializeField] float _pullStrength = 6f;
    [Tooltip("Damping applied to lateral movement inside a channel, 1/s.")]
    [SerializeField] float _lateralDamping = 0.5f;
    [Tooltip("Release radius multiplier for hysteresis.")]
    [SerializeField] float _releaseRadiusMultiplier = 1.3f;

    readonly List<float2> _drawPoints = new List<float2>(256);
    bool _isDrawing;

    void Awake()
    {
        Initialize();
    }

    void Update()
    {
        HandleInput();

        _particleManager.Tick(Time.deltaTime);
        _particleRenderer.Render();
    }

    void Initialize()
    {
        _particleManager.Initialize(_particleSpawner.ParticleCount);
        _particleSpawner.Build(_particleManager);
        _particleRenderer.Initialize(_particleManager);

        Debug.Log("[StreamBootstrap] Stream scene initialized.");
    }

    void HandleInput()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || _camera == null)
        {
            return;
        }

        if (mouse.rightButton.wasPressedThisFrame)
        {
            _drawPoints.Clear();
            _isDrawing = false;
            _particleManager.ClearChannels();
            return;
        }

        float2 world = ScreenToWorld(mouse.position.ReadValue());

        if (mouse.leftButton.wasPressedThisFrame)
        {
            _isDrawing = true;
            _drawPoints.Clear();
            _drawPoints.Add(world);
        }

        if (_isDrawing && mouse.leftButton.isPressed)
        {
            float2 last = _drawPoints[_drawPoints.Count - 1];
            if (math.distance(last, world) >= _minPointDistance)
            {
                _drawPoints.Add(world);
            }
        }

        if (_isDrawing && mouse.leftButton.wasReleasedThisFrame)
        {
            if (_drawPoints.Count > 0)
            {
                float2 last = _drawPoints[_drawPoints.Count - 1];
                if (math.distance(last, world) >= _minPointDistance)
                {
                    _drawPoints.Add(world);
                }
            }

            _isDrawing = false;
            TryCreateChannel();
            _drawPoints.Clear();
        }
    }

    void TryCreateChannel()
    {
        if (_drawPoints.Count < 2)
        {
            return;
        }

        float2[] points = _drawPoints.ToArray();
        StreamChannel channel = new StreamChannel(
            points,
            _channelRadius,
            _flowSpeed,
            _flowInfluence,
            _pullStrength,
            _lateralDamping,
            _releaseRadiusMultiplier);

        if (!channel.IsValid)
        {
            return;
        }

        _particleManager.AddChannel(channel);
        Debug.Log($"[StreamBootstrap] Channel created. points={points.Length} channels={_particleManager.ChannelCount}");
    }

    float2 ScreenToWorld(Vector2 screenPosition)
    {
        Vector3 screen = new Vector3(screenPosition.x, screenPosition.y, -_camera.transform.position.z);
        Vector3 world = _camera.ScreenToWorldPoint(screen);
        return new float2(world.x, world.y);
    }
}
