using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

public enum GameState
{
    Playing,
    GameOver
}

public class GameManager : MonoBehaviour
{
    public int lifes;
    [FormerlySerializedAs("score")]
    public int currentScore;
    public GameObject[] lifeUI;
    public TextMeshProUGUI scoreUi;

    [Header("Projectiles")]
    [SerializeField, Min(1)] private int maxActiveProjectiles = 8;
    private int activeProjectileCount;

    [Header("Score UI")]
    [SerializeField, Min(0.05f)] private float scoreUiRefreshInterval = 0.15f;
    [SerializeField, Min(0f)] private float gameOverDisplayDuration = 1.5f;
    private int lastDisplayedScore = int.MinValue;
    private Coroutine scoreUiRoutine;

    [Header("Damage feedback")]
    [SerializeField, Range(0f, 1f)] private float damageFlashAlpha = 0.75f;
    [SerializeField, Min(0f)] private float damageFlashDuration = 0.75f;
    private RawImage damageFlashImage;
    private Coroutine damageFlashCoroutine;

    private const float ComboEndTime = 0.8f;
    private float comboTimer;
    private bool inCombo;
    private int scoreToAdd;
    private GameState state = GameState.Playing;

    public GameState State => state;
    public bool IsPlaying => state == GameState.Playing;
    public int ActiveProjectileCount => activeProjectileCount;
    public int MaxActiveProjectiles => maxActiveProjectiles;

    private void Start()
    {
        CreateDamageFlashOverlay();

        if (DifficultyTransfert.Instance != null)
        {
            difficulty = DifficultyTransfert.Instance.difficultyLevel;
        }

        lifes = lifeUI != null ? lifeUI.Length : 0;
        if (lifeUI != null)
        {
            foreach (GameObject life in lifeUI)
            {
                if (life != null)
                {
                    life.SetActive(true);
                }
            }
        }

        currentScore = 0;
        activeProjectileCount = 0;
        state = GameState.Playing;
        inCombo = false;
        scoreToAdd = 0;
        comboTimer = 0f;
        RefreshScoreUi(true);
        scoreUiRoutine = StartCoroutine(RefreshScoreUiPeriodically());
    }

    // Difficulty (0 -> 4), kept public for the existing fruit-miss rules.
    public int difficulty;

    private void Update()
    {
        if (IsPlaying)
        {
            ManageCombo();
        }
    }

    public void AddScore(int amount)
    {
        if (!IsPlaying || amount <= 0)
        {
            return;
        }

        currentScore += amount;
    }

    public int GetScore()
    {
        return currentScore;
    }

    public bool TryRegisterProjectile()
    {
        if (!IsPlaying || activeProjectileCount >= maxActiveProjectiles)
        {
            return false;
        }

        activeProjectileCount++;
        return true;
    }

    public void UnregisterProjectile()
    {
        if (activeProjectileCount > 0)
        {
            activeProjectileCount--;
        }
    }

    public void LoseLife()
    {
        if (!IsPlaying || lifes <= 0)
        {
            return;
        }

        lifes--;
        if (lifeUI != null && lifes < lifeUI.Length && lifeUI[lifes] != null)
        {
            lifeUI[lifes].SetActive(false);
        }

        TriggerDamageFlash();
        if (lifes == 0)
        {
            EndGame();
        }
    }

    private IEnumerator RefreshScoreUiPeriodically()
    {
        WaitForSecondsRealtime wait = new WaitForSecondsRealtime(scoreUiRefreshInterval);
        while (true)
        {
            yield return wait;
            RefreshScoreUi(false);
        }
    }

    private void RefreshScoreUi(bool force)
    {
        if (scoreUi == null || (!force && lastDisplayedScore == currentScore))
        {
            return;
        }

        scoreUi.text = currentScore.ToString();
        lastDisplayedScore = currentScore;
    }

    private void EndGame()
    {
        state = GameState.GameOver;
        RefreshScoreUi(true);
        StartCoroutine(ReturnToMenuAfterGameOver());
    }

    private IEnumerator ReturnToMenuAfterGameOver()
    {
        yield return new WaitForSecondsRealtime(gameOverDisplayDuration);
        SceneManager.LoadScene("MainMenu");
    }

    private void CreateDamageFlashOverlay()
    {
        Camera playerCamera = Camera.main;
        if (playerCamera == null)
        {
            playerCamera = FindFirstObjectByType<Camera>();
        }

        if (playerCamera == null)
        {
            Debug.LogError("Damage flash could not find the player's camera.", this);
            return;
        }

        GameObject canvasObject = new GameObject("DamageFlashCanvas", typeof(RectTransform));
        canvasObject.transform.SetParent(playerCamera.transform, false);
        canvasObject.transform.localPosition = new Vector3(0f, 0f, 0.7f);
        canvasObject.transform.localRotation = Quaternion.identity;
        canvasObject.transform.localScale = Vector3.one * 0.005f;

        Canvas overlayCanvas = canvasObject.AddComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.WorldSpace;
        overlayCanvas.worldCamera = playerCamera;
        overlayCanvas.overrideSorting = true;
        overlayCanvas.sortingOrder = short.MaxValue;

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(1200f, 1200f);

        GameObject flashObject = new GameObject("DamageFlash", typeof(RectTransform), typeof(RawImage));
        flashObject.transform.SetParent(canvasObject.transform, false);

        RectTransform flashRect = flashObject.GetComponent<RectTransform>();
        flashRect.anchorMin = Vector2.zero;
        flashRect.anchorMax = Vector2.one;
        flashRect.offsetMin = Vector2.zero;
        flashRect.offsetMax = Vector2.zero;

        damageFlashImage = flashObject.GetComponent<RawImage>();
        damageFlashImage.texture = Texture2D.whiteTexture;
        damageFlashImage.color = new Color(1f, 0f, 0f, 0f);
        damageFlashImage.raycastTarget = false;
    }

    private void TriggerDamageFlash()
    {
        if (damageFlashImage == null)
        {
            return;
        }

        if (damageFlashCoroutine != null)
        {
            StopCoroutine(damageFlashCoroutine);
        }

        damageFlashCoroutine = StartCoroutine(FadeDamageFlash());
    }

    private IEnumerator FadeDamageFlash()
    {
        damageFlashImage.color = new Color(1f, 0f, 0f, damageFlashAlpha);

        if (damageFlashDuration <= 0f)
        {
            damageFlashImage.color = new Color(1f, 0f, 0f, 0f);
            damageFlashCoroutine = null;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < damageFlashDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float alpha = Mathf.Lerp(damageFlashAlpha, 0f, elapsed / damageFlashDuration);
            damageFlashImage.color = new Color(1f, 0f, 0f, alpha);
            yield return null;
        }

        damageFlashImage.color = new Color(1f, 0f, 0f, 0f);
        damageFlashCoroutine = null;
    }

    // On difficulty 0 and 1, missing a fruit doesn't lose a life.
    public void FruitFall()
    {
        if (difficulty >= 2)
        {
            LoseLife();
        }
    }

    public void GainScore()
    {
        if (!IsPlaying)
        {
            return;
        }

        if (inCombo)
        {
            scoreToAdd++;
            AddScore(scoreToAdd == 2 ? 3 : 2);
        }
        else
        {
            scoreToAdd = 1;
            inCombo = true;
            comboTimer = ComboEndTime;
            AddScore(1);
        }
    }

    private void ManageCombo()
    {
        if (!inCombo)
        {
            return;
        }

        comboTimer -= Time.deltaTime;
        if (comboTimer <= 0f)
        {
            comboTimer = 0f;
            scoreToAdd = 0;
            inCombo = false;
        }
    }
}
