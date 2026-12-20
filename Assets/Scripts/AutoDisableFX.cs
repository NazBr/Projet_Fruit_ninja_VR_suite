using System.Collections;
using UnityEngine;

/// <summary>Returns a pooled particle effect after its configured display lifetime.</summary>
public sealed class AutoDisableFX : MonoBehaviour
{
    private Coroutine returnRoutine;

    public void Play(float lifetimeSeconds)
    {
        CancelReturnTimer();
        returnRoutine = StartCoroutine(ReturnAfter(lifetimeSeconds));
    }

    private IEnumerator ReturnAfter(float lifetimeSeconds)
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0.05f, lifetimeSeconds));
        returnRoutine = null;

        RuntimePoolService poolService = RuntimePoolService.Instance;
        if (poolService == null || !poolService.ReturnEffect(gameObject))
        {
            gameObject.SetActive(false);
        }
    }

    private void OnDisable()
    {
        CancelReturnTimer();
    }

    private void CancelReturnTimer()
    {
        if (returnRoutine != null)
        {
            StopCoroutine(returnRoutine);
            returnRoutine = null;
        }
    }
}
