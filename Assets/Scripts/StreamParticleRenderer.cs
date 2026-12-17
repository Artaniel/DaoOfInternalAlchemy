using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Draws particles owned by <see cref="StreamParticleManager"/> with instanced draw calls.
/// Particles are grouped by element, so each group keeps GPU instancing but gets its own color.
/// </summary>
[DisallowMultipleComponent]
public sealed class StreamParticleRenderer : MonoBehaviour
{
    // RenderMeshInstanced accepts up to 1023 instances per call, but the URP Unlit shader
    // does not use "instancing_options assumeuniformscaling", so each instance also carries
    // a worldToObject matrix and the practical limit is 511.
    const int MaxInstancesPerBatch = 511;

    [SerializeField] GameObject _particlePrefab;
    [SerializeField] float _particleSize = 0.15f;
    [Tooltip("Colors by element: 0 wood, 1 fire, 2 earth, 3 metal, 4 water.")]
    [SerializeField] Color[] _elementColors =
    {
        new Color(0.25f, 0.85f, 0.35f),
        new Color(1f, 0.35f, 0.12f),
        new Color(0.85f, 0.62f, 0.22f),
        new Color(0.9f, 0.92f, 0.98f),
        new Color(0.15f, 0.5f, 1f),
    };

    StreamParticleManager _particleManager;
    Mesh _mesh;
    Material _material;
    Material[] _elementMaterials;
    NativeArray<Matrix4x4> _matrices;
    RenderParams _renderParams;

    int[] _elementCounts;
    int[] _elementStarts;
    int[] _elementCursors;

    public void Initialize(StreamParticleManager particleManager)
    {
        _particleManager = particleManager;

        MeshFilter meshFilter = _particlePrefab.GetComponentInChildren<MeshFilter>();
        MeshRenderer meshRenderer = _particlePrefab.GetComponentInChildren<MeshRenderer>();

        _mesh = meshFilter.sharedMesh;
        _material = meshRenderer.sharedMaterial;

        _matrices = new NativeArray<Matrix4x4>(
            _particleManager.Capacity,
            Allocator.Persistent,
            NativeArrayOptions.UninitializedMemory);

        float worldSize = _particleManager.WorldHalfSize * 2f;
        _renderParams = new RenderParams(_material)
        {
            worldBounds = new Bounds(Vector3.zero, new Vector3(worldSize, worldSize, 1f)),
            shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = false,
            layer = 0
        };

        EnsureElementColors();

        _elementMaterials = new Material[StreamParticleData.ElementCount];
        for (int element = 0; element < StreamParticleData.ElementCount; element++)
        {
            Material material = new Material(_material)
            {
                name = $"{_material.name} ({element})",
                hideFlags = HideFlags.DontSave,
            };
            material.enableInstancing = true;
            _elementMaterials[element] = material;
        }

        _elementCounts = new int[StreamParticleData.ElementCount];
        _elementStarts = new int[StreamParticleData.ElementCount];
        _elementCursors = new int[StreamParticleData.ElementCount];
    }

    public void Render()
    {
        NativeArray<StreamParticleData> particles = _particleManager.Particles;
        int count = Mathf.Min(_particleManager.ActiveCount, particles.Length);
        float size = Mathf.Max(0.001f, _particleSize);

        Array.Clear(_elementCounts, 0, _elementCounts.Length);

        for (int i = 0; i < count; i++)
        {
            int element = particles[i].Element % StreamParticleData.ElementCount;
            _elementCounts[element]++;
        }

        int running = 0;
        for (int element = 0; element < StreamParticleData.ElementCount; element++)
        {
            _elementStarts[element] = running;
            _elementCursors[element] = running;
            running += _elementCounts[element];
        }

        for (int i = 0; i < count; i++)
        {
            StreamParticleData particle = particles[i];
            int element = particle.Element % StreamParticleData.ElementCount;
            int index = _elementCursors[element]++;

            _matrices[index] = Matrix4x4.TRS(
                new Vector3(particle.Position.x, particle.Position.y, 0f),
                Quaternion.identity,
                Vector3.one * size);
        }

        for (int element = 0; element < StreamParticleData.ElementCount; element++)
        {
            int elementCount = _elementCounts[element];
            if (elementCount == 0)
            {
                continue;
            }

            _elementMaterials[element].SetColor("_BaseColor", _elementColors[element]);
            _renderParams.material = _elementMaterials[element];

            int end = _elementStarts[element] + elementCount;
            for (int start = _elementStarts[element]; start < end; start += MaxInstancesPerBatch)
            {
                int batchCount = Mathf.Min(MaxInstancesPerBatch, end - start);
                Graphics.RenderMeshInstanced(_renderParams, _mesh, 0, _matrices, batchCount, start);
            }
        }
    }

    void EnsureElementColors()
    {
        if (_elementColors != null && _elementColors.Length == StreamParticleData.ElementCount)
        {
            return;
        }

        _elementColors = new[]
        {
            new Color(0.25f, 0.85f, 0.35f),
            new Color(1f, 0.35f, 0.12f),
            new Color(0.85f, 0.62f, 0.22f),
            new Color(0.9f, 0.92f, 0.98f),
            new Color(0.15f, 0.5f, 1f),
        };
    }

    void OnDestroy()
    {
        if (_elementMaterials != null)
        {
            for (int element = 0; element < _elementMaterials.Length; element++)
            {
                if (_elementMaterials[element] != null)
                {
                    Destroy(_elementMaterials[element]);
                }
            }
        }

        if (_matrices.IsCreated)
        {
            _matrices.Dispose();
        }
    }
}
