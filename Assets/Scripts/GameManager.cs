using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    // Iterables
    public int lifes;
    public int score = 0;

    // UI updating
    public GameObject[] lifeUI;
    public TextMeshProUGUI scoreUi;

    // Damage feedback
    [SerializeField, Range(0f, 1f)] private float damageFlashAlpha = 0.75f;
    [SerializeField, Min(0f)] private float damageFlashDuration = 0.75f;
    private RawImage damageFlashImage;
    private Coroutine damageFlashCoroutine;

    // Combo logic
    private float comboEndTime = 0.8f;
    private float comboTimer;
    private bool inCombo;
    private int scoreToAdd;

    // Difficulty ( 0 -> 4 )
    public int difficulty;

    private void Start()
    {
        CreateDamageFlashOverlay();

        if (DifficultyTransfert.Instance != null)
        {
            // Transférer la valeur stockée dans la variable locale 'difficulty'
            difficulty = DifficultyTransfert.Instance.difficultyLevel;
        }

        lifes = lifeUI.Length;

        foreach (GameObject life in lifeUI)
        {
            life.SetActive(true);
        }

        inCombo = false;
        scoreToAdd = 1;
        comboTimer = comboEndTime;
    }

    private void Update()
    {
        if (lifes <= 0)
        {
            Debug.Log("Game Over");
            SceneManager.LoadScene("MainMenu");
        }

        ManageCombo();
    }

    public void LoseLife()
    {
        if (lifes <= 0) { return; }
        lifes--;
        lifeUI[lifes].SetActive(false);
        TriggerDamageFlash();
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

    // On difficulty 0 and 1, missing a fruit doesn't lose a life
    public void FruitFall()
    {
        if (difficulty >= 2)
        {
            LoseLife();
        }
    }

    public void GainScore()
    {
        if (inCombo)
        {
            scoreToAdd++;
        }
        else
        {
            scoreToAdd = 1;
            inCombo = true;
            comboTimer = comboEndTime;
        }
    }

    private void ManageCombo()
    {
        if (comboTimer <= 0 && inCombo)
        {
            inCombo = false;

            // Add score at the end of the combo
            if(scoreToAdd == 1)
            {
                score++; // No combo
            }
            else
            {
                score += scoreToAdd * 2; // Combo multiplier
            }
            scoreUi.text = "" + score; // Update UI accordingly
        }
        else
        {
            comboTimer -= Time.deltaTime;
            if (comboTimer <= 0) { comboTimer = 0; }
        }
    }
}
