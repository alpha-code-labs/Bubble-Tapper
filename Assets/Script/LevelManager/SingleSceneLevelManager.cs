using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;

[System.Serializable]
public class LevelData
{
    [Header("Level Info")]
    public int levelNumber;
    public string levelName;

    [Header("Bubble Settings")]
    public int numberOfBubbles = 10;
    public float spawnDelay = 1f;
    public float downwardSpeed = 2f;
    public int maxMissedBubbles = 3;

    [Header("Spawner Settings")]
    public GameObject[] bubblePrefabs;
    public bool useBlackBubbles = false;
    public int blackBubbleCount = 0;
    public float blackBubbleSpawnDelay = 3f;

    [Header("UI Settings")]
    public bool useCountdown = true;
    public float countdownDuration = 3f;

    [Header("Special Features")]
    public bool enableFreezeButton = false;
    public int freezeUses = 1;
}

public class SingleSceneLevelManager : MonoBehaviour
{
    public static SingleSceneLevelManager instance;

    [Header("Level Configuration")]
    public LevelData[] levels;
    public int currentLevelIndex = 0;

    [Header("Game State")]
    private int poppedCount = 0;
    private int missedCount = 0;
    private int totalBubblesSpawned = 0;
    private int totalBubblesEnded = 0;
    private bool gameEnded = false;
    private bool gameOver = false;
    private bool spawningComplete = false;

    [Header("UI References")]
    public TMP_Text bubbleCountText;
    public TMP_Text levelDisplayText;
    public TMP_Text countdownText;
    public GameObject congratsPanel;
    public GameObject losePanel;
    public GameObject levelCompletePanel;
    public GameObject gameCompletePanel;
    public Image[] heartIcons;
    public Button nextLevelButton;
    public Button retryButton;
    public Button homeButton;

    [Header("Spawning")]
    public Transform leftSpawnPoint;
    public Transform rightSpawnPoint;
    public SimplifiedBubbleSpawner bubbleSpawner;
    public BlackBubbleSpawner blackBubbleSpawner;

    [Header("Freeze System")]
    public FreezeButtonUI freezeButtonUI;

    private Coroutine currentSpawningCoroutine;
    private Coroutine currentBlackBubbleCoroutine;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        InitializeGame();
        StartLevel(currentLevelIndex);
    }

    void InitializeGame()
    {
        // Hide all panels initially
        congratsPanel.SetActive(false);
        losePanel.SetActive(false);
        levelCompletePanel.SetActive(false);
        gameCompletePanel.SetActive(false);

        // Setup UI
        UpdateBubbleUI();
        UpdateLevelDisplay();
    }

    public void StartLevel(int levelIndex)
    {
        if (levelIndex >= levels.Length)
        {
            ShowGameComplete();
            return;
        }

        currentLevelIndex = levelIndex;
        LevelData currentLevel = levels[currentLevelIndex];

        // Reset game state
        poppedCount = 0;
        missedCount = 0;
        totalBubblesSpawned = 0;
        totalBubblesEnded = 0;
        gameEnded = false;
        gameOver = false;
        spawningComplete = false;

        // Update UI
        UpdateBubbleUI();
        UpdateLevelDisplay();
        UpdateHeartDisplay();

        // Setup freeze button
        SetupFreezeButton(currentLevel);

        // Clear any existing bubbles
        DestroyActiveBubbles();

        // Stop any existing spawning
        StopAllSpawning();

        // Start level
        Debug.Log($"🎮 Starting Level {currentLevel.levelNumber}: {currentLevel.levelName}");

        if (currentLevel.useCountdown && countdownText != null)
        {
            currentSpawningCoroutine = StartCoroutine(CountdownAndSpawn(currentLevel));
        }
        else
        {
            currentSpawningCoroutine = StartCoroutine(SpawnBubbles(currentLevel));
        }
    }

    void SetupFreezeButton(LevelData levelData)
    {
        if (freezeButtonUI != null)
        {
            if (levelData.enableFreezeButton)
            {
                freezeButtonUI.EnableButton();
                // If your FreezeButtonUI has a method to set uses, uncomment and adjust the method name:
                // freezeButtonUI.SetRemainingUses(levelData.freezeUses);
                Debug.Log($"✅ Freeze button enabled for Level {levelData.levelNumber} with {levelData.freezeUses} uses");
            }
            else
            {
                freezeButtonUI.DisableButton();
                Debug.Log($"❌ Freeze button disabled for Level {levelData.levelNumber}");
            }
        }
    }

    bool IsAnyFreezeActive()
    {
        bool timeFreezeActive = TimeFreezeBall.isTimeFrozen;
        bool manualFreezeActive = FreezeButtonUI.isManualFreeze;
        return timeFreezeActive || manualFreezeActive;
    }

    IEnumerator CountdownAndSpawn(LevelData levelData)
    {
        // Show countdown text
        countdownText.gameObject.SetActive(true);

        // Countdown
        for (int i = (int)levelData.countdownDuration; i > 0; i--)
        {
            while (IsAnyFreezeActive())
            {
                yield return new WaitForSeconds(0.1f);
            }

            countdownText.text = i.ToString();
            countdownText.fontSize = 100f;

            StartCoroutine(AnimateCountdownNumber());

            float waitTime = 0f;
            while (waitTime < 1f)
            {
                if (!IsAnyFreezeActive())
                {
                    waitTime += Time.deltaTime;
                }
                yield return null;
            }
        }

        while (IsAnyFreezeActive())
        {
            yield return new WaitForSeconds(0.1f);
        }

        // Show "GO!"
        countdownText.text = "GO!";
        countdownText.fontSize = 120f;
        StartCoroutine(AnimateCountdownNumber());

        float goWaitTime = 0f;
        while (goWaitTime < 0.5f)
        {
            if (!IsAnyFreezeActive())
            {
                goWaitTime += Time.deltaTime;
            }
            yield return null;
        }

        // Hide countdown text
        countdownText.gameObject.SetActive(false);

        // Start spawning bubbles
        currentSpawningCoroutine = StartCoroutine(SpawnBubbles(levelData));
    }

    IEnumerator AnimateCountdownNumber()
    {
        Vector3 originalScale = countdownText.transform.localScale;
        Vector3 bigScale = originalScale * 1.3f;

        // Scale up
        float duration = 0.2f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (!IsAnyFreezeActive())
            {
                elapsed += Time.deltaTime;
            }
            float t = elapsed / duration;
            countdownText.transform.localScale = Vector3.Lerp(originalScale, bigScale, t);
            yield return null;
        }

        // Scale back down
        elapsed = 0f;
        while (elapsed < duration)
        {
            if (!IsAnyFreezeActive())
            {
                elapsed += Time.deltaTime;
            }
            float t = elapsed / duration;
            countdownText.transform.localScale = Vector3.Lerp(bigScale, originalScale, t);
            yield return null;
        }

        countdownText.transform.localScale = originalScale;
    }

    IEnumerator SpawnBubbles(LevelData levelData)
    {
        // Start black bubble spawning if enabled
        if (levelData.useBlackBubbles && blackBubbleSpawner != null)
        {
            currentBlackBubbleCoroutine = StartCoroutine(SpawnBlackBubbles(levelData));
        }

        // Check if level has bubble prefabs assigned
        if (levelData.bubblePrefabs == null || levelData.bubblePrefabs.Length == 0)
        {
            Debug.LogError($"Level {levelData.levelNumber} has no bubble prefabs assigned! Please assign bubblePrefabs in the LevelData.");
            yield break;
        }

        // Spawn regular bubbles
        for (int i = 0; i < levelData.numberOfBubbles; i++)
        {
            if (gameOver) yield break;

            while (IsAnyFreezeActive())
            {
                yield return new WaitForSeconds(0.1f);
            }

            // Use the bubble spawner to spawn random bubbles from level's bubble array
            GameObject bubble = null;
            if (bubbleSpawner != null)
            {
                bubble = bubbleSpawner.SpawnRandomBubbleFromArray(levelData.bubblePrefabs, levelData.downwardSpeed);
            }

            if (bubble != null)
            {
                RegisterBubbleSpawned();
            }
            else
            {
                Debug.LogWarning($"Failed to spawn bubble for Level {levelData.levelNumber}!");
            }

            // Wait for spawn delay
            float delayTime = 0f;
            while (delayTime < levelData.spawnDelay)
            {
                if (!IsAnyFreezeActive())
                {
                    delayTime += Time.deltaTime;
                }
                yield return null;
            }
        }

        SpawningComplete();
    }

    IEnumerator SpawnBlackBubbles(LevelData levelData)
    {
        for (int i = 0; i < levelData.blackBubbleCount; i++)
        {
            if (gameOver) yield break;

            while (IsAnyFreezeActive())
            {
                yield return new WaitForSeconds(0.1f);
            }

            // Spawn black bubble manually since SpawnSingleBlackBubble() doesn't exist
            if (blackBubbleSpawner != null)
            {
                // Try to access the black bubble prefab from the spawner
                // You'll need to adjust this based on your BlackBubbleSpawner structure
                SpawnBlackBubbleManually();
            }

            // Wait for black bubble spawn delay
            float delayTime = 0f;
            while (delayTime < levelData.blackBubbleSpawnDelay)
            {
                if (!IsAnyFreezeActive())
                {
                    delayTime += Time.deltaTime;
                }
                yield return null;
            }
        }
    }

    void SpawnBlackBubbleManually()
    {
        // Use the bubble spawner to spawn black bubbles
        if (bubbleSpawner != null)
        {
            GameObject blackBubble = bubbleSpawner.SpawnBlackBubble(levels[currentLevelIndex].downwardSpeed);

            if (blackBubble != null)
            {
                RegisterBubbleSpawned();
                Debug.Log("Black bubble spawned successfully");
            }
            else
            {
                Debug.LogWarning("Failed to spawn black bubble - check if blackBubblePrefab is assigned in SimplifiedBubbleSpawner");
            }
        }
        else
        {
            Debug.LogError("BubbleSpawner reference is null!");
        }
    }

    public void RegisterBubbleSpawned()
    {
        totalBubblesSpawned++;
    }

    public void RegisterBubbleEnded()
    {
        totalBubblesEnded++;

        if (spawningComplete && totalBubblesEnded == totalBubblesSpawned && !gameEnded)
        {
            CheckLevelComplete();
        }
    }

    public void SpawningComplete()
    {
        spawningComplete = true;
        StartCoroutine(WaitForAllBubblesToEnd());
    }

    private IEnumerator WaitForAllBubblesToEnd()
    {
        while (totalBubblesEnded < totalBubblesSpawned)
        {
            yield return null;
        }

        if (!gameEnded)
        {
            CheckLevelComplete();
        }
    }

    void CheckLevelComplete()
    {
        LevelData currentLevel = levels[currentLevelIndex];

        if (missedCount >= currentLevel.maxMissedBubbles)
        {
            LoseGame();
        }
        else
        {
            CompleteLevel();
        }
    }

    public void BubblePopped()
    {
        if (gameEnded) return;
        poppedCount++;
        UpdateBubbleUI();
        Debug.Log($"Bubble popped! Total: {poppedCount}");
    }

    public void BubbleMissed()
    {
        if (gameEnded) return;

        LevelData currentLevel = levels[currentLevelIndex];
        missedCount++;
        Debug.Log($"💔 Missed Bubble! Total missed: {missedCount}/{currentLevel.maxMissedBubbles}");

        UpdateHeartDisplay();
        StartCoroutine(ScreenShake());

        if (missedCount >= currentLevel.maxMissedBubbles)
        {
            LoseGame();
        }
    }

    void UpdateHeartDisplay()
    {
        if (heartIcons == null || heartIcons.Length == 0) return;

        LevelData currentLevel = levels[currentLevelIndex];
        int heartsRemaining = currentLevel.maxMissedBubbles - missedCount;

        for (int i = 0; i < heartIcons.Length; i++)
        {
            if (heartIcons[i] != null)
            {
                heartIcons[i].enabled = i < heartsRemaining;

                if (heartsRemaining <= 1 && heartIcons[i].enabled)
                {
                    heartIcons[i].color = Color.red;
                }
                else if (heartIcons[i].enabled)
                {
                    heartIcons[i].color = Color.white;
                }
            }
        }
    }

    IEnumerator ScreenShake()
    {
        if (Camera.main == null) yield break;

        Vector3 originalPos = Camera.main.transform.position;
        float shakeDuration = 0.3f;
        float shakeIntensity = 0.1f;

        float elapsed = 0f;
        while (elapsed < shakeDuration)
        {
            float x = Random.Range(-shakeIntensity, shakeIntensity);
            float y = Random.Range(-shakeIntensity, shakeIntensity);

            Camera.main.transform.position = originalPos + new Vector3(x, y, 0);
            elapsed += Time.deltaTime;
            yield return null;
        }

        Camera.main.transform.position = originalPos;
    }

    public void LoseGame()
    {
        if (gameEnded) return;

        gameOver = true;
        gameEnded = true;
        Debug.Log("💀 You lost!");

        if (freezeButtonUI != null)
            freezeButtonUI.DisableButton();

        StopAllSpawning();
        losePanel.SetActive(true);
        DestroyActiveBubbles();
    }

    void CompleteLevel()
    {
        if (gameEnded) return;

        gameEnded = true;
        gameOver = true;

        if (freezeButtonUI != null)
            freezeButtonUI.DisableButton();

        StopAllSpawning();

        // Check if this is the last level
        if (currentLevelIndex >= levels.Length - 1)
        {
            ShowGameComplete();
        }
        else
        {
            ShowLevelComplete();
        }

        // Save progress
        SaveLevelProgress();
    }

    void ShowLevelComplete()
    {
        StartCoroutine(AnimateLevelCompletePanel());
    }

    void ShowGameComplete()
    {
        StartCoroutine(AnimateGameCompletePanel());
    }

    IEnumerator AnimateLevelCompletePanel()
    {
        CanvasGroup cg = levelCompletePanel.GetComponent<CanvasGroup>();
        if (cg == null)
        {
            cg = levelCompletePanel.AddComponent<CanvasGroup>();
        }

        cg.alpha = 0;
        levelCompletePanel.SetActive(true);

        float duration = 2f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            cg.alpha = Mathf.SmoothStep(0f, 1f, t / duration);
            yield return null;
        }
        cg.alpha = 1f;
    }

    IEnumerator AnimateGameCompletePanel()
    {
        CanvasGroup cg = gameCompletePanel.GetComponent<CanvasGroup>();
        if (cg == null)
        {
            cg = gameCompletePanel.AddComponent<CanvasGroup>();
        }

        cg.alpha = 0;
        gameCompletePanel.SetActive(true);

        float duration = 2f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            cg.alpha = Mathf.SmoothStep(0f, 1f, t / duration);
            yield return null;
        }
        cg.alpha = 1f;
    }

    void UpdateBubbleUI()
    {
        if (bubbleCountText != null)
            bubbleCountText.text = $"{poppedCount}";
    }

    void UpdateLevelDisplay()
    {
        if (levelDisplayText != null && currentLevelIndex < levels.Length)
        {
            LevelData currentLevel = levels[currentLevelIndex];
            levelDisplayText.text = $"Level {currentLevel.levelNumber}: {currentLevel.levelName}";
        }
    }

    void StopAllSpawning()
    {
        if (currentSpawningCoroutine != null)
        {
            StopCoroutine(currentSpawningCoroutine);
            currentSpawningCoroutine = null;
        }

        if (currentBlackBubbleCoroutine != null)
        {
            StopCoroutine(currentBlackBubbleCoroutine);
            currentBlackBubbleCoroutine = null;
        }

        if (blackBubbleSpawner != null)
        {
            blackBubbleSpawner.StopSpawning();
        }
    }

    void DestroyActiveBubbles()
    {
        // Destroy regular bubbles
        Bubble[] bubbles = FindObjectsOfType<Bubble>();
        foreach (Bubble bubble in bubbles)
        {
            if (bubble != null)
                Destroy(bubble.gameObject);
        }

        // Destroy black bubbles
        BlackBubble[] blackBubbles = FindObjectsOfType<BlackBubble>();
        foreach (BlackBubble blackBubble in blackBubbles)
        {
            if (blackBubble != null)
                Destroy(blackBubble.gameObject);
        }

        Debug.Log("All active bubbles destroyed");
    }

    void SaveLevelProgress()
    {
        int unlockedLevel = PlayerPrefs.GetInt("UnlockedLevel", 1);
        LevelData currentLevel = levels[currentLevelIndex];

        if (currentLevel.levelNumber >= unlockedLevel)
        {
            PlayerPrefs.SetInt("UnlockedLevel", currentLevel.levelNumber + 1);
            PlayerPrefs.Save();
        }
    }

    // UI Button Methods
    public void NextLevel()
    {
        levelCompletePanel.SetActive(false);
        StartLevel(currentLevelIndex + 1);
    }

    public void RetryLevel()
    {
        losePanel.SetActive(false);
        StartLevel(currentLevelIndex);
    }

    public void GoToMainMenu()
    {
        // Load main menu scene or implement menu logic
        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
    }

    // Public methods for external access
    public int GetCurrentLevel()
    {
        return currentLevelIndex;
    }

    public LevelData GetCurrentLevelData()
    {
        if (currentLevelIndex < levels.Length)
            return levels[currentLevelIndex];
        return null;
    }

    public void SetLevel(int levelIndex)
    {
        if (levelIndex >= 0 && levelIndex < levels.Length)
        {
            StartLevel(levelIndex);
        }
    }
}