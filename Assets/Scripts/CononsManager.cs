using System.Collections;
using UnityEngine;

public class CononsManager : MonoBehaviour
{
    [SerializeField] private CanonShoot[] canons;

    private GameManager gameManager;
    private Coroutine spawnRoutine;
    private float timeToShoot;

    private void OnEnable()
    {
        if (spawnRoutine == null)
        {
            spawnRoutine = StartCoroutine(PrepareAndSpawn());
        }
    }

    private void OnDisable()
    {
        if (spawnRoutine != null)
        {
            StopCoroutine(spawnRoutine);
            spawnRoutine = null;
        }
    }

    private IEnumerator PrepareAndSpawn()
    {
        int difficulty = DifficultyTransfert.Instance != null
            ? DifficultyTransfert.Instance.difficultyLevel
            : 0;
        timeToShoot = difficulty == 4 ? 0.85f : 1.2f;

        while (RuntimePoolService.Instance == null)
        {
            yield return null;
        }

        RuntimePoolService poolService = RuntimePoolService.Instance;
        yield return poolService.PrepareGameplayAssets();

        gameManager = FindFirstObjectByType<GameManager>();
        while (gameManager == null)
        {
            yield return null;
            gameManager = FindFirstObjectByType<GameManager>();
        }

        if (canons != null)
        {
            for (int i = 0; i < canons.Length; i++)
            {
                if (canons[i] != null)
                {
                    poolService.RegisterProjectilePrefabs(canons[i].FruitPrefabs, canons[i].BombPrefabs);
                }
            }
        }

        yield return SpawnLoop(difficulty);
        spawnRoutine = null;
    }

    private IEnumerator SpawnLoop(int difficulty)
    {
        WaitForSeconds secondShotDelay = new WaitForSeconds(0.5f);
        while (gameManager != null && gameManager.IsPlaying)
        {
            float cycleStart = Time.time;
            TryShootOne();

            bool firesSecondProjectile = difficulty != 0 && difficulty != 2;
            if (firesSecondProjectile)
            {
                yield return secondShotDelay;
                if (gameManager != null && gameManager.IsPlaying)
                {
                    TryShootOne();
                }
            }

            float remaining = timeToShoot - (Time.time - cycleStart);
            if (remaining > 0f)
            {
                yield return new WaitForSeconds(remaining);
            }
        }
    }

    private void TryShootOne()
    {
        if (gameManager == null || !gameManager.IsPlaying ||
            gameManager.ActiveProjectileCount >= gameManager.MaxActiveProjectiles ||
            canons == null || canons.Length == 0)
        {
            return;
        }

        int startIndex = Random.Range(0, canons.Length);
        for (int offset = 0; offset < canons.Length; offset++)
        {
            CanonShoot canon = canons[(startIndex + offset) % canons.Length];
            if (canon != null && canon.gameObject.activeInHierarchy)
            {
                canon.Shoot(gameManager);
                return;
            }
        }
    }
}
