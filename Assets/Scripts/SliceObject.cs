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

            // Return the intact fruit or bomb; generated hull meshes remain temporary.
            sliceableObject.ReturnToPoolOrDestroy();

            // Destroy sliced parts after 2 sec
            Destroy(upperHull, 2f);
            Destroy(lowerHull, 2f);
        }
    }

    public void SetupSlicedComponent(GameObject slicedObject)
    {
        Rigidbody rb = slicedObject.AddComponent<Rigidbody>();
        MeshCollider collider = slicedObject.AddComponent<MeshCollider>();
        collider.convex = true;
        rb.AddExplosionForce(cutForce, slicedObject.transform.position, 1);
    }
}
