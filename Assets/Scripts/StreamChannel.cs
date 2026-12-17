using Unity.Mathematics;
using UnityEngine;

/// <summary>
/// Defines a straight stream channel. Particles inside the corridor are carried along it.
/// </summary>
public sealed class StreamChannel : MonoBehaviour
{
    [Tooltip("World-space start point of the channel axis.")]
    [SerializeField] Vector2 _start = new Vector2(-4f, 0f);
    [Tooltip("World-space end point of the channel axis.")]
    [SerializeField] Vector2 _end = new Vector2(4f, 0f);
    [Tooltip("Capture distance from the axis, in world units.")]
    [SerializeField] float _radius = 0.6f;
    [Tooltip("Release distance multiplier. Values above 1 add hysteresis.")]
    [SerializeField] float _releaseRadiusMultiplier = 1.3f;
    [Tooltip("Target flow speed along the channel, in world units per second.")]
    [SerializeField] float _flowSpeed = 1.5f;
    [Tooltip("How strongly the flow pulls particle speed toward the target flow speed, 1/s.")]
    [SerializeField] float _flowInfluence = 2f;
    [Tooltip("How strongly a captured particle is pushed back toward the corridor when near edges.")]
    [SerializeField] float _pullStrength = 6f;
    [Tooltip("Damping applied to lateral velocity while captured, 1/s.")]
    [SerializeField] float _lateralDamping = 0.5f;
    [Tooltip("Wrap particles to the start when they pass the end.")]
    [SerializeField] bool _loop = false;

    public float Radius => _radius;
    public float ReleaseRadius => _radius * _releaseRadiusMultiplier;
    public float FlowSpeed => _flowSpeed;
    public float FlowInfluence => _flowInfluence;
    public float PullStrength => _pullStrength;
    public float LateralDamping => _lateralDamping;
    public bool Loop => _loop;

    public float2 StartPoint => new float2(_start.x, _start.y);
    public float2 EndPoint => new float2(_end.x, _end.y);

    public float Length
    {
        get
        {
            float2 axis = EndPoint - StartPoint;
            return math.length(axis);
        }
    }

    public float2 Direction
    {
        get
        {
            float2 axis = EndPoint - StartPoint;
            float length = math.length(axis);
            if (length <= 1e-5f)
            {
                return new float2(1f, 0f);
            }

            return axis / length;
        }
    }

    public float2 Normal
    {
        get
        {
            float2 direction = Direction;
            return new float2(-direction.y, direction.x);
        }
    }

    /// <summary>
    /// Projects a world position onto the channel axis.
    /// Returns unclamped t in axis-length units and signed lateral offset.
    /// </summary>
    public void Project(float2 position, out float t, out float offset)
    {
        float2 start = StartPoint;
        float2 axis = EndPoint - start;
        float length = math.length(axis);
        if (length <= 1e-5f)
        {
            t = 0f;
            offset = 0f;
            return;
        }

        float2 direction = axis / length;
        float2 normal = new float2(-direction.y, direction.x);
        float2 delta = position - start;
        t = math.dot(delta, direction) / length;
        offset = math.dot(delta, normal);
    }

    public float2 Evaluate(float t, float offset)
    {
        float2 start = StartPoint;
        float2 end = EndPoint;
        float2 axis = end - start;
        float length = math.length(axis);
        if (length <= 1e-5f)
        {
            return start;
        }

        float2 direction = axis / length;
        float2 normal = new float2(-direction.y, direction.x);
        return start + direction * (t * length) + normal * offset;
    }
}
