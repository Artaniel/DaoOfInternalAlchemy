using Unity.Mathematics;

public struct StreamParticleData
{
    public const int ElementCount = 5;

    public float2 Position;
    public float2 Velocity;
    public float SegmentT;
    public float Offset;
    public int SegmentIndex;
    public float CaptureCooldown;
    public byte Element;
    public sbyte StreamId;
}
