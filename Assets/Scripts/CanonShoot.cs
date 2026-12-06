using UnityEngine;

public class CanonShoot : MonoBehaviour
{
    public Transform shootPos;
    private float shootForce = 10f;
    [SerializeField] private float bombProb = 0.2f; // Probability of bomb spawn
    [SerializeField] private GameObject[] fruits;
    [SerializeField] private GameObject[] bombs;

    internal GameObject[] FruitPrefabs => fruits;
    internal GameObject[] BombPrefabs => bombs;


    public void Shoot()
    {
        RuntimePoolService poolService = RuntimePoolService.Instance;
        GameObject projectilePrefab = null;

        // Random fruit or bomb
        float randomFloat = Random.Range(0f, 1f);

        //random rotation
        float randomX = Random.Range(0f, 360f);
        float randomY = Random.Range(0f, 360f);
        float randomZ = Random.Range(0f, 360f);
        Quaternion randomRotation = Quaternion.Euler(randomX, randomY, randomZ);

        if (randomFloat <= bombProb && bombs != null && bombs.Length > 0) // Shoot Random Bomb with probability
        {
            int randomBomb = Random.Range(0, bombs.Length);
            projectilePrefab = bombs[randomBomb];
        }
        else // Shoot Random Fruit
        {
            GameObject platformApple = poolService != null ? poolService.PlatformApplePrefab : null;
            bool chooseApple = platformApple != null && Random.Range(0, 3) == 0;
            if (chooseApple)
            {
                projectilePrefab = platformApple;
            }
            else if (fruits != null && fruits.Length > 0)
            {
                int randomFruit = Random.Range(0, fruits.Length);
                projectilePrefab = fruits[randomFruit];
            }
        }

        if (projectilePrefab == null)
        {
            Debug.LogError("CanonShoot has no valid projectile prefab configured.", this);
            return;
        }

        GameObject projectile = poolService != null
            ? poolService.GetProjectile(projectilePrefab, shootPos.position, randomRotation)
            : Instantiate(projectilePrefab, shootPos.position, randomRotation);

        if (projectile != null && projectile.TryGetComponent(out Rigidbody body))
        {
            body.AddForce(shootPos.up * shootForce, ForceMode.Impulse);
        }
    }
}
