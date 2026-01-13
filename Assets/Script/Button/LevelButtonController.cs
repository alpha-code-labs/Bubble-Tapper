using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class LevelButtonController : MonoBehaviour
{
    [Header("Level Info")]
    public int levelNumber;
    public int buildIndex;
    public bool isUnlocked;

    [Header("Visual Elements")]
    public Image buttonBackground;
    public TMP_Text levelText;
    public GameObject lockIcon;
    public GameObject[] stars; // For star rating system

    [Header("Animation")]
    public bool animateOnEnable = true;
    public float animationDelay = 0f;

    private Button button;
    private Vector3 originalScale;

    void Awake()
    {
        button = GetComponent<Button>();
        originalScale = transform.localScale;

        // Auto-find components if not assigned
        if (buttonBackground == null)
            buttonBackground = GetComponent<Image>();

        if (levelText == null)
            levelText = GetComponentInChildren<TMP_Text>();
    }

    void Start()
    {
        if (animateOnEnable)
        {
            StartCoroutine(AnimateEntry());
        }
    }

    public void SetupLevel(int level, int sceneIndex, int unlockedLevel)
    {
        levelNumber = level;
        buildIndex = sceneIndex;
        isUnlocked = sceneIndex <= unlockedLevel;

        UpdateVisuals();
        SetupButton();
    }

    void UpdateVisuals()
    {
        // Update level text
        if (levelText != null)
        {
            if (isUnlocked)
            {
                levelText.text = levelNumber.ToString();
                levelText.color = Color.white;
            }
            else
            {
                levelText.text = "🔒";
                levelText.color = Color.gray;
            }
        }

        // Update button background
        if (buttonBackground != null)
        {
            buttonBackground.color = isUnlocked ? Color.white : new Color(0.5f, 0.5f, 0.5f, 0.8f);
        }

        // Show/hide lock icon
        if (lockIcon != null)
        {
            lockIcon.SetActive(!isUnlocked);
        }

        // Update stars based on completion (you can expand this)
        UpdateStars();
    }

    void UpdateStars()
    {
        if (stars == null || stars.Length == 0) return;

        // Get level completion data (you can expand this system)
        int starsEarned = PlayerPrefs.GetInt($"Level_{levelNumber}_Stars", 0);

        for (int i = 0; i < stars.Length; i++)
        {
            if (stars[i] != null)
            {
                stars[i].SetActive(i < starsEarned);
            }
        }
    }

    void SetupButton()
    {
        if (button == null) return;

        button.interactable = isUnlocked;

        // Clear existing listeners
        button.onClick.RemoveAllListeners();

        if (isUnlocked)
        {
            button.onClick.AddListener(LoadLevel);
            button.onClick.AddListener(PlayClickSound);
        }
        else
        {
            button.onClick.AddListener(PlayLockedSound);
        }
    }

    public void LoadLevel()
    {
        if (!isUnlocked)
        {
            Debug.Log($"Level {levelNumber} is locked!");
            return;
        }

        Debug.Log($"Loading Level {levelNumber} (Build Index: {buildIndex})");

        // Add loading animation if needed
        StartCoroutine(LoadLevelWithAnimation());
    }

    System.Collections.IEnumerator LoadLevelWithAnimation()
    {
        // Button press animation
        StartCoroutine(ButtonPressAnimation());

        // Wait for animation
        yield return new WaitForSeconds(0.2f);

        // Load the scene
        if (buildIndex < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(buildIndex);
        }
        else
        {
            Debug.LogError($"Scene with build index {buildIndex} does not exist!");
        }
    }

    System.Collections.IEnumerator ButtonPressAnimation()
    {
        // Scale down
        float duration = 0.1f;
        Vector3 pressedScale = originalScale * 0.9f;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            transform.localScale = Vector3.Lerp(originalScale, pressedScale, t);
            yield return null;
        }

        // Scale back up
        elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            transform.localScale = Vector3.Lerp(pressedScale, originalScale, t);
            yield return null;
        }

        transform.localScale = originalScale;
    }

    System.Collections.IEnumerator AnimateEntry()
    {
        // Wait for delay
        yield return new WaitForSeconds(animationDelay);

        // Start from small scale
        transform.localScale = Vector3.zero;

        // Animate to full scale
        float duration = 0.3f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            // Bounce easing
            float easedT = EaseOutBounce(t);
            transform.localScale = Vector3.Lerp(Vector3.zero, originalScale, easedT);

            yield return null;
        }

        transform.localScale = originalScale;
    }

    float EaseOutBounce(float t)
    {
        if (t < (1f / 2.75f))
        {
            return 7.5625f * t * t;
        }
        else if (t < (2f / 2.75f))
        {
            return 7.5625f * (t -= (1.5f / 2.75f)) * t + 0.75f;
        }
        else if (t < (2.5f / 2.75f))
        {
            return 7.5625f * (t -= (2.25f / 2.75f)) * t + 0.9375f;
        }
        else
        {
            return 7.5625f * (t -= (2.625f / 2.75f)) * t + 0.984375f;
        }
    }

    void PlayClickSound()
    {
        // Add sound effect here
        Debug.Log($"🔊 Play click sound for level {levelNumber}");
    }

    void PlayLockedSound()
    {
        // Add locked sound effect here
        Debug.Log("🔒 Play locked sound");
    }

    // Method to unlock this level (can be called externally)
    public void UnlockLevel()
    {
        isUnlocked = true;
        UpdateVisuals();
        SetupButton();
    }

    // Method to set stars for this level
    public void SetStars(int starCount)
    {
        starCount = Mathf.Clamp(starCount, 0, 3);
        PlayerPrefs.SetInt($"Level_{levelNumber}_Stars", starCount);
        PlayerPrefs.Save();
        UpdateStars();
    }

    // Get completion status
    public bool IsCompleted()
    {
        return PlayerPrefs.GetInt($"Level_{levelNumber}_Stars", 0) > 0;
    }
}