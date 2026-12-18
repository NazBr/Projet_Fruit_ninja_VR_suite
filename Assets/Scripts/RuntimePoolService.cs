using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;

/// <summary>
/// Owns the scene-independent pools and keeps Addressables handles alive while
/// their pooled instances are in use.
/// </summary>
public sealed class RuntimePoolService : MonoBehaviour
{
    public const string PcJuiceAddress = "fx_pc_juice";
    public const string PcExplosionAddress = "fx_pc_explosion";
    public const string QuestJuiceAddress = "fx_quest_juice";
    public const string QuestExplosionAddress = "fx_quest_explosion";
    public const string PcAppleAddress = "fruit_apple_pc";
    public const string QuestAppleAddress = "fruit_apple_quest";

    private const int ProjectilePrewarmCount = 2;
    private const int ProjectileMaxInactive = 12;
    private const int EffectPrewarmCount = 2;
    private const int EffectMaxInactive = 6;
    private const int DissolvablePrewarmCount = 4;
    private const int DissolvableMaxInactive = 24;
    private const int PendingEffectLimit = 12;

    private static RuntimePoolService instance;

    private readonly Dictionary<GameObject, PrefabPool> poolsByPrefab = new Dictionary<GameObject, PrefabPool>();
    private readonly Dictionary<GameObject, PrefabPool> poolsByInstance = new Dictionary<GameObject, PrefabPool>();
    private readonly Dictionary<string, PrefabPool> effectPools = new Dictionary<string, PrefabPool>();
    private readonly Dictionary<string, AsyncOperationHandle<GameObject>> assetHandles = new Dictionary<string, AsyncOperationHandle<GameObject>>();
    private readonly Dictionary<string, GameObject> loadedPrefabs = new Dictionary<string, GameObject>();
    private readonly List<EffectRequest> pendingEffects = new List<EffectRequest>();

    private Coroutine gameplayReleaseRoutine;
    private bool addressablesInitialized;
    private bool menuFxReady;
    private bool gameplayAssetsReady;
    private bool isQuitting;
    private GameObject platformApplePrefab;
    private GameObject dissolvablePiecePrefab;
    private string juiceAddress;
    private string explosionAddress;
    private string appleAddress;

    public static RuntimePoolService Instance => instance;
    public bool MenuFxReady => menuFxReady;
    public bool GameplayAssetsReady => gameplayAssetsReady;
    public GameObject PlatformApplePrefab => platformApplePrefab;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null)
        {
            return;
        }

        GameObject serviceObject = new GameObject("RuntimePoolService");
        serviceObject.AddComponent<RuntimePoolService>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        juiceAddress = Application.platform == RuntimePlatform.Android ? QuestJuiceAddress : PcJuiceAddress;
        explosionAddress = Application.platform == RuntimePlatform.Android ? QuestExplosionAddress : PcExplosionAddress;
        appleAddress = Application.platform == RuntimePlatform.Android ? QuestAppleAddress : PcAppleAddress;
        SceneManager.activeSceneChanged += OnActiveSceneChanged;
        StartCoroutine(LoadMenuEffects());
    }

    private void OnDestroy()
    {
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        if (instance == this)
        {
            instance = null;
        }
    }

    private IEnumerator LoadMenuEffects()
    {
        AsyncOperationHandle<UnityEngine.AddressableAssets.ResourceLocators.IResourceLocator> initializeHandle = Addressables.InitializeAsync();
        yield return initializeHandle;
        addressablesInitialized = initializeHandle.Status == AsyncOperationStatus.Succeeded;
        Addressables.Release(initializeHandle);

        if (!addressablesInitialized)
        {
            Debug.LogError("Addressables initialization failed. Gameplay will continue without addressable effects or the platform apple.");
            menuFxReady = true;
            FlushPendingEffects();
            yield break;
        }

        yield return LoadPrefab(juiceAddress, prefab =>
        {
            PrefabPool pool = GetOrCreatePool(prefab, "FX " + juiceAddress, EffectPrewarmCount, EffectMaxInactive);
            effectPools[juiceAddress] = pool;
        });

        menuFxReady = true;
        FlushPendingEffects();
    }

    public IEnumerator PrepareGameplayAssets()
    {
        while (!menuFxReady)
        {
            yield return null;
        }

        if (gameplayReleaseRoutine != null)
        {
            yield return gameplayReleaseRoutine;
            gameplayReleaseRoutine = null;
        }

        if (gameplayAssetsReady)
        {
            yield break;
        }

        dissolvablePiecePrefab = Resources.Load<GameObject>("DissolvablePiece");
        if (dissolvablePiecePrefab != null)
        {
            GetOrCreatePool(dissolvablePiecePrefab, "Projectile DissolvablePiece", DissolvablePrewarmCount, DissolvableMaxInactive);
        }
        else
        {
            Debug.LogError("Resources/DissolvablePiece.prefab is missing. Sliced pieces will use the timed destroy fallback.");
        }

        if (!addressablesInitialized)
        {
            gameplayAssetsReady = true;
            yield break;
        }

        yield return LoadPrefab(explosionAddress, prefab =>
        {
            PrefabPool pool = GetOrCreatePool(prefab, "FX " + explosionAddress, EffectPrewarmCount, EffectMaxInactive);
            effectPools[explosionAddress] = pool;
        });

        yield return LoadPrefab(appleAddress, prefab =>
        {
            platformApplePrefab = prefab;
            GetOrCreatePool(prefab, "Projectile " + appleAddress, ProjectilePrewarmCount, ProjectileMaxInactive);
        });

        gameplayAssetsReady = true;
        FlushPendingEffects();
    }

    public void RegisterProjectilePrefabs(GameObject[] fruitPrefabs, GameObject[] bombPrefabs)
    {
        RegisterProjectileArray(fruitPrefabs);
        RegisterProjectileArray(bombPrefabs);
        if (platformApplePrefab != null)
        {
            GetOrCreatePool(platformApplePrefab, "Projectile " + appleAddress, ProjectilePrewarmCount, ProjectileMaxInactive);
        }
    }

    public GameObject GetProjectile(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null)
        {
            return null;
        }

        return GetOrCreatePool(prefab, "Projectile " + prefab.name, ProjectilePrewarmCount, ProjectileMaxInactive)
            .Get(position, rotation);
    }

    public bool ReturnProjectile(GameObject instanceToReturn)
    {
        return ReturnToPool(instanceToReturn);
    }

    public DissolvablePiece GetDissolvablePiece(Mesh mesh, Material[] materials, Vector3 position, Quaternion rotation, Vector3 scale, float force)
    {
        if (mesh == null || dissolvablePiecePrefab == null)
        {
            return null;
        }

        GameObject instance = GetOrCreatePool(dissolvablePiecePrefab, "Projectile DissolvablePiece", DissolvablePrewarmCount, DissolvableMaxInactive)
            .Get(position, rotation);
        DissolvablePiece piece = instance.GetComponent<DissolvablePiece>();
        if (piece == null)
        {
            ReturnToPool(instance);
            return null;
        }

        piece.Initialize(mesh, materials, position, rotation, scale, force);
        return piece;
    }

    public void PlayEffect(string address, Vector3 position)
    {
        if (string.IsNullOrEmpty(address) || isQuitting)
        {
            return;
        }

        if (!effectPools.TryGetValue(address, out PrefabPool pool))
        {
            if (pendingEffects.Count < PendingEffectLimit)
            {
                pendingEffects.Add(new EffectRequest(address, position));
            }

            return;
        }

        GameObject effect = pool.Get(position, Quaternion.identity);
        PooledObjectState state = effect.GetComponent<PooledObjectState>();
        if (state == null || state.ParticleSystems.Length == 0)
        {
            StartCoroutine(ReturnEffectAfterDelay(pool, effect, 2f));
            return;
        }

        state.RestartParticles();
        StartCoroutine(ReturnEffectWhenFinished(pool, effect, state));
    }

    private void RegisterProjectileArray(GameObject[] prefabs)
    {
        if (prefabs == null)
        {
            return;
        }

        for (int i = 0; i < prefabs.Length; i++)
        {
            if (prefabs[i] != null)
            {
                GetOrCreatePool(prefabs[i], "Projectile " + prefabs[i].name, ProjectilePrewarmCount, ProjectileMaxInactive);
            }
        }
    }

    private IEnumerator LoadPrefab(string address, Action<GameObject> onLoaded)
    {
        if (loadedPrefabs.TryGetValue(address, out GameObject cachedPrefab))
        {
            onLoaded?.Invoke(cachedPrefab);
            yield break;
        }

        AsyncOperationHandle<GameObject> handle = Addressables.LoadAssetAsync<GameObject>(address);
        yield return handle;
        if (handle.Status == AsyncOperationStatus.Succeeded && handle.Result != null)
        {
            assetHandles[address] = handle;
            loadedPrefabs[address] = handle.Result;
            onLoaded?.Invoke(handle.Result);
        }
        else
        {
            Debug.LogError("Addressables could not load '" + address + "'. This build will use the remaining available content.");
            Addressables.Release(handle);
        }
    }

    private PrefabPool GetOrCreatePool(GameObject prefab, string poolName, int initialSize, int maxInactive)
    {
        if (poolsByPrefab.TryGetValue(prefab, out PrefabPool existingPool))
        {
            return existingPool;
        }

        PrefabPool pool = new PrefabPool(this, prefab, poolName, initialSize, maxInactive);
        poolsByPrefab.Add(prefab, pool);
        pool.Prewarm(initialSize);
        return pool;
    }

    private bool ReturnToPool(GameObject instanceToReturn)
    {
        if (instanceToReturn == null || !poolsByInstance.TryGetValue(instanceToReturn, out PrefabPool pool))
        {
            return false;
        }

        pool.Return(instanceToReturn);
        return true;
    }

    private IEnumerator ReturnEffectWhenFinished(PrefabPool pool, GameObject effect, PooledObjectState state)
    {
        float timeout = 0f;
        yield return null;
        while (effect != null && effect.activeSelf && state.HasLiveParticles() && timeout < 10f)
        {
            timeout += Time.unscaledDeltaTime;
            yield return null;
        }

        if (effect != null)
        {
            pool.Return(effect);
        }
    }

    private IEnumerator ReturnEffectAfterDelay(PrefabPool pool, GameObject effect, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (effect != null)
        {
            pool.Return(effect);
        }
    }

    private IEnumerator ReleaseGameplayContext()
    {
        gameplayAssetsReady = false;
        List<PrefabPool> poolsToDispose = new List<PrefabPool>();
        foreach (KeyValuePair<GameObject, PrefabPool> pair in poolsByPrefab)
        {
            if (pair.Value.IsGameplayPool || pair.Key == GetLoadedPrefab(explosionAddress) || pair.Key == platformApplePrefab)
            {
                poolsToDispose.Add(pair.Value);
            }
        }

        for (int i = 0; i < poolsToDispose.Count; i++)
        {
            RemoveAndDisposePool(poolsToDispose[i]);
        }

        yield return null;

        ReleaseAddressable(explosionAddress);
        ReleaseAddressable(appleAddress);
        platformApplePrefab = null;
        gameplayReleaseRoutine = null;
    }

    private void RemoveAndDisposePool(PrefabPool pool)
    {
        if (pool == null)
        {
            return;
        }

        poolsByPrefab.Remove(pool.Prefab);
        List<string> effectAddressesToRemove = new List<string>();
        foreach (KeyValuePair<string, PrefabPool> pair in effectPools)
        {
            if (pair.Value == pool)
            {
                effectAddressesToRemove.Add(pair.Key);
            }
        }

        for (int i = 0; i < effectAddressesToRemove.Count; i++)
        {
            effectPools.Remove(effectAddressesToRemove[i]);
        }

        pool.Dispose();
    }

    private GameObject GetLoadedPrefab(string address)
    {
        loadedPrefabs.TryGetValue(address, out GameObject prefab);
        return prefab;
    }

    private void ReleaseAddressable(string address)
    {
        if (string.IsNullOrEmpty(address))
        {
            return;
        }

        loadedPrefabs.Remove(address);
        if (assetHandles.TryGetValue(address, out AsyncOperationHandle<GameObject> handle))
        {
            Addressables.Release(handle);
            assetHandles.Remove(address);
        }
    }

    private void FlushPendingEffects()
    {
        if (!menuFxReady && !gameplayAssetsReady)
        {
            return;
        }

        for (int i = 0; i < pendingEffects.Count; i++)
        {
            EffectRequest request = pendingEffects[i];
            if (effectPools.ContainsKey(request.Address))
            {
                PlayEffect(request.Address, request.Position);
            }
        }

        pendingEffects.Clear();
    }

    private void OnActiveSceneChanged(Scene previous, Scene next)
    {
        if (previous.name == "PlayScene" && next.name == "MainMenu")
        {
            if (gameplayReleaseRoutine != null)
            {
                StopCoroutine(gameplayReleaseRoutine);
            }

            gameplayReleaseRoutine = StartCoroutine(ReleaseGameplayContext());
        }
    }

    private void OnApplicationQuit()
    {
        isQuitting = true;
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;

        List<PrefabPool> poolsToDispose = new List<PrefabPool>(poolsByPrefab.Values);
        for (int i = 0; i < poolsToDispose.Count; i++)
        {
            RemoveAndDisposePool(poolsToDispose[i]);
        }

        foreach (AsyncOperationHandle<GameObject> handle in assetHandles.Values)
        {
            Addressables.Release(handle);
        }

        assetHandles.Clear();
        loadedPrefabs.Clear();
    }

    private sealed class PrefabPool
    {
        private readonly RuntimePoolService owner;
        private readonly Queue<GameObject> inactiveInstances = new Queue<GameObject>();
        private readonly HashSet<GameObject> activeInstances = new HashSet<GameObject>();
        private readonly Transform poolRoot;
        private readonly int maxInactive;

        internal GameObject Prefab { get; }
        internal string PoolName { get; }
        internal bool IsGameplayPool { get; }

        internal PrefabPool(RuntimePoolService owner, GameObject prefab, string poolName, int initialSize, int maxInactive)
        {
            this.owner = owner;
            Prefab = prefab;
            PoolName = poolName;
            this.maxInactive = maxInactive;
            IsGameplayPool = poolName.StartsWith("Projectile ", StringComparison.Ordinal) || poolName.Contains("explosion");

            GameObject root = new GameObject(poolName + " Pool");
            root.transform.SetParent(owner.transform, false);
            poolRoot = root.transform;
        }

        internal void Prewarm(int targetInactive)
        {
            int target = Mathf.Min(targetInactive, maxInactive);
            while (inactiveInstances.Count < target)
            {
                CreateInactiveInstance();
            }
        }

        internal GameObject Get(Vector3 position, Quaternion rotation)
        {
            GameObject instance;
            if (inactiveInstances.Count > 0)
            {
                instance = inactiveInstances.Dequeue();
            }
            else
            {
                instance = CreateInstance();
            }

            activeInstances.Add(instance);
            PooledObjectState state = instance.GetComponent<PooledObjectState>();
            state.ResetForRent(position, rotation);
            return instance;
        }

        internal void Return(GameObject instance)
        {
            if (instance == null || !activeInstances.Remove(instance))
            {
                return;
            }

            PooledObjectState state = instance.GetComponent<PooledObjectState>();
            if (inactiveInstances.Count >= maxInactive)
            {
                owner.poolsByInstance.Remove(instance);
                UnityEngine.Object.Destroy(instance);
                return;
            }

            state.PrepareForPool(poolRoot);
            inactiveInstances.Enqueue(instance);
        }

        internal void Dispose()
        {
            foreach (GameObject instance in activeInstances)
            {
                if (instance != null)
                {
                    owner.poolsByInstance.Remove(instance);
                    UnityEngine.Object.Destroy(instance);
                }
            }

            while (inactiveInstances.Count > 0)
            {
                GameObject instance = inactiveInstances.Dequeue();
                if (instance != null)
                {
                    owner.poolsByInstance.Remove(instance);
                    UnityEngine.Object.Destroy(instance);
                }
            }

            activeInstances.Clear();
            if (poolRoot != null)
            {
                UnityEngine.Object.Destroy(poolRoot.gameObject);
            }
        }

        private void CreateInactiveInstance()
        {
            GameObject instance = CreateInstance();
            PooledObjectState state = instance.GetComponent<PooledObjectState>();
            state.PrepareForPool(poolRoot);
            inactiveInstances.Enqueue(instance);
        }

        private GameObject CreateInstance()
        {
            GameObject instance = UnityEngine.Object.Instantiate(Prefab, poolRoot);
            instance.name = Prefab.name + " (Pooled)";
            PooledObjectState state = instance.GetComponent<PooledObjectState>();
            if (state == null)
            {
                state = instance.AddComponent<PooledObjectState>();
            }

            instance.SetActive(false);
            owner.poolsByInstance[instance] = this;
            return instance;
        }
    }

    private readonly struct EffectRequest
    {
        internal readonly string Address;
        internal readonly Vector3 Position;

        internal EffectRequest(string address, Vector3 position)
        {
            Address = address;
            Position = position;
        }
    }
}
