using UnityEngine;

[CreateAssetMenu(menuName = "Dao/Stream/Channel Config")]
public sealed class StreamChannelConfig : ScriptableObject
{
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
    [Tooltip("No-capture zone near channel ends, in world units. 0 disables it.")]
    [SerializeField] float _endCaptureMargin = 1.4f;

    public float MinPointDistance => _minPointDistance;
    public float ChannelRadius => _channelRadius;
    public float FlowSpeed => _flowSpeed;
    public float FlowInfluence => _flowInfluence;
    public float PullStrength => _pullStrength;
    public float LateralDamping => _lateralDamping;
    public float ReleaseRadiusMultiplier => _releaseRadiusMultiplier;
    public float EndCaptureMargin => _endCaptureMargin;
}
