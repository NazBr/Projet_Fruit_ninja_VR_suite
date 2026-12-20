using UnityEngine;

public class CanonShoot : MonoBehaviour
{
    public Transform shootPos;
    [SerializeField] private float shootForce = 10f;
    [SerializeField, Range(0f, 1f)] private float bombProb = 0.2f;
    [SerializeField] private GameObject[] fruits;
    [SerializeField] private GameObject[] bombs;

    internal GameObject[] FruitPrefabs => fruits;
    internal GameObject[] BombPrefabs => bombs;

    public bool Shoot(GameManager gameManager)
    {
        RuntimePoolService poolService = RuntimePoolService.Instance;
        if (gameManager == null || !gameManager.IsPlaying || poolService == null || shootPos == null)
        {
            return false;
        }

        GameObject projectilePrefab = ChooseProjectile(poolService);
        if (projectilePrefab == null)
        {
            Debug.LogError("CanonShoot has no valid projectile prefab configured.", this);
            return false;
        }

        Quaternion randomRotation = Quaternion.Euler(
            Random.Range(0f, 360f),
            Random.Range(0f, 360f),
            Random.Range(0f, 360f));

        GameObject projectile = poolService.GetProjectile(projectilePrefab, shootPos.position, randomRotation, gameManager);
        if (projectile == null)
        {
            return false;
        }

        if (projectile.TryGetComponent(out Rigidbody body))
        {
            body.AddForce(shootPos.up * shootForce, ForceMode.Impulse);
        }

        return true;
    }

    private GameObject ChooseProjectile(RuntimePoolService poolService)
    {
        if (Random.value <= bombProb && bombs != null && bombs.Length > 0)
        {
            return bombs[Random.Range(0, bombs.Length)];
        }

        GameObject platformApple = poolService.PlatformApplePrefab;
        bool chooseApple = platformApple != null && Random.Range(0, 3) == 0;
        if (chooseApple)
        {
            return platformApple;
        }

        if (fruits == null || fruits.Length == 0)
        {
            return null;
        }

        return fruits[Random.Range(0, fruits.Length)];
    }
}
