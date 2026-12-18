using UnityEngine;

[CreateAssetMenu(menuName = "Dao/Stream/Physics Config")]
public sealed class StreamPhysicsConfig : ScriptableObject
{
    [Tooltip("World half-size used for wrapping free particles.")]
    [SerializeField] float _worldHalfSize = 5f;
    [Tooltip("Maximum speed for free particles, in world units per second.")]
    [SerializeField] float _freeSpeedLimit = 2f;
    [Tooltip("Drag applied to free particles above the drift speed, 1/s.")]
    [SerializeField] float _freeDrag = 0.2f;
    [Tooltip("Free particles keep drifting at this speed instead of stopping completely.")]
    [SerializeField] float _minDriftSpeed = 0.15f;
    [Tooltip("Spatial index cell size in world units.")]
    [SerializeField] float _spatialCellSize = 0.5f;

    public float WorldHalfSize => _worldHalfSize;
    public float FreeSpeedLimit => _freeSpeedLimit;
    public float FreeDrag => _freeDrag;
    public float MinDriftSpeed => _minDriftSpeed;
    public float SpatialCellSize => _spatialCellSize;
}
