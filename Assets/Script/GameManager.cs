using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.UI;
using UnityEngine.Networking;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    private int poppedCount = 0;
    private int missedCount = 0;
    public int totalBubblesSpawned = 0;
    public int totalBubblesEnded = 0;

    public TMP_Text bubbleCountText;
    public GameObject congratsPanel;
    public GameObject losePanel;
    public GameObject[] spawner;

    private bool gameEnded = false;
    public bool gameOver = false;
    public bool spawningComplete = false;

    public int maxMissedBubbles = 3;
    public Image[] heartIcons;

    [Header("Freeze Button")]
    public FreezeButtonUI freezeButtonUI;

    [Header("Level Management")]
    public int currentLevelBuildIndex;
    public bool isLastLevel = false;

    [Header("Diamond System")]
    public int totalDiamonds = 0;
    public TMP_Text diamondCountText;

    [Header("Timer Credit System")]
    public int timerCredits = 0;
    public int winBonusCredits = 2;
    public TMP_Text timerCreditsText;
    public GameObject timerCreditsBonusUI;

    [Header("Tutorial System")]
    public GameObject tutorialPanel;
    public GameObject handIcon;
    public Image tapImage;
    public bool showTutorial = true;
    public float tutorialDisplayTime = 3f;

    // Tutorial tracking
    private bool tutorialShown = false;
    private bool firstBubbleSpawned = false;
    private Coroutine tutorialCoroutine;

    private void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(gameObject);
    }

    private void Start()
    {
        congratsPanel.SetActive(false);
        losePanel.SetActive(false);
        UpdateBubbleUI();
        UpdateHeartDisplay();

        SetupFreezeButton();
        currentLevelBuildIndex = SceneManager.GetActiveScene().buildIndex;
        Debug.Log($"Current level build index: {currentLevelBuildIndex}");

        LoadDiamonds();
        LoadTimerCredits();

        LogLevelStarted();
    }


    void LogLevelStarted()
    {
        FindObjectOfType<FirebaseAnalyticsManager>()?.LogCustomEvent("level_started", new Dictionary<string, object> {
        { "level_index", currentLevelBuildIndex },
        { "level_name", $"Level_{currentLevelBuildIndex}" },
        { "total_diamonds", totalDiamonds },
        { "timer_credits", timerCredits },
        { "unlocked_level", PlayerPrefs.GetInt("UnlockedLevel", 2) },
        { "is_tutorial_level", currentLevelBuildIndex <= 2 },
        { "session_start_time", Time.time }
    });
    }


    void SetupFreezeButton()
    {
        if (freezeButtonUI == null)
            freezeButtonUI = FindObjectOfType<FreezeButtonUI>();

        if (freezeButtonUI != null)
        {
            freezeButtonUI.EnableButton();
            Debug.Log("✅ Freeze button enabled for this level");
        }
    }

    public void RegisterBubbleSpawned()
    {
        totalBubblesSpawned++;

        if (showTutorial && !tutorialShown && !firstBubbleSpawned)
        {
            firstBubbleSpawned = true;
            StartCoroutine(ShowTutorialAfterDelay());
        }
    }

    public void RegisterBubbleEnded()
    {
        totalBubblesEnded++;

        if (spawningComplete && totalBubblesEnded == totalBubblesSpawned && !gameEnded)
        {
            if (missedCount >= maxMissedBubbles)
            {
                LoseGame();
            }
            else
            {
                ShowCongratsPanel();
            }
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
            if (missedCount >= maxMissedBubbles)
            {
                LoseGame();
            }
            else
            {
                ShowCongratsPanel();
            }
        }
    }

    public void BubblePopped()
    {
        if (gameEnded) return;

        // Hide tutorial when bubble is popped
        if (showTutorial && tutorialPanel != null && tutorialPanel.activeInHierarchy)
        {
            HideTutorialPanel();
        }
        poppedCount++;
        UpdateBubbleUI();
        Debug.Log($"Bubble popped! Total: {poppedCount}");
    }

    public void BubbleMissed()
    {
        if (gameEnded) return;
        missedCount++;
        Debug.Log("💔 Missed Bubble! Total missed: " + missedCount + "/" + maxMissedBubbles);

        UpdateHeartDisplay();
        StartCoroutine(ScreenShake());

        if (missedCount >= maxMissedBubbles)
        {
            LoseGame();
        }
    }

    void UpdateHeartDisplay()
    {
        if (heartIcons == null || heartIcons.Length == 0)
        {
            Debug.LogWarning("No heart icons assigned!");
            return;
        }

        int heartsRemaining = maxMissedBubbles - missedCount;
        Debug.Log($"Hearts remaining: {heartsRemaining} (missed: {missedCount}/{maxMissedBubbles})");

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

        StopAllSpawners();
        losePanel.SetActive(true);
        DisableSpawners();
        DestroyActiveBubbles();
    }

    void StopAllSpawners()
    {
        QuadBubbleSpawner quadSpawner = FindObjectOfType<QuadBubbleSpawner>();
        if (quadSpawner != null)
        {
            quadSpawner.StopSpawning();
            Debug.Log("GameManager: Stopped QuadBubbleSpawner");
        }

        TripleBubbleSpawner tripleSpawner = FindObjectOfType<TripleBubbleSpawner>();
        if (tripleSpawner != null)
        {
            tripleSpawner.StopSpawning();
            Debug.Log("GameManager: Stopped TripleBubbleSpawner");
        }

        ProgressiveBubbleSpawner progressiveSpawner = FindObjectOfType<ProgressiveBubbleSpawner>();
        if (progressiveSpawner != null)
        {
            progressiveSpawner.StopSpawning();
            Debug.Log("GameManager: Stopped ProgressiveBubbleSpawner");
        }

        BlackBubbleSpawner blackSpawner = FindObjectOfType<BlackBubbleSpawner>();
        if (blackSpawner != null)
        {
            blackSpawner.StopSpawning();
            Debug.Log("GameManager: Stopped BlackBubbleSpawner");
        }

        BubbleSpawner regularSpawner = FindObjectOfType<BubbleSpawner>();
        if (regularSpawner != null)
        {
            regularSpawner.StopSpawning();
            Debug.Log("GameManager: Stopped BubbleSpawner");
        }
    }

    void ShowCongratsPanel()
    {
        if (gameEnded) return;
        gameEnded = true;
        gameOver = true;

        if (freezeButtonUI != null)
            freezeButtonUI.DisableButton();

        DisableSpawners();
        SaveLevelProgress();
        AwardWinBonus();

        BubbleTapperLeaderboardManager.SubmitScore();

        StartCoroutine(AnimateWinPanel());
    }

    void AwardWinBonus()
    {
        AddTimerCredits(winBonusCredits);
        // 🚫 REMOVED: ShowTimerCreditsBonus animation - no more bonus text display
        Debug.Log($"🎉 WIN BONUS: +{winBonusCredits} Timer Credits! (Silent award)");
    }

    // 🚫 REMOVED: ShowTimerCreditsBonus method entirely

    IEnumerator AnimateWinPanel()
    {
        CanvasGroup cg = congratsPanel.GetComponent<CanvasGroup>();
        if (cg == null)
        {
            cg = congratsPanel.AddComponent<CanvasGroup>();
        }

        cg.alpha = 0;
        congratsPanel.SetActive(true);
        UpdateWinPanelTimerCredits();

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

    void UpdateWinPanelTimerCredits()
    {
        TMP_Text[] texts = congratsPanel.GetComponentsInChildren<TMP_Text>();

        foreach (TMP_Text text in texts)
        {
            if (text.name.Contains("TimerCredits") || text.name.Contains("Credits"))
            {
                text.text = $"Timer Credits: {timerCredits}";
                break;
            }
        }
    }

    void UpdateBubbleUI()
    {
        bubbleCountText.text = $"{poppedCount}";
    }

    void DisableSpawners()
    {
        foreach (GameObject spawnerObj in spawner)
        {
            if (spawnerObj != null)
                spawnerObj.SetActive(false);
        }
    }

    void DestroyActiveBubbles()
    {
        Bubble[] bubbles = FindObjectsOfType<Bubble>();
        foreach (Bubble bubble in bubbles)
        {
            if (bubble != null)
                Destroy(bubble.gameObject);
        }

        BlackBubble[] blackBubbles = FindObjectsOfType<BlackBubble>();
        foreach (BlackBubble blackBubble in blackBubbles)
        {
            if (blackBubble != null)
                Destroy(blackBubble.gameObject);
        }

        Debug.Log("GameManager: All active bubbles destroyed");
    }

    public void LoadNextLevel()
    {
        SaveTimerCredits();

        // 🔥 Log Firebase level_finished event
        FindObjectOfType<FirebaseAnalyticsManager>()?.LogCustomEvent("level_finished", new Dictionary<string, object> {
        { "level_index", currentLevelBuildIndex }
    });

        if (isLastLevel)
        {
            Debug.Log("🎉 All levels completed! Going to level select.");
            SceneManager.LoadScene("LevelScreen");
        }
        else
        {
            int nextLevelBuildIndex = currentLevelBuildIndex + 1;
            Debug.Log($"🎮 Loading next level: Build Index {nextLevelBuildIndex}");
            Debug.Log($"⏰ Carrying over {timerCredits} timer credits to next level");

            if (nextLevelBuildIndex < SceneManager.sceneCountInBuildSettings)
            {
                SceneManager.LoadScene(nextLevelBuildIndex);
            }
            else
            {
                Debug.Log("🎉 No more levels! Going to level select.");
                SceneManager.LoadScene("LevelScreen");
            }
        }
    }

    public void GoToLevelSelect()
    {
        SceneManager.LoadScene("LevelScreen");
    }

    public void GoBackToHome()
    {
        SceneManager.LoadScene("MainMenu");
    }

    public void RetryLevel()
    {
        SaveTimerCredits();
        DisableSpawners();
        SceneManager.LoadScene(currentLevelBuildIndex);
    }

    void SaveLevelProgress()
    {
        int unlockedLevel = PlayerPrefs.GetInt("UnlockedLevel", 2);
        Debug.Log($"Current unlocked level: {unlockedLevel}");

        int nextLevelToUnlock = currentLevelBuildIndex + 1;

        if (nextLevelToUnlock > unlockedLevel)
        {
            PlayerPrefs.SetInt("UnlockedLevel", nextLevelToUnlock);
            PlayerPrefs.Save();
            Debug.Log($"🔓 Unlocked level with build index: {nextLevelToUnlock}");

            BubbleTapperLeaderboardManager.OnLevelUnlocked();
            Debug.Log($"🎯 Daily task progress updated: Level {nextLevelToUnlock} completed!");
        }
        else
        {
            Debug.Log($"Level {nextLevelToUnlock} was already unlocked.");
        }
    }

    public void SetAsLastLevel()
    {
        isLastLevel = true;
        Debug.Log("🏁 This level marked as the final level.");
    }

    public void ShareGame()
    {
        NativeShare nativeShare = new();
        nativeShare.Clear();
        nativeShare.SetSubject("If Virat Kohli played mobile games… he'd be smashing stacks here too 😜. Try Cricket Stack Smash now!");
        nativeShare.SetTitle("If Virat Kohli played mobile games… he'd be smashing stacks here too 😜. Try Cricket Stack Smash now!");
        nativeShare.SetText("If Virat Kohli played mobile games… he'd be smashing stacks here too 😜. Try Cricket Stack Smash now!");
        nativeShare.SetUrl("https://www.alphacodelabs.com/gaming-studio");
        nativeShare.SetCallback((result, shareTarget) => {
            if (result == NativeShare.ShareResult.Shared)
            {
                Debug.Log("🎉 Share reward: +100 coins with animation!");
            }
        });
        nativeShare.Share();
    }

    public void LogLevelInfo()
    {
        Debug.Log($"=== LEVEL INFO ===");
        Debug.Log($"Current Scene: {SceneManager.GetActiveScene().name}");
        Debug.Log($"Current Build Index: {currentLevelBuildIndex}");
        Debug.Log($"Is Last Level: {isLastLevel}");
        Debug.Log($"Next Level Build Index: {currentLevelBuildIndex + 1}");
        Debug.Log($"Unlocked Level: {PlayerPrefs.GetInt("UnlockedLevel", 2)}");
        Debug.Log($"==================");
    }

    public void RegisterDiamondSpawned()
    {
        Debug.Log("Diamond spawned!");
    }

    public void AddDiamonds(int amount)
    {
        totalDiamonds += amount;
        UpdateDiamondUI();
        PlayerPrefs.SetInt("TotalDiamonds", totalDiamonds);
        PlayerPrefs.Save();
        Debug.Log($"💎 Diamonds collected: {amount}. Total: {totalDiamonds}");
    }

    void UpdateDiamondUI()
    {
        if (diamondCountText != null)
            diamondCountText.text = totalDiamonds.ToString();
    }

    void LoadDiamonds()
    {
        totalDiamonds = PlayerPrefs.GetInt("TotalDiamonds", 0);
        UpdateDiamondUI();
    }

    void LoadTimerCredits()
    {
        timerCredits = PlayerPrefs.GetInt("TimerCredits", 0);
        UpdateTimerCreditsUI();
        Debug.Log($"⏰ Loaded Timer Credits: {timerCredits}");
    }

    void SaveTimerCredits()
    {
        PlayerPrefs.SetInt("TimerCredits", timerCredits);
        PlayerPrefs.Save();
        Debug.Log($"⏰ Saved Timer Credits: {timerCredits}");
    }

    public void AddTimerCredits(int amount)
    {
        timerCredits += amount;
        UpdateTimerCreditsUI();
        SaveTimerCredits();
        Debug.Log($"⏰ Added {amount} timer credits. Total: {timerCredits}");
    }

    public bool UseTimerCredit()
    {
        if (timerCredits > 0)
        {
            timerCredits--;
            UpdateTimerCreditsUI();
            SaveTimerCredits();
            Debug.Log($"⏰ Used 1 timer credit. Remaining: {timerCredits}");
            return true;
        }
        Debug.Log("❌ No timer credits available!");
        return false;
    }

    void UpdateTimerCreditsUI()
    {
        if (timerCreditsText != null)
            timerCreditsText.text = timerCredits.ToString();
    }

    public int GetTimerCredits()
    {
        return timerCredits;
    }

    public void ShowLeaderboard()
    {
        BubbleTapperLeaderboardManager.ShowLeaderboardStatic();
    }

    public void ManualSubmitToLeaderboard()
    {
        BubbleTapperLeaderboardManager.SubmitScore();
    }

    void InitializeTutorial()
    {
        int currentLevel = SceneManager.GetActiveScene().buildIndex;
        bool isFirstLevel = (currentLevel <= 2);
        bool tutorialCompleted = PlayerPrefs.GetInt("TutorialCompleted", 0) == 1;

        showTutorial = isFirstLevel && !tutorialCompleted;

        if (tutorialPanel != null)
            tutorialPanel.SetActive(false);

        Debug.Log($"🎯 Tutorial enabled: {showTutorial}");
    }

    IEnumerator ShowTutorialAfterDelay()
    {
        yield return new WaitForSeconds(0.5f);
        if (!tutorialShown) ShowTutorialPanel();
    }

    void ShowTutorialPanel()
    {
        if (tutorialPanel == null || tutorialShown) return;

        tutorialShown = true;
        tutorialPanel.SetActive(true);

        StartCoroutine(AnimateTutorialPanel());
        tutorialCoroutine = StartCoroutine(HideTutorialAfterTime());
    }

    IEnumerator AnimateTutorialPanel()
    {
        RectTransform panelRect = tutorialPanel.GetComponent<RectTransform>();
        if (panelRect != null)
        {
            panelRect.localScale = Vector3.zero;
            LeanTween.scale(panelRect, Vector3.one, 0.5f).setEaseOutBack();
        }

        if (handIcon != null) StartCoroutine(AnimateHandTapping());

        yield return null;
    }

    IEnumerator AnimateHandTapping()
    {
        RectTransform handRect = handIcon.GetComponent<RectTransform>();
        Vector3 originalScale = handRect.localScale;
        Vector3 originalPosition = handRect.anchoredPosition;

        while (tutorialPanel.activeInHierarchy)
        {
            LeanTween.scale(handRect, originalScale * 0.8f, 0.2f);
            LeanTween.moveY(handRect, originalPosition.y - 20f, 0.2f);
            yield return new WaitForSeconds(0.2f);

            LeanTween.scale(handRect, originalScale, 0.2f);
            LeanTween.moveY(handRect, originalPosition.y, 0.2f);
            yield return new WaitForSeconds(0.8f);
        }
    }

    IEnumerator AnimateTapImage()
    {
        RectTransform imageRect = tapImage.GetComponent<RectTransform>();
        Vector3 originalScale = imageRect.localScale;

        while (tutorialPanel.activeInHierarchy)
        {
            LeanTween.scale(imageRect, originalScale * 1.2f, 0.4f);
            yield return new WaitForSeconds(0.4f);
            LeanTween.scale(imageRect, originalScale, 0.4f);
            yield return new WaitForSeconds(0.4f);
        }
    }

    IEnumerator HideTutorialAfterTime()
    {
        yield return new WaitForSeconds(tutorialDisplayTime);
        HideTutorialPanel();
    }

    public void HideTutorialPanel()
    {
        if (tutorialPanel == null || !tutorialPanel.activeInHierarchy) return;

        RectTransform panelRect = tutorialPanel.GetComponent<RectTransform>();
        LeanTween.scale(panelRect, Vector3.zero, 0.3f)
            .setOnComplete(() => {
                tutorialPanel.SetActive(false);
                PlayerPrefs.SetInt("TutorialCompleted", 1);
                PlayerPrefs.Save();
                showTutorial = false;
            });
    }
}