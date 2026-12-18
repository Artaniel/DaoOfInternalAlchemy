using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Reads pointer input and converts it into stream channels.
/// </summary>
public sealed class StreamInput : MonoBehaviour
{
    [SerializeField] Camera _camera;
    [SerializeField] StreamChannelConfig _channelConfig;

    readonly List<float2> _drawPoints = new List<float2>(256);
    StreamParticleManager _particleManager;
    bool _isDrawing;

    public void Initialize(StreamParticleManager particleManager)
    {
        _particleManager = particleManager;
        _drawPoints.Clear();
        _isDrawing = false;
    }

    public void Tick()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || _camera == null || _channelConfig == null || _particleManager == null)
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

        float minPointDistance = math.max(0.001f, _channelConfig.MinPointDistance);

        if (_isDrawing && mouse.leftButton.isPressed)
        {
            float2 last = _drawPoints[_drawPoints.Count - 1];
            if (math.distancesq(last, world) >= minPointDistance * minPointDistance)
            {
                _drawPoints.Add(world);
            }
        }

        if (_isDrawing && mouse.leftButton.wasReleasedThisFrame)
        {
            if (_drawPoints.Count > 0)
            {
                float2 last = _drawPoints[_drawPoints.Count - 1];
                if (math.distancesq(last, world) >= minPointDistance * minPointDistance)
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

        // Copy points so the channel owns an immutable snapshot.
        float2[] points = _drawPoints.ToArray();
        StreamChannel channel = new StreamChannel(points, _channelConfig);
        if (!channel.IsValid)
        {
            return;
        }

        _particleManager.AddChannel(channel);
        Debug.Log($"[StreamInput] Channel created. points={points.Length} channels={_particleManager.ChannelCount}");
    }

    float2 ScreenToWorld(Vector2 screenPosition)
    {
        Vector3 screen = new Vector3(screenPosition.x, screenPosition.y, -_camera.transform.position.z);
        Vector3 world = _camera.ScreenToWorldPoint(screen);
        return new float2(world.x, world.y);
    }
}
