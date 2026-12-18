using UnityEngine;

/// <summary>
/// Caches the components that need resetting when an object returns from a pool.
/// </summary>
public sealed class PooledObjectState : MonoBehaviour
{
    private Rigidbody body;
    private Collider[] colliders;
    private Renderer[] renderers;
    private ParticleSystem[] particleSystems;
    private DissolvablePiece dissolvablePiece;
    private Vector3 initialScale;

    internal ParticleSystem[] ParticleSystems
    {
        get
        {
            CacheComponents();
            return particleSystems;
        }
    }

    private void Awake()
    {
        CacheComponents();
    }

    private void CacheComponents()
    {
        if (colliders != null)
        {
            return;
        }

        body = GetComponent<Rigidbody>();
        colliders = GetComponentsInChildren<Collider>(true);
        renderers = GetComponentsInChildren<Renderer>(true);
        particleSystems = GetComponentsInChildren<ParticleSystem>(true);
        dissolvablePiece = GetComponent<DissolvablePiece>();
        initialScale = transform.localScale;
    }

    internal void ResetForRent(Vector3 position, Quaternion rotation)
    {
        CacheComponents();
        dissolvablePiece?.ResetForReuse();
        transform.SetParent(null, false);
        transform.SetPositionAndRotation(position, rotation);
        transform.localScale = initialScale;

        if (body != null)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.detectCollisions = true;
            body.WakeUp();
        }

        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null)
            {
                colliders[i].enabled = true;
            }
        }

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
            {
                renderers[i].enabled = true;
            }
        }

        gameObject.SetActive(true);
    }

    internal void PrepareForPool(Transform poolRoot)
    {
        CacheComponents();
        dissolvablePiece?.ResetForPool();
        if (body != null)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.Sleep();
        }

        gameObject.SetActive(false);
        transform.SetParent(poolRoot, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        transform.localScale = initialScale;
    }

    internal void RestartParticles()
    {
        CacheComponents();
        for (int i = 0; i < particleSystems.Length; i++)
        {
            if (particleSystems[i] == null)
            {
                continue;
            }

            particleSystems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particleSystems[i].Simulate(0f, true, true, true);
            particleSystems[i].Play(true);
        }
    }

    internal bool HasLiveParticles()
    {
        CacheComponents();
        for (int i = 0; i < particleSystems.Length; i++)
        {
            if (particleSystems[i] != null && particleSystems[i].IsAlive(true))
            {
                return true;
            }
        }

        return false;
    }
}
