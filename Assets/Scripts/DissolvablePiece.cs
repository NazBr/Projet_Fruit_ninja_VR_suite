using System;
using System.Collections;
using UnityEngine;

/// <summary>Runs a short dissolve on an EzySlice mesh and then returns it to its pool.</summary>
public sealed class DissolvablePiece : MonoBehaviour
{
    public enum UpdateStrategy { MaterialInstance = 0, PropertyBlock = 1 }

    [SerializeField] private Material dissolveMaterial;
    [SerializeField] private UpdateStrategy updateStrategy = UpdateStrategy.MaterialInstance;
    [SerializeField, Min(0.05f)] private float duration = 0.4f;

    private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int DissolveId = Shader.PropertyToID("_Dissolve");

    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private MeshCollider meshCollider;
    private Rigidbody body;
    private Material[] materialInstances;
    private MaterialPropertyBlock block;
    private Mesh ownedMesh;
    private Coroutine routine;

    public event Action<DissolvablePiece> Finished;

    private void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();
        meshCollider = GetComponent<MeshCollider>();
        body = GetComponent<Rigidbody>();
        if (updateStrategy == UpdateStrategy.MaterialInstance && dissolveMaterial != null)
        {
            meshRenderer.sharedMaterial = dissolveMaterial;
            materialInstances = meshRenderer.materials;
        }
        Finished += ReturnToPool;
    }

    public void Initialize(Mesh mesh, Material[] sourceMaterials, Vector3 position, Quaternion rotation, Vector3 scale, float force)
    {
        meshCollider.sharedMesh = null;
        meshFilter.sharedMesh = null;
        ClearOwnedMesh();
        ownedMesh = mesh;
        transform.SetPositionAndRotation(position, rotation);
        transform.localScale = scale;
        meshFilter.sharedMesh = mesh;
        meshCollider.sharedMesh = mesh;
        meshCollider.convex = true;

        int submeshCount = Mathf.Max(1, mesh.subMeshCount);
        if (updateStrategy == UpdateStrategy.MaterialInstance)
        {
            EnsureInstances(submeshCount);
            meshRenderer.sharedMaterials = materialInstances;
            for (int i = 0; i < materialInstances.Length; i++)
            {
                CopySurface(materialInstances[i], SourceAt(sourceMaterials, i));
                materialInstances[i].SetFloat(DissolveId, 0f);
            }
        }
        else
        {
            Material[] materials = new Material[submeshCount];
            for (int i = 0; i < materials.Length; i++) materials[i] = dissolveMaterial;
            meshRenderer.sharedMaterials = materials;
            block ??= new MaterialPropertyBlock();
            for (int i = 0; i < submeshCount; i++)
            {
                meshRenderer.GetPropertyBlock(block, i);
                SetSurface(block, SourceAt(sourceMaterials, i));
                block.SetFloat(DissolveId, 0f);
                meshRenderer.SetPropertyBlock(block, i);
            }
        }

        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.detectCollisions = true;
        body.AddExplosionForce(force, position, 1f);
        StartDissolve();
    }

    public void ResetForReuse()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        if (materialInstances != null)
            foreach (Material material in materialInstances)
                if (material != null) material.SetFloat(DissolveId, 0f);
        int count = materialInstances != null ? materialInstances.Length : meshRenderer.sharedMaterials.Length;
        for (int i = 0; i < Mathf.Max(1, count); i++) meshRenderer.SetPropertyBlock(null, i);
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
    }

    public void ResetForPool()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        int count = Mathf.Max(1, ownedMesh != null ? ownedMesh.subMeshCount : meshRenderer.sharedMaterials.Length);
        for (int i = 0; i < count; i++) meshRenderer.SetPropertyBlock(null, i);
        if (updateStrategy == UpdateStrategy.MaterialInstance && materialInstances != null)
        {
            foreach (Material material in materialInstances)
                if (material != null) material.SetFloat(DissolveId, 0f);
            meshRenderer.sharedMaterials = materialInstances;
        }
        else
        {
            Material[] materials = new Material[count];
            for (int i = 0; i < count; i++) materials[i] = dissolveMaterial;
            meshRenderer.sharedMaterials = materials;
        }
        meshCollider.sharedMesh = null;
        meshFilter.sharedMesh = null;
        ClearOwnedMesh();
    }

    public void StartDissolve()
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Dissolve());
    }

    private IEnumerator Dissolve()
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            SetDissolve(Mathf.Lerp(0f, 1.05f, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }
        SetDissolve(1.05f);
        routine = null;
        Finished?.Invoke(this);
    }

    private void ReturnToPool(DissolvablePiece piece)
    {
        RuntimePoolService poolService = RuntimePoolService.Instance;
        if (poolService == null || !poolService.ReturnProjectile(gameObject))
        {
            Destroy(gameObject);
        }
    }

    private void SetDissolve(float value)
    {
        if (updateStrategy == UpdateStrategy.MaterialInstance)
        {
            if (materialInstances != null)
                foreach (Material material in materialInstances)
                    if (material != null) material.SetFloat(DissolveId, value);
            return;
        }
        block ??= new MaterialPropertyBlock();
        int count = Mathf.Max(1, ownedMesh != null ? ownedMesh.subMeshCount : 1);
        for (int i = 0; i < count; i++)
        {
            meshRenderer.GetPropertyBlock(block, i);
            block.SetFloat(DissolveId, value);
            meshRenderer.SetPropertyBlock(block, i);
        }
    }

    private void EnsureInstances(int count)
    {
        if (materialInstances == null || materialInstances.Length == 0)
        {
            meshRenderer.sharedMaterial = dissolveMaterial;
            materialInstances = meshRenderer.materials;
        }
        if (materialInstances.Length >= count) return;
        Material[] expanded = new Material[count];
        Array.Copy(materialInstances, expanded, materialInstances.Length);
        for (int i = materialInstances.Length; i < count; i++) expanded[i] = new Material(dissolveMaterial);
        materialInstances = expanded;
    }

    private static Material SourceAt(Material[] materials, int index)
    {
        return materials == null || materials.Length == 0 ? null : materials[Mathf.Min(index, materials.Length - 1)];
    }

    private static void CopySurface(Material target, Material source)
    {
        Texture texture = source != null && source.HasProperty(BaseMapId) ? source.GetTexture(BaseMapId) : source != null ? source.mainTexture : null;
        Color color = source != null && source.HasProperty(BaseColorId) ? source.GetColor(BaseColorId) : source != null ? source.color : Color.white;
        target.SetTexture(BaseMapId, texture);
        target.SetColor(BaseColorId, color);
    }

    private void SetSurface(MaterialPropertyBlock target, Material source)
    {
        Texture texture = source != null && source.HasProperty(BaseMapId) ? source.GetTexture(BaseMapId) : source != null ? source.mainTexture : null;
        Color color = source != null && source.HasProperty(BaseColorId) ? source.GetColor(BaseColorId) : source != null ? source.color : Color.white;
        target.SetTexture(BaseMapId, texture);
        target.SetColor(BaseColorId, color);
    }

    private void ClearOwnedMesh()
    {
        if (ownedMesh == null) return;
        Destroy(ownedMesh);
        ownedMesh = null;
    }

    private void OnDestroy()
    {
        if (routine != null) StopCoroutine(routine);
        if (meshCollider != null) meshCollider.sharedMesh = null;
        if (meshFilter != null) meshFilter.sharedMesh = null;
        if (materialInstances != null)
            foreach (Material material in materialInstances)
                if (material != null) Destroy(material);
        ClearOwnedMesh();
    }
}
