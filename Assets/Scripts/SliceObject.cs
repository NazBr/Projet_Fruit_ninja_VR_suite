using UnityEngine;
using EzySlice;

public class SliceObject : MonoBehaviour
{
    public Transform startSlicePoint;
    public Transform endSlicePoint;
    public VelocityEstimator velocityEstimator;
    public Material crossSectionMaterial;
    public float cutForce = 2000;
    public LayerMask sliceableLayer;
    void FixedUpdate()
    {
        bool hasHit = Physics.Linecast(startSlicePoint.position, endSlicePoint.position, out RaycastHit hit, sliceableLayer);
        if (hasHit)
        {
            GameObject target = hit.transform.gameObject;
            Slice(target);
        }
    }

    public void Slice(GameObject target)
    {
        if (target == null)
        {
            return;
        }

        SliceableObject sliceableObject = target.GetComponent<SliceableObject>();
        if (sliceableObject == null || !sliceableObject.CanBeResolved)
        {
            return;
        }

        Vector3 velocity = velocityEstimator.GetVelocityEstimate();
        Vector3 planeNormal = Vector3.Cross(endSlicePoint.position - startSlicePoint.position, velocity);
        planeNormal.Normalize();

        SlicedHull hull = target.Slice(endSlicePoint.position, planeNormal);
        if (hull != null && sliceableObject.TryMarkResolved())
        {
            GameObject upperHull = hull.CreateUpperHull(target, crossSectionMaterial);
            SetupSlicedComponent(upperHull);

            GameObject lowerHull = hull.CreateLowerHull(target, crossSectionMaterial);
            SetupSlicedComponent(lowerHull);


            // Slice logic
            sliceableObject.IsSliced();

            RuntimePoolService poolService = RuntimePoolService.Instance;
            if (poolService != null)
            {
                poolService.PlayEffect(sliceableObject.SliceEffectAddress, upperHull.transform.position);
            }

            // Return the intact fruit or bomb; the generated pieces dissolve and return to their pool.
            sliceableObject.ReturnToPoolOrDestroy();
        }
    }

    public void SetupSlicedComponent(GameObject slicedObject)
    {
        if (slicedObject == null)
        {
            return;
        }

        MeshFilter sourceFilter = slicedObject.GetComponent<MeshFilter>();
        MeshRenderer sourceRenderer = slicedObject.GetComponent<MeshRenderer>();
        RuntimePoolService poolService = RuntimePoolService.Instance;
        if (sourceFilter != null && sourceRenderer != null && sourceFilter.sharedMesh != null && poolService != null)
        {
            Mesh slicedMesh = sourceFilter.sharedMesh;
            Material[] slicedMaterials = sourceRenderer.sharedMaterials;
            Vector3 position = slicedObject.transform.position;
            Quaternion rotation = slicedObject.transform.rotation;
            Vector3 scale = slicedObject.transform.lossyScale;

            DissolvablePiece piece = poolService.GetDissolvablePiece(slicedMesh, slicedMaterials, position, rotation, scale, cutForce);
            if (piece != null)
            {
                Destroy(slicedObject);
                return;
            }
        }

        Rigidbody rb = slicedObject.AddComponent<Rigidbody>();
        MeshCollider collider = slicedObject.AddComponent<MeshCollider>();
        collider.convex = true;
        rb.AddExplosionForce(cutForce, slicedObject.transform.position, 1);
        Destroy(slicedObject, 2f);
    }
}
