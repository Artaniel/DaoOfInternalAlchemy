using Unity.Mathematics;

/// <summary>
/// Polyline stream channel. Built from world-space points.
/// </summary>
public sealed class StreamChannel
{
    public float Radius;
    public float ReleaseRadiusMultiplier = 1.3f;
    public float FlowSpeed = 2f;
    public float FlowInfluence = 2f;
    public float PullStrength = 6f;
    public float LateralDamping = 0.5f;

    readonly float2[] _points;
    readonly float2[] _directions;
    readonly float2[] _normals;
    readonly float[] _lengths;
    readonly float[] _cumulativeLengths;
    readonly float _totalLength;
    readonly float2 _boundsMin;
    readonly float2 _boundsMax;

    public float ReleaseRadius => Radius * ReleaseRadiusMultiplier;
    public int SegmentCount => _points.Length - 1;
    public bool IsValid => _points != null && _points.Length >= 2;
    public float2 BoundsMin => _boundsMin;
    public float2 BoundsMax => _boundsMax;
    public float TotalLength => _totalLength;

    public StreamChannel(float2[] points, float radius, float flowSpeed, float flowInfluence, float pullStrength, float lateralDamping, float releaseRadiusMultiplier)
    {
        _points = points;
        Radius = radius;
        FlowSpeed = flowSpeed;
        FlowInfluence = flowInfluence;
        PullStrength = pullStrength;
        LateralDamping = lateralDamping;
        ReleaseRadiusMultiplier = releaseRadiusMultiplier;

        _directions = new float2[SegmentCount];
        _normals = new float2[SegmentCount];
        _lengths = new float[SegmentCount];
        _cumulativeLengths = new float[SegmentCount];

        float2 min = new float2(float.MaxValue, float.MaxValue);
        float2 max = new float2(float.MinValue, float.MinValue);

        for (int i = 0; i < _points.Length; i++)
        {
            float2 point = _points[i];
            min = math.min(min, point);
            max = math.max(max, point);
        }

        _boundsMin = min - new float2(radius, radius);
        _boundsMax = max + new float2(radius, radius);

        float cumulative = 0f;
        for (int i = 0; i < SegmentCount; i++)
        {
            float2 axis = _points[i + 1] - _points[i];
            float length = math.length(axis);
            _lengths[i] = length;
            _cumulativeLengths[i] = cumulative;
            cumulative += length;

            if (length > 1e-5f)
            {
                float2 direction = axis / length;
                _directions[i] = direction;
                _normals[i] = new float2(-direction.y, direction.x);
            }
            else
            {
                _directions[i] = new float2(1f, 0f);
                _normals[i] = new float2(0f, 1f);
            }
        }

        _totalLength = cumulative;
    }

    public bool ContainsInBounds(float2 position)
    {
        return position.x >= _boundsMin.x && position.x <= _boundsMax.x
            && position.y >= _boundsMin.y && position.y <= _boundsMax.y;
    }

    public bool Project(float2 position, out int bestSegmentIndex, out float bestSegmentT, out float bestOffset, out float bestDistance)
    {
        bestSegmentIndex = -1;
        bestSegmentT = 0f;
        bestOffset = 0f;
        bestDistance = float.MaxValue;

        if (!IsValid)
        {
            return false;
        }

        for (int i = 0; i < SegmentCount; i++)
        {
            ProjectSegment(position, i, out float t, out float offset, out float distance);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestSegmentIndex = i;
                bestSegmentT = t;
                bestOffset = offset;
            }
        }

        return bestSegmentIndex >= 0;
    }

    public void ProjectSegment(float2 position, int segmentIndex, out float segmentT, out float signedOffset, out float distance)
    {
        float2 a = _points[segmentIndex];
        float length = _lengths[segmentIndex];
        if (length <= 1e-5f)
        {
            segmentT = 0f;
            float2 diff = position - a;
            signedOffset = diff.y;
            distance = math.length(diff);
            return;
        }

        float2 direction = _directions[segmentIndex];
        float2 normal = _normals[segmentIndex];
        float2 delta = position - a;
        segmentT = math.clamp(math.dot(delta, direction) / length, 0f, 1f);
        float2 closest = a + direction * (segmentT * length);
        float2 toPoint = position - closest;
        signedOffset = math.dot(toPoint, normal);
        distance = math.length(toPoint);
    }

    public bool Evaluate(int segmentIndex, float segmentT, out float2 position, out float2 direction, out float2 normal)
    {
        position = float2.zero;
        direction = new float2(1f, 0f);
        normal = new float2(0f, 1f);

        if (!IsValid || segmentIndex < 0 || segmentIndex >= SegmentCount)
        {
            return false;
        }

        float length = _lengths[segmentIndex];
        if (length <= 1e-5f)
        {
            return false;
        }

        direction = _directions[segmentIndex];
        normal = _normals[segmentIndex];
        position = _points[segmentIndex] + direction * (segmentT * length);
        return true;
    }

    public float GetSegmentLength(int segmentIndex)
    {
        if (!IsValid || segmentIndex < 0 || segmentIndex >= SegmentCount)
        {
            return 0f;
        }

        return _lengths[segmentIndex];
    }

    public float GetArcLength(int segmentIndex, float segmentT)
    {
        if (!IsValid || segmentIndex < 0 || segmentIndex >= SegmentCount)
        {
            return 0f;
        }

        return _cumulativeLengths[segmentIndex] + math.clamp(segmentT, 0f, 1f) * _lengths[segmentIndex];
    }

    public float2 EvaluatePosition(int segmentIndex, float segmentT, float offset)
    {
        if (!Evaluate(segmentIndex, segmentT, out float2 position, out _, out float2 normal))
        {
            return position;
        }

        return position + normal * offset;
    }
}
