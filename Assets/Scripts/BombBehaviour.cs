using UnityEngine;

public class BombBehaviour : SliceableObject
{
    protected GameManager gm;

    public override string SliceEffectAddress => Application.platform == RuntimePlatform.Android
        ? RuntimePoolService.QuestExplosionAddress
        : RuntimePoolService.PcExplosionAddress;

    protected virtual void Start()
    {
        gm = FindFirstObjectByType<GameManager>();
    }
    
    public override void IsSliced()
    {
        AudioSource.PlayClipAtPoint(sliceAudioClip, transform.position); 
        if (gm != null)
        {
            gm.LoseLife();
        }
    }
}
