using UnityEngine;

public abstract class SliceableObject : MonoBehaviour
{
    public AudioClip sliceAudioClip;
    private bool resolved;

    public virtual string SliceEffectAddress
    {
        get
        {
            return Application.platform == RuntimePlatform.Android
                ? RuntimePoolService.QuestJuiceAddress
                : RuntimePoolService.PcJuiceAddress;
        }
    }

    public bool CanBeResolved => !resolved;

    private void OnEnable()
    {
        resolved = false;
    }

    public bool TryMarkResolved()
    {
        if (resolved)
        {
            return false;
        }

        resolved = true;
        return true;
    }

    protected virtual void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("fruitKillZone"))
        {
            if (TryResolveMissed())
            {
                ReturnToPoolOrDestroy();
            }
        }
    }

    public bool TryResolveMissed()
    {
        if (!TryMarkResolved())
        {
            return false;
        }

        OnMissed();
        return true;
    }

    public void ReturnToPoolOrDestroy()
    {
        RuntimePoolService poolService = RuntimePoolService.Instance;
        if (poolService == null || !poolService.ReturnProjectile(gameObject))
        {
            Destroy(gameObject);
        }
    }

    // Méthodes virtuelles à override
    protected virtual void OnMissed() { }
    public virtual void IsSliced() { }
}
