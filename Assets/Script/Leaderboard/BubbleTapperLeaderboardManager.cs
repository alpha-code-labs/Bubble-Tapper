using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using UnityEngine.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using Firebase.Messaging;
using System.Text;

public class BubbleTapperLeaderboardManager : MonoBehaviour
{
    public static BubbleTapperLeaderboardManager instance;

    [Header("UI References")]
    public TMP_InputField usernameInput;
    public Button submitButton;
    public GameObject leaderboardEntryPrefab;
    public RectTransform leaderboardContent;
    public ScrollRect leaderboardScrollRect;
    public GameObject profilePanel;
    public GameObject leaderboardPanel;
    public GameObject loadingPanel;

    [Header("Score Display (Optional)")]
    public TMP_Text currentScoreText;
    public TMP_Text currentDiamondsText;
    public TMP_Text currentLevelText;
    public TMP_Text currentRankText;

    [Header("Firestore Configuration")]
    public string projectId = "bubble-tapper-7c67b";

    [Header("Animation Settings")]
    public float entryAnimationDelay = 0.1f;
    public AudioClip celebrationSound;
    public AudioSource audioSource;

    // 🎁 SIMPLE DAILY REWARD SYSTEM
    [Header("Daily Reward System")]
    public GameObject dailyRewardPanel;
    public Button claimRewardButton;
    public TMP_Text dailyRewardText;

    [Header("Daily Reward Animation")]
    public AudioClip rewardClaimedSound;
    public GameObject diamondAnimationPrefab; // 💎 For both daily and share rewards

    // 🎯 DAILY TASK SYSTEM
    [Header("Daily Task System")]
    public GameObject dailyTaskPanel;
    public Button dailyLoginTaskButton;
    public Button levelProgressTaskButton;
    public TMP_Text dailyLoginTaskText;
    public TMP_Text levelProgressTaskText;
    public TMP_Text dailyLoginRewardText;
    public TMP_Text levelProgressRewardText;
    public Button closeDailyTaskButton;

    [Header("Daily Task Animation")]
    public AudioClip taskCompletedSound;
    public GameObject taskCompletionEffectPrefab; // Optional particle effect

    private string userID;
    private string username;
    private string firestoreBaseUrl;
    private int currentUserRank = -1;

    // 🎯 FIXED: Store the original position to ensure consistent animations
    private Vector3 originalLeaderboardPosition;
    private bool hasStoredOriginalPosition = false;

    // 🎁 Simple daily reward tracking
    private bool hasClaimedTodaysReward = false;

    // 🎯 Daily task tracking variables
    private bool hasClaimedDailyLoginToday = false;
    private bool hasClaimedLevelProgressToday = false;
    private int levelsUnlockedToday = 0;
    private string lastLoginDate = "";
    private string lastLevelProgressDate = "";

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log("✅ BubbleTapperLeaderboardManager Singleton created and set to DontDestroyOnLoad");
        }
        else
        {
            Debug.Log("🔄 Returning to main menu - will transfer UI references to singleton");
        }

        Debug.Log("✅ BubbleTapperLeaderboardManager ready for scene: " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    void Start()
    {
        userID = SystemInfo.deviceUniqueIdentifier;
        firestoreBaseUrl = $"https://firestore.googleapis.com/v1/projects/{projectId}/databases/(default)/documents";

        LoadSavedUsername();
        InitializeFirebaseMessaging();

        // 🎁 INITIALIZE SIMPLE DAILY REWARDS
        InitializeDailyRewards();

        // 🎯 INITIALIZE DAILY TASKS
        InitializeDailyTasks();

        StartCoroutine(LoadUserRankOnStart());
        UpdateCurrentStats();
        Debug.Log("✅ Bubble Tapper Leaderboard initialized");
    }

    #region DAILY TASK SYSTEM

    void InitializeDailyTasks()
    {
        CheckDailyTaskStatus();

        // Setup button listeners
        if (dailyLoginTaskButton != null)
            dailyLoginTaskButton.onClick.AddListener(ClaimDailyLoginTask);

        if (levelProgressTaskButton != null)
            levelProgressTaskButton.onClick.AddListener(ClaimLevelProgressTask);

        if (closeDailyTaskButton != null)
            closeDailyTaskButton.onClick.AddListener(CloseDailyTaskPanel);

        // Auto-show daily task panel if any tasks are available
        if (HasAvailableTasks())
        {
            StartCoroutine(ShowDailyTaskAfterDelay());
        }

        UpdateDailyTaskUI();
    }

    void CheckDailyTaskStatus()
    {
        string today = System.DateTime.Today.ToString("yyyy-MM-dd");

        // Check daily login task
        lastLoginDate = PlayerPrefs.GetString("LastDailyLoginDate", "");
        hasClaimedDailyLoginToday = (lastLoginDate == today);

        // Check level progress task
        lastLevelProgressDate = PlayerPrefs.GetString("LastLevelProgressDate", "");
        hasClaimedLevelProgressToday = (lastLevelProgressDate == today);

        // Get today's unlocked levels count
        levelsUnlockedToday = PlayerPrefs.GetInt($"LevelsUnlockedToday_{today}", 0);

        Debug.Log($"🎯 Daily Task Status - Login: {!hasClaimedDailyLoginToday}, Progress: {!hasClaimedLevelProgressToday}, Levels Today: {levelsUnlockedToday}");
    }

    IEnumerator ShowDailyTaskAfterDelay()
    {
        yield return new WaitForSeconds(3f); // Wait 3 seconds after game starts
        ShowDailyTaskPanel();
    }

    public void ShowDailyTaskPanel()
    {
        CheckDailyTaskStatus();     // reads PlayerPrefs → updates the boolean flags + levelsUnlockedToday
        UpdateDailyTaskUI();        // writes the text fields
        if (dailyTaskPanel != null)
        {
            dailyTaskPanel.SetActive(true);
            UpdateDailyTaskUI();
            AnimateDailyTaskPanel();
        }
        Debug.Log($"[DailyTask] levelProgressTaskText now = '{levelProgressTaskText?.text}'");
    }

    void AnimateDailyTaskPanel()
    {
        RectTransform panelRect = dailyTaskPanel.GetComponent<RectTransform>();
        if (panelRect != null)
        {
            // Start from scale 0
            panelRect.localScale = Vector3.zero;

            // Animate scale up with bounce effect
            LeanTween.scale(panelRect, Vector3.one, 0.6f)
                .setEaseOutBack();
        }
    }

    void UpdateDailyTaskUI()
    {
        // Update Daily Login Task UI
        if (dailyLoginTaskText != null)
        {
            dailyLoginTaskText.text = hasClaimedDailyLoginToday ? "Login Daily" : "Login Daily";
        }

        if (dailyLoginRewardText != null)
        {
            dailyLoginRewardText.text = "+2 Diamonds";
        }

        if (dailyLoginTaskButton != null)
        {
            dailyLoginTaskButton.interactable = !hasClaimedDailyLoginToday;

            TMP_Text buttonText = dailyLoginTaskButton.GetComponentInChildren<TMP_Text>();
            if (buttonText != null)
            {
                buttonText.text = hasClaimedDailyLoginToday ? "Claimed" : "Claim +2 ";
            }

            // Visual feedback for completed task
            Image buttonImage = dailyLoginTaskButton.GetComponent<Image>();
            if (buttonImage != null)
            {
                buttonImage.color = hasClaimedDailyLoginToday ? Color.gray : Color.white;
            }
        }

        // Update Level Progress Task UI
        bool canClaimLevelProgress = (levelsUnlockedToday >= 2) && !hasClaimedLevelProgressToday;

        if (levelProgressTaskText != null)
        {
            if (hasClaimedLevelProgressToday)
            {
                levelProgressTaskText.text = "Unlock 2 Levels";
            }
            else
            {
                levelProgressTaskText.text = $"Unlock 2 Levels ({levelsUnlockedToday}/2)";
            }
        }

        if (levelProgressRewardText != null)
        {
            levelProgressRewardText.text = "+5 Diamonds";
        }

        if (levelProgressTaskButton != null)
        {
            levelProgressTaskButton.interactable = canClaimLevelProgress;

            TMP_Text buttonText = levelProgressTaskButton.GetComponentInChildren<TMP_Text>();
            if (buttonText != null)
            {
                if (hasClaimedLevelProgressToday)
                {
                    buttonText.text = "Claimed";
                }
                else if (levelsUnlockedToday >= 2)
                {
                    buttonText.text = "Claim +5 Diamonds";
                }
                else
                {
                    buttonText.text = $"Progress: {levelsUnlockedToday}/2";
                }
            }

            // Visual feedback
            Image buttonImage = levelProgressTaskButton.GetComponent<Image>();
            if (buttonImage != null)
            {
                if (hasClaimedLevelProgressToday)
                {
                    buttonImage.color = Color.gray;
                }
                else if (canClaimLevelProgress)
                {
                    buttonImage.color = Color.green;
                }
                else
                {
                    buttonImage.color = Color.white;
                }
            }
        }
    }

    public void ClaimDailyLoginTask()
    {
        if (hasClaimedDailyLoginToday)
        {
            Debug.LogWarning("Daily login task already claimed today!");
            return;
        }

        // Give 2 diamonds reward
        int rewardAmount = 2;
        GiveTaskReward(rewardAmount, "Daily Login");

        // Mark as claimed
        hasClaimedDailyLoginToday = true;
        string today = System.DateTime.Today.ToString("yyyy-MM-dd");
        PlayerPrefs.SetString("LastDailyLoginDate", today);
        PlayerPrefs.Save();

        // Update UI
        UpdateDailyTaskUI();

        // Play animation
        StartCoroutine(PlayTaskCompletionAnimation(dailyLoginTaskButton, rewardAmount));
    }

    public void ClaimLevelProgressTask()
    {
        if (hasClaimedLevelProgressToday)
        {
            Debug.LogWarning("⚠️ Level progress task already claimed today!");
            return;
        }

        if (levelsUnlockedToday < 2)
        {
            Debug.LogWarning("⚠️ Not enough levels unlocked today!");
            return;
        }

        // Give 5 diamonds reward
        int rewardAmount = 5;
        GiveTaskReward(rewardAmount, "Level Progress");

        // Mark as claimed
        hasClaimedLevelProgressToday = true;
        string today = System.DateTime.Today.ToString("yyyy-MM-dd");
        PlayerPrefs.SetString("LastLevelProgressDate", today);
        PlayerPrefs.Save();

        // Update UI
        UpdateDailyTaskUI();

        // Play animation
        StartCoroutine(PlayTaskCompletionAnimation(levelProgressTaskButton, rewardAmount));
    }

    void GiveTaskReward(int rewardAmount, string taskName)
    {
        // Add diamonds to total
        int currentDiamonds = PlayerPrefs.GetInt("TotalDiamonds", 0);
        int newTotal = currentDiamonds + rewardAmount;
        PlayerPrefs.SetInt("TotalDiamonds", newTotal);

        // Update GameManager if available
        if (GameManager.instance != null)
        {
            GameManager.instance.totalDiamonds = newTotal;
        }

        // Save changes
        PlayerPrefs.Save();

        Debug.Log($"🎯 {taskName} task completed! +{rewardAmount} diamonds. New total: {newTotal}");

        // Update Firestore
        StartCoroutine(UpdateFirestoreAfterTaskReward(newTotal));

        // Update current stats display
        UpdateCurrentStats();
    }

    IEnumerator UpdateFirestoreAfterTaskReward(int newDiamondTotal)
    {
        yield return new WaitForSeconds(0.5f);
        yield return StartCoroutine(SaveDiamonds(userID, newDiamondTotal));
        Debug.Log($"🔥 Updated Firestore with {newDiamondTotal} diamonds after task completion");
    }

    IEnumerator PlayTaskCompletionAnimation(Button taskButton, int rewardAmount)
    {
        // Play sound effect
        if (audioSource != null && taskCompletedSound != null)
        {
            audioSource.PlayOneShot(taskCompletedSound);
        }

        // Button animation
        if (taskButton != null)
        {
            RectTransform buttonRect = taskButton.GetComponent<RectTransform>();

            // Scale animation
            LeanTween.scale(buttonRect, Vector3.one * 1.3f, 0.2f)
                .setEaseOutQuad()
                .setOnComplete(() => {
                    LeanTween.scale(buttonRect, Vector3.one, 0.2f).setEaseInQuad();
                });
        }

        // Diamond animation
        if (diamondAnimationPrefab != null && currentDiamondsText != null)
        {
            StartCoroutine(AnimateTaskDiamondPrefabs(rewardAmount, taskButton.transform.position));
        }

        yield return new WaitForSeconds(1f);
    }

    IEnumerator AnimateTaskDiamondPrefabs(int amount, Vector3 startPos)
    {
        // Find Canvas to spawn diamonds on
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null) yield break;

        // Calculate end position (diamond counter)
        Vector3 endPos = Vector3.zero;
        if (currentDiamondsText != null)
        {
            RectTransform counterRect = currentDiamondsText.GetComponent<RectTransform>();
            endPos = counterRect.position;
        }

        // Create diamond prefabs
        for (int i = 0; i < amount; i++)
        {
            if (diamondAnimationPrefab != null)
            {
                // Instantiate diamond prefab
                GameObject flyingDiamond = Instantiate(diamondAnimationPrefab, canvas.transform);
                RectTransform diamondRect = flyingDiamond.GetComponent<RectTransform>();

                // Set initial position with randomness
                Vector3 randomOffset = new Vector3(
                    UnityEngine.Random.Range(-100f, 100f),
                    UnityEngine.Random.Range(-50f, 50f),
                    0f
                );

                diamondRect.position = startPos + randomOffset;
                diamondRect.localScale = Vector3.one * 0.8f;

                // Calculate delay for staggered effect
                float delay = i * 0.15f;

                // Animate diamond to counter position
                LeanTween.move(diamondRect, endPos, 1.2f)
                    .setEaseInQuad()
                    .setDelay(delay)
                    .setOnComplete(() => {
                        if (diamondRect != null)
                        {
                            LeanTween.scale(diamondRect, Vector3.one * 1.2f, 0.1f)
                                .setEaseOutQuad()
                                .setOnComplete(() => {
                                    if (flyingDiamond != null)
                                        Destroy(flyingDiamond);
                                });
                        }
                    });

                // Add rotation
                LeanTween.rotateZ(flyingDiamond, 360f * 2f, 1.2f).setDelay(delay);

                // Add scale animation
                LeanTween.scale(diamondRect, Vector3.one * 1.0f, 0.6f)
                    .setEaseOutQuad()
                    .setDelay(delay);
            }

            yield return new WaitForSeconds(0.15f);
        }
    }

    public void CloseDailyTaskPanel()
    {
        if (dailyTaskPanel != null)
        {
            RectTransform panelRect = dailyTaskPanel.GetComponent<RectTransform>();

            LeanTween.scale(panelRect, Vector3.zero, 0.4f)
                .setEaseInBack()
                .setOnComplete(() => {
                    dailyTaskPanel.SetActive(false);
                });
        }
    }

    // Call this method when a level is unlocked
    public static void OnLevelUnlocked()
    {
        string today = System.DateTime.Today.ToString("yyyy-MM-dd");
        int currentCount = PlayerPrefs.GetInt($"LevelsUnlockedToday_{today}", 0);
        currentCount++;
        PlayerPrefs.SetInt($"LevelsUnlockedToday_{today}", currentCount);
        PlayerPrefs.Save();

        Debug.Log($"🎯 Level unlocked! Total today: {currentCount}");

        // Update UI if the daily task panel is open
        if (instance != null && instance.dailyTaskPanel != null && instance.dailyTaskPanel.activeInHierarchy)
        {
            instance.levelsUnlockedToday = currentCount;
            instance.UpdateDailyTaskUI();
        }
    }

    // Public methods for manual access
    public bool HasAvailableTasks()
    {
        return !hasClaimedDailyLoginToday || (!hasClaimedLevelProgressToday && levelsUnlockedToday >= 2);
    }

    public void ShowDailyTaskManual()
    {
        CheckDailyTaskStatus();
         ShowDailyTaskPanel();
    

        if (dailyTaskPanel != null)
        {
            dailyTaskPanel.SetActive(true);
            AnimateDailyTaskPanel();
        }
        //if (HasAvailableTasks())
        //{
        //}
        //else
        //{
        //    Debug.Log("🎯 All daily tasks completed!");
        //}
    }

    #endregion

    // 🎁 SIMPLE DAILY REWARD SYSTEM METHODS

    void InitializeDailyRewards()
    {
        CheckDailyRewardStatus();

        // Auto-show daily reward panel if available and not claimed
        if (!hasClaimedTodaysReward)
        {
            StartCoroutine(ShowDailyRewardAfterDelay());
        }
    }

    IEnumerator ShowDailyRewardAfterDelay()
    {
        yield return new WaitForSeconds(2f); // Wait 2 seconds after game starts
        ShowDailyRewardPanel();
    }

    void CheckDailyRewardStatus()
    {
        // Get last claim date
        string lastClaimDateString = PlayerPrefs.GetString("LastRewardClaimDate", "");

        if (string.IsNullOrEmpty(lastClaimDateString))
        {
            // First time playing
            hasClaimedTodaysReward = false;
        }
        else
        {
            if (System.DateTime.TryParse(lastClaimDateString, out System.DateTime lastRewardClaimDate))
            {
                System.DateTime today = System.DateTime.Today;
                System.DateTime lastClaimDay = lastRewardClaimDate.Date;

                if (lastClaimDay == today)
                {
                    // Already claimed today
                    hasClaimedTodaysReward = true;
                }
                else
                {
                    // New day - can claim again
                    hasClaimedTodaysReward = false;
                }
            }
            else
            {
                // Invalid date format - reset
                hasClaimedTodaysReward = false;
            }
        }

        Debug.Log($"🎁 Daily Reward Status: Claimed={hasClaimedTodaysReward}");
    }

    public void ShowDailyRewardPanel()
    {
        if (dailyRewardPanel != null && !hasClaimedTodaysReward)
        {
            dailyRewardPanel.SetActive(true);

            // 🎁 SIMPLE: Just show "+10 Diamonds"
            if (dailyRewardText != null)
            {
                dailyRewardText.text = "+10 Diamonds";
            }

            // 🎁 SIMPLE: Update claim button
            if (claimRewardButton != null)
            {
                claimRewardButton.interactable = true;

                TMP_Text buttonText = claimRewardButton.GetComponentInChildren<TMP_Text>();
                if (buttonText != null)
                {
                    buttonText.text = "Claim Reward";
                }
            }

            AnimateDailyRewardPanel();
        }
    }

    void AnimateDailyRewardPanel()
    {
        RectTransform panelRect = dailyRewardPanel.GetComponent<RectTransform>();
        if (panelRect != null)
        {
            // Start from scale 0
            panelRect.localScale = Vector3.zero;

            // Animate scale up with bounce effect
            LeanTween.scale(panelRect, Vector3.one, 0.5f)
                .setEaseOutBack();
        }
    }

    public void ClaimDailyReward()
    {
        if (hasClaimedTodaysReward)
        {
            Debug.LogWarning("⚠️ Daily reward already claimed today!");
            return;
        }

        // 🎁 SIMPLE: Always give 10 diamonds
        int rewardAmount = 10;

        // Add diamonds to total
        int currentDiamonds = PlayerPrefs.GetInt("TotalDiamonds", 0);
        int newTotal = currentDiamonds + rewardAmount;
        PlayerPrefs.SetInt("TotalDiamonds", newTotal);

        // Update GameManager if available
        if (GameManager.instance != null)
        {
            GameManager.instance.totalDiamonds = newTotal;
        }

        // Mark as claimed today
        hasClaimedTodaysReward = true;
        PlayerPrefs.SetString("LastRewardClaimDate", System.DateTime.Now.ToString());

        // Save all changes
        PlayerPrefs.Save();

        Debug.Log($"🎁 Daily reward claimed! +{rewardAmount} diamonds. New total: {newTotal}");

        // Play simple animation and close
        StartCoroutine(PlaySimpleRewardAnimation());

        // Update UI to reflect changes
        UpdateCurrentStats();
    }

    IEnumerator PlaySimpleRewardAnimation()
    {
        // Play sound effect
        if (audioSource != null && rewardClaimedSound != null)
        {
            audioSource.PlayOneShot(rewardClaimedSound);
        }

        // 🎁 SIMPLE: Just animate the button and close
        if (claimRewardButton != null)
        {
            RectTransform buttonRect = claimRewardButton.GetComponent<RectTransform>();

            // Scale animation
            LeanTween.scale(buttonRect, Vector3.one * 1.2f, 0.1f)
                .setEaseOutQuad()
                .setOnComplete(() => {
                    LeanTween.scale(buttonRect, Vector3.one, 0.1f).setEaseInQuad();
                });

            // Update button text
            TMP_Text buttonText = claimRewardButton.GetComponentInChildren<TMP_Text>();
            if (buttonText != null)
            {
                buttonText.text = "Claimed!";
            }

            // Disable button
            claimRewardButton.interactable = false;
        }

        // Wait a moment, then close panel
        yield return new WaitForSeconds(1.5f);

        // Auto close daily reward panel
        CloseDailyRewardPanel();
    }

    public void CloseDailyRewardPanel()
    {
        if (dailyRewardPanel != null)
        {
            RectTransform panelRect = dailyRewardPanel.GetComponent<RectTransform>();

            LeanTween.scale(panelRect, Vector3.zero, 0.3f)
                .setEaseInBack()
                .setOnComplete(() => {
                    dailyRewardPanel.SetActive(false);
                });
        }
    }

    // 🎁 SIMPLE: Public method to check if reward is available
    public bool IsDailyRewardAvailable()
    {
        return !hasClaimedTodaysReward;
    }

    // 🎁 SIMPLE: Manual button to show daily reward (optional)
    public void ShowDailyRewardManual()
    {
        if (!hasClaimedTodaysReward)
        {
            ShowDailyRewardPanel();
        }
        else
        {
            Debug.Log("🎁 Daily reward already claimed today!");
        }
    }

    // 🎁 END OF SIMPLE DAILY REWARD SYSTEM

    IEnumerator LoadUserRankOnStart()
    {
        yield return new WaitForSeconds(1f);
        yield return StartCoroutine(LoadUserRankFromFirebase());
        UpdateCurrentStats();
    }

    IEnumerator LoadUserRankFromFirebase()
    {
        string url = $"{firestoreBaseUrl}/bubble_tapper_leaderboard";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    List<(string uid, int diamonds)> results = ParseLeaderboardResponse(request.downloadHandler.text);

                    if (results.Count > 0)
                    {
                        results.Sort((a, b) => b.diamonds.CompareTo(a.diamonds));

                        for (int i = 0; i < results.Count; i++)
                        {
                            if (results[i].uid == userID)
                            {
                                currentUserRank = i + 1;
                                Debug.Log($"🏆 Current user rank: {currentUserRank} out of {results.Count}");
                                break;
                            }
                        }

                        if (currentUserRank == -1)
                        {
                            Debug.Log("🤔 User not found in leaderboard yet");
                        }
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"❌ Failed to load rank: {e.Message}");
                }
            }
            else
            {
                Debug.LogError($"❌ Failed to load leaderboard for rank: {request.error}");
            }
        }
    }

    public static void SubmitScore()
    {
        if (instance == null)
        {
            instance = FindObjectOfType<BubbleTapperLeaderboardManager>();
        }

        if (instance != null)
        {
            instance.SubmitPlayerScore();
        }
        else
        {
            Debug.LogError("❌ BubbleTapperLeaderboardManager not found in current scene!");
        }
    }

    public static void ShowLeaderboardStatic()
    {
        if (instance == null)
        {
            instance = FindObjectOfType<BubbleTapperLeaderboardManager>();
        }

        if (instance != null)
        {
            instance.ShowLeaderboard();
        }
        else
        {
            Debug.LogError("❌ BubbleTapperLeaderboardManager not found in current scene!");
        }
    }

    public void SubmitPlayerScore()
    {
        if (usernameInput != null && !string.IsNullOrEmpty(usernameInput.text.Trim()))
        {
            username = usernameInput.text.Trim();
        }
        else
        {
            username = PlayerPrefs.GetString("SavedUsername", GenerateRandomUsername());
        }

        PlayerPrefs.SetString("SavedUsername", username);
        PlayerPrefs.Save();

        string deviceInfo = SystemInfo.deviceModel + " | " + SystemInfo.operatingSystem;

        StartCoroutine(SaveUserInfo(userID, username, deviceInfo));

        int diamonds = 0;

        if (GameManager.instance != null)
        {
            diamonds = GameManager.instance.totalDiamonds;
            Debug.Log($"🔍 DEBUG: Got {diamonds} diamonds from GameManager.instance.totalDiamonds");
        }

        if (diamonds == 0)
        {
            diamonds = PlayerPrefs.GetInt("TotalDiamonds", 0);
            Debug.Log($"🔍 DEBUG: GameManager had 0, got {diamonds} diamonds from PlayerPrefs");
        }

        Debug.Log($"🎯 FINAL: Submitting {diamonds} diamonds to Firebase for user: {username}");

        StartCoroutine(SaveDiamonds(userID, diamonds));
        StartCoroutine(ReloadRankAfterSubmit());
    }

    IEnumerator ReloadRankAfterSubmit()
    {
        yield return new WaitForSeconds(2f);
        yield return StartCoroutine(LoadUserRankFromFirebase());
        UpdateCurrentStats();
    }

    void LoadSavedUsername()
    {
        if (PlayerPrefs.HasKey("SavedUsername"))
        {
            username = PlayerPrefs.GetString("SavedUsername");
            Debug.Log("✅ Loaded username: " + username);
        }
        else
        {
            username = GenerateRandomUsername();
            PlayerPrefs.SetString("SavedUsername", username);
            PlayerPrefs.Save();
            Debug.Log("🎲 Generated username: " + username);
        }

        if (usernameInput != null)
            usernameInput.text = username;
    }

    void InitializeFirebaseMessaging()
    {
        FirebaseMessaging.TokenReceived += OnTokenReceived;
        FirebaseMessaging.MessageReceived += OnMessageReceived;
        RequestNotificationPermission();
    }

    // 🎁 UPDATED: UpdateCurrentStats with Simple Daily Reward integration
    void UpdateCurrentStats()
    {
        if (GameManager.instance == null) return;

        if (currentScoreText != null)
            currentScoreText.text = $"Best Score: {GetHighestScore()}";

        if (currentDiamondsText != null)
        {
            // 🎁 USE PLAYERPREFS AS PRIMARY SOURCE for diamonds (for daily reward integration)
            int totalDiamonds = PlayerPrefs.GetInt("TotalDiamonds", 0);

            // 🎁 SYNC: Make sure GameManager has the correct value
            if (GameManager.instance != null)
            {
                // If GameManager has more diamonds than PlayerPrefs, update PlayerPrefs
                if (GameManager.instance.totalDiamonds > totalDiamonds)
                {
                    totalDiamonds = GameManager.instance.totalDiamonds;
                    PlayerPrefs.SetInt("TotalDiamonds", totalDiamonds);
                    PlayerPrefs.Save();
                }
                else
                {
                    // Sync GameManager with PlayerPrefs (in case daily reward was added)
                    GameManager.instance.totalDiamonds = totalDiamonds;
                }
            }

            currentDiamondsText.text = totalDiamonds.ToString();
        }

        if (currentLevelText != null)
            currentLevelText.text = $"Level: {GameManager.instance.currentLevelBuildIndex}";

        if (currentRankText != null)
        {
            if (currentUserRank > 0)
            {
                currentRankText.text = currentUserRank.ToString();

                if (currentUserRank == 1)
                {
                    currentRankText.color = Color.yellow;
                }
                else if (currentUserRank == 2)
                {
                    currentRankText.color = Color.gray;
                }
                else if (currentUserRank == 3)
                {
                    currentRankText.color = new Color(0.8f, 0.5f, 0.2f);
                }
                else
                {
                    currentRankText.color = Color.white;
                }
            }
            else
            {
                currentRankText.text = "-";
                currentRankText.color = Color.gray;
            }
        }
    }

    int GetHighestScore()
    {
        if (GameManager.instance == null)
            return PlayerPrefs.GetInt("HighestScore", 0);

        int highestScore = PlayerPrefs.GetInt("HighestScore", 0);
        int currentScore = GameManager.instance.totalDiamonds + (GameManager.instance.timerCredits * 10);

        if (currentScore > highestScore)
        {
            highestScore = currentScore;
            PlayerPrefs.SetInt("HighestScore", highestScore);
            PlayerPrefs.Save();
        }

        return highestScore;
    }

    public void ShowProfile()
    {
        UpdateCurrentStats();
        if (profilePanel != null)
            profilePanel.SetActive(true);
    }

    public void ShowLeaderboard()
    {
        if (leaderboardPanel != null)
        {
            RectTransform panelRect = leaderboardPanel.GetComponent<RectTransform>();
            if (panelRect != null && hasStoredOriginalPosition)
            {
                panelRect.anchoredPosition = originalLeaderboardPosition;
            }

            leaderboardPanel.SetActive(true);
            AnimateLeaderboardEntry();
        }

        if (loadingPanel != null)
            loadingPanel.SetActive(true);

        LoadLeaderboard();
    }

    void AnimateLeaderboardEntry()
    {
        RectTransform panelRect = leaderboardPanel.GetComponent<RectTransform>();
        if (panelRect != null)
        {
            if (!hasStoredOriginalPosition)
            {
                originalLeaderboardPosition = panelRect.anchoredPosition;
                hasStoredOriginalPosition = true;
                Debug.Log($"✅ Stored original leaderboard position: {originalLeaderboardPosition}");
            }

            panelRect.anchoredPosition = originalLeaderboardPosition;

            Vector3 startPos = new Vector3(originalLeaderboardPosition.x, -Screen.height, originalLeaderboardPosition.z);
            panelRect.anchoredPosition = startPos;

            LeanTween.move(panelRect, originalLeaderboardPosition, 0.5f)
                .setEaseOutBack()
                .setOnComplete(() => {
                    LeanTween.scale(panelRect, Vector3.one * 1.05f, 0.1f)
                        .setEaseOutQuad()
                        .setOnComplete(() => {
                            LeanTween.scale(panelRect, Vector3.one, 0.1f).setEaseInQuad();
                        });
                });
        }
    }

    public void OnSubmitScore()
    {
        SubmitPlayerScore();
        ShowLeaderboard();

        if (profilePanel != null)
            profilePanel.SetActive(false);
    }

    public void RefreshRank()
    {
        StartCoroutine(LoadUserRankFromFirebase());
        StartCoroutine(UpdateUIAfterDelay());
    }

    IEnumerator UpdateUIAfterDelay()
    {
        yield return new WaitForSeconds(1f);
        UpdateCurrentStats();
    }

    IEnumerator SaveUserInfo(string uid, string name, string device)
    {
        string url = $"{firestoreBaseUrl}/bubble_tapper_users/{uid}";

        string jsonData = $@"{{
            ""fields"": {{
                ""userName"": {{
                    ""stringValue"": ""{name}""
                }},
                ""deviceInfo"": {{
                    ""stringValue"": ""{device}""
                }},
                ""lastUpdated"": {{
                    ""timestampValue"": ""{System.DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}""
                }}
            }}
        }}";

        using (UnityWebRequest request = new UnityWebRequest(url, "PATCH"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"✅ Saved user info for {name}");
            }
            else
            {
                Debug.LogError($"❌ Failed to save user info: {request.error}");
            }
        }
    }

    IEnumerator SaveDiamonds(string uid, int diamonds)
    {
        string url = $"{firestoreBaseUrl}/bubble_tapper_leaderboard/{uid}";

        string jsonData = $@"{{
            ""fields"": {{
                ""uid"": {{
                    ""stringValue"": ""{uid}""
                }},
                ""diamonds"": {{
                    ""integerValue"": {diamonds}
                }},
                ""timestamp"": {{
                    ""timestampValue"": ""{System.DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}""
                }}
            }}
        }}";

        using (UnityWebRequest request = new UnityWebRequest(url, "PATCH"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"✅ Uploaded {diamonds} diamonds for {uid}");
            }
            else
            {
                Debug.LogError($"❌ Failed to upload diamonds: {request.error}");
            }
        }
    }

    public void LoadLeaderboard()
    {
        ClearLeaderboard();
        StartCoroutine(LoadLeaderboardCoroutine());
    }

    IEnumerator LoadLeaderboardCoroutine()
    {
        string url = $"{firestoreBaseUrl}/bubble_tapper_leaderboard";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                if (loadingPanel != null)
                    loadingPanel.SetActive(false);
                Debug.LogError($"❌ Failed to load leaderboard: {request.error}");
                yield break;
            }

            try
            {
                List<(string uid, int diamonds)> results = ParseLeaderboardResponse(request.downloadHandler.text);

                if (results.Count == 0)
                {
                    Debug.LogWarning("⚠️ No leaderboard entries found");
                    if (loadingPanel != null)
                        loadingPanel.SetActive(false);
                    yield break;
                }

                results.Sort((a, b) => b.diamonds.CompareTo(a.diamonds));

                StartCoroutine(PopulateLeaderboardAnimated(results));
            }
            catch (System.Exception e)
            {
                Debug.LogError($"❌ Failed to parse leaderboard: {e.Message}");
                if (loadingPanel != null)
                    loadingPanel.SetActive(false);
            }
        }
    }

    List<(string uid, int diamonds)> ParseLeaderboardResponse(string jsonResponse)
    {
        List<(string uid, int diamonds)> results = new List<(string, int)>();

        try
        {
            if (!jsonResponse.Contains("\"documents\"")) return results;

            int documentsStart = jsonResponse.IndexOf("\"documents\":");
            int arrayStart = jsonResponse.IndexOf("[", documentsStart);
            int arrayEnd = jsonResponse.LastIndexOf("]");

            if (arrayStart == -1 || arrayEnd <= arrayStart) return results;

            string documentsContent = jsonResponse.Substring(arrayStart + 1, arrayEnd - arrayStart - 1).Trim();
            if (string.IsNullOrEmpty(documentsContent)) return results;

            List<string> documentStrings = new List<string>();
            int braceCount = 0;
            int docStart = 0;

            for (int i = 0; i < documentsContent.Length; i++)
            {
                if (documentsContent[i] == '{')
                {
                    if (braceCount == 0) docStart = i;
                    braceCount++;
                }
                else if (documentsContent[i] == '}')
                {
                    braceCount--;
                    if (braceCount == 0)
                    {
                        string doc = documentsContent.Substring(docStart, i - docStart + 1);
                        documentStrings.Add(doc);
                    }
                }
            }

            foreach (string docString in documentStrings)
            {
                string uid = "";
                int diamonds = 0;

                int uidIndex = docString.IndexOf("\"uid\"");
                if (uidIndex != -1)
                {
                    int stringValueIndex = docString.IndexOf("\"stringValue\"", uidIndex);
                    if (stringValueIndex != -1)
                    {
                        int valueStart = docString.IndexOf("\"", stringValueIndex + 13) + 1;
                        int valueEnd = docString.IndexOf("\"", valueStart);
                        if (valueStart > 0 && valueEnd > valueStart)
                        {
                            uid = docString.Substring(valueStart, valueEnd - valueStart);
                        }
                    }
                }

                int diamondsIndex = docString.IndexOf("\"diamonds\"");
                if (diamondsIndex != -1)
                {
                    int intValueIndex = docString.IndexOf("\"integerValue\"", diamondsIndex);
                    if (intValueIndex != -1)
                    {
                        int colonIndex = docString.IndexOf(":", intValueIndex + 14);
                        if (colonIndex != -1)
                        {
                            int valueStart = colonIndex + 1;
                            while (valueStart < docString.Length && (char.IsWhiteSpace(docString[valueStart]) || docString[valueStart] == '"'))
                            {
                                valueStart++;
                            }

                            int valueEnd = valueStart;
                            while (valueEnd < docString.Length && (char.IsDigit(docString[valueEnd]) || (valueEnd == valueStart && docString[valueEnd] == '-')))
                            {
                                valueEnd++;
                            }

                            if (valueEnd > valueStart)
                            {
                                string diamondsStr = docString.Substring(valueStart, valueEnd - valueStart);
                                if (int.TryParse(diamondsStr, out diamonds))
                                {
                                    Debug.Log($"✅ Successfully parsed diamonds: {diamonds}");
                                }
                            }
                        }
                    }
                }

                if (!string.IsNullOrEmpty(uid) && diamonds >= 0)
                {
                    results.Add((uid, diamonds));
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Error parsing leaderboard: {e.Message}");
        }

        return results;
    }

    IEnumerator PopulateLeaderboardAnimated(List<(string uid, int diamonds)> results)
    {
        string currentUserID = SystemInfo.deviceUniqueIdentifier;

        if (leaderboardScrollRect != null)
        {
            leaderboardScrollRect.scrollSensitivity = 30f;
            leaderboardScrollRect.decelerationRate = 0.135f;
        }

        int rank = 1;
        int currentUserRankInList = -1;

        foreach (var (uid, diamonds) in results)
        {
            int currentRank = rank;

            StartCoroutine(FetchUsername(uid, (username) => {
                CreateAnimatedLeaderboardEntry(uid, username, diamonds, currentRank, uid == currentUserID);
            }));

            if (uid == currentUserID)
            {
                currentUserRankInList = rank;
            }

            rank++;
            yield return new WaitForSeconds(entryAnimationDelay);
        }

        yield return new WaitForSeconds(1f);

        if (loadingPanel != null)
            loadingPanel.SetActive(false);

        if (currentUserRankInList > 3)
        {
            yield return new WaitForSeconds(0.5f);
            ScrollToCurrentPlayer(currentUserRankInList, results.Count);
        }
    }

    void CreateAnimatedLeaderboardEntry(string uid, string username, int diamonds, int rank, bool isCurrentUser)
    {
        if (leaderboardEntryPrefab == null || leaderboardContent == null) return;

        GameObject entryObj = Instantiate(leaderboardEntryPrefab, leaderboardContent);
        entryObj.SetActive(true);

        TMP_Text[] texts = entryObj.GetComponentsInChildren<TMP_Text>();
        Image backgroundImage = entryObj.GetComponent<Image>();
        RectTransform rect = entryObj.GetComponent<RectTransform>();

        // 🔧 ADD THIS: Fix positioning and spacing
        if (rect != null)
        {
            // Set anchor to top
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);

            // Calculate Y position with proper spacing
            float entryHeight = 80f; // Height of each entry
            float spacing = 10f; // Space between entries
            float yPosition = -(rank - 1) * (entryHeight + spacing);

            rect.anchoredPosition = new Vector2(0f, yPosition);
            rect.sizeDelta = new Vector2(0f, entryHeight); // Set consistent height
        }

        if (texts.Length >= 3)
        {
            texts[0].text = GetRankDisplay(rank);
            texts[0].color = GetRankColor(rank);
            texts[1].text = username;
            texts[2].text = diamonds.ToString();
        }

        if (isCurrentUser)
        {
            if (backgroundImage != null)
                backgroundImage.color = new Color(1f, 0.9f, 0.6f, 0.8f);
            AddGlowEffect(entryObj);
        }

        PlayEntryAnimation(rect, rank, isCurrentUser);
    }
    void PlayEntryAnimation(RectTransform rect, int rank, bool isCurrentUser)
    {
        rect.localScale = Vector3.zero;
        CanvasGroup canvasGroup = rect.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = rect.gameObject.AddComponent<CanvasGroup>();

        canvasGroup.alpha = 0f;

        Vector3 startPos = rect.anchoredPosition;
        rect.anchoredPosition = new Vector3(startPos.x + 300f, startPos.y, startPos.z);

        LeanTween.move(rect, startPos, 0.3f).setEaseOutBack();

        float maxScale = rank <= 3 ? 1.2f : 1.1f;
        LeanTween.scale(rect, Vector3.one * maxScale, 0.2f)
            .setEaseOutBack()
            .setOnComplete(() => {
                LeanTween.scale(rect, Vector3.one, 0.1f).setEaseInQuad();
            });

        LeanTween.alphaCanvas(canvasGroup, 1f, 0.3f).setEaseOutQuad();

        if (isCurrentUser)
        {
            LeanTween.delayedCall(0.5f, () => {
                LeanTween.scale(rect, Vector3.one * 1.05f, 0.3f)
                    .setEaseInOutSine()
                    .setLoopPingPong(2);
            });
        }
    }

    void ScrollToCurrentPlayer(int userRank, int totalPlayers)
    {
        if (leaderboardScrollRect == null) return;

        float targetPosition = 1f - (float)userRank / totalPlayers;
        targetPosition = Mathf.Clamp01(targetPosition);

        LeanTween.value(leaderboardScrollRect.verticalNormalizedPosition, targetPosition, 1f)
            .setOnUpdate((float value) => {
                leaderboardScrollRect.verticalNormalizedPosition = value;
            })
            .setEaseInOutQuad();
    }

    void AddGlowEffect(GameObject entryObj)
    {
        GameObject glow = new GameObject("Glow");
        glow.transform.SetParent(entryObj.transform, false);
        glow.transform.SetAsFirstSibling();

        Image glowImage = glow.AddComponent<Image>();
        glowImage.color = new Color(1f, 1f, 0f, 0.3f);

        RectTransform glowRect = glow.GetComponent<RectTransform>();
        glowRect.anchorMin = Vector2.zero;
        glowRect.anchorMax = Vector2.one;
        glowRect.offsetMin = Vector2.zero;
        glowRect.offsetMax = Vector2.zero;

        LeanTween.alpha(glowRect, 0.1f, 1f)
            .setEaseInOutSine()
            .setLoopPingPong(-1);
    }

    string GetRankDisplay(int rank)
    {
        return rank.ToString();
    }

    Color GetRankColor(int rank)
    {
        switch (rank)
        {
            case 1: return new Color(1f, 0.84f, 0f);
            case 2: return new Color(0.75f, 0.75f, 0.75f);
            case 3: return new Color(0.8f, 0.5f, 0.2f);
            default: return Color.white;
        }
    }

    IEnumerator FetchUsername(string uid, Action<string> callback)
    {
        string url = $"{firestoreBaseUrl}/bubble_tapper_users/{uid}";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    string response = request.downloadHandler.text;
                    string username = ParseUsernameFromResponse(response);
                    callback(string.IsNullOrEmpty(username) ? "Guest" : username);
                }
                catch
                {
                    callback("Guest");
                }
            }
            else
            {
                callback("Guest");
            }
        }
    }

    string ParseUsernameFromResponse(string jsonResponse)
    {
        try
        {
            int start = jsonResponse.IndexOf("\"userName\"");
            if (start == -1) return "";

            start = jsonResponse.IndexOf("\"stringValue\": \"", start);
            if (start == -1) return "";

            start += 16;
            int end = jsonResponse.IndexOf("\"", start);
            if (end == -1) return "";

            return jsonResponse.Substring(start, end - start);
        }
        catch
        {
            return "";
        }
    }

    public void ClearLeaderboard()
    {
        if (leaderboardContent == null) return;

        List<Transform> toRemove = new List<Transform>();
        foreach (Transform child in leaderboardContent)
        {
            if (child != leaderboardEntryPrefab.transform)
            {
                toRemove.Add(child);
            }
        }

        foreach (var t in toRemove)
        {
            RectTransform rect = t.GetComponent<RectTransform>();
            LeanTween.scale(rect, Vector3.zero, 0.2f)
                .setOnComplete(() => {
                    if (t != null)
                        Destroy(t.gameObject);
                });
        }
    }

    string GenerateRandomUsername()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var rand = new System.Random();
        char[] stringChars = new char[4];
        for (int i = 0; i < stringChars.Length; i++)
            stringChars[i] = chars[rand.Next(chars.Length)];
        return "BubbleTapper_" + new string(stringChars);
    }

    void OnTokenReceived(object sender, TokenReceivedEventArgs token)
    {
        Debug.Log("📱 Firebase token received: " + token.Token);
    }

    void OnMessageReceived(object sender, MessageReceivedEventArgs e)
    {
        Debug.Log("📨 Firebase message received from: " + e.Message.From);
    }

    void RequestNotificationPermission()
    {
#if UNITY_ANDROID
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission("android.permission.POST_NOTIFICATIONS"))
        {
            UnityEngine.Android.Permission.RequestUserPermission("android.permission.POST_NOTIFICATIONS");
        }
#endif
    }

    public void CloseProfile()
    {
        if (profilePanel != null)
            profilePanel.SetActive(false);
    }

    public void CloseLeaderboard()
    {
        if (leaderboardPanel != null)
        {
            RectTransform panelRect = leaderboardPanel.GetComponent<RectTransform>();

            LeanTween.cancel(panelRect.gameObject);

            LeanTween.move(panelRect, new Vector2(originalLeaderboardPosition.x, -Screen.height), 0.3f)
                .setEaseInBack()
                .setOnComplete(() => {
                    leaderboardPanel.SetActive(false);
                    panelRect.anchoredPosition = originalLeaderboardPosition;
                });
        }
    }

    // 💎 SHARE REWARD SYSTEM

    public void ShareGame()
    {

         FindObjectOfType<FirebaseAnalyticsManager>()?.LogCustomEvent("share_attempted", new Dictionary<string, object> {
        { "share_source", "game_menu" }
    });
        NativeShare nativeShare = new();
        nativeShare.Clear();
        nativeShare.SetSubject("Pop. Tap. Repeat. 🫧 Bubble Tapper is way more addictive than you think!");
        nativeShare.SetTitle("Can you burst them all? Try Bubble Tapper now!");
        nativeShare.SetText("Pop. Tap. Repeat. 🫧 Think you can keep up with the bubble madness? Play *Bubble Tapper* and burst your way to the top! 🎯");
        nativeShare.SetUrl("https://www.alphacodelabs.com/gaming-studio");

        nativeShare.SetCallback((result, shareTarget) => {
            if (result == NativeShare.ShareResult.Shared)
            {
                Debug.Log("🎉 Share successful! Giving 5 diamond reward with animation!");

                // 💎 GIVE 5 DIAMOND REWARD
                GiveShareReward();
            }
            else
            {
                Debug.Log($"❌ Share failed or cancelled: {result}");
            }
        });

        nativeShare.Share();
    }

    // 💎 GIVE SHARE REWARD METHOD
    void GiveShareReward()
    {
        int rewardAmount = 5;

        // Add diamonds to total
        int currentDiamonds = PlayerPrefs.GetInt("TotalDiamonds", 0);
        int newTotal = currentDiamonds + rewardAmount;
        PlayerPrefs.SetInt("TotalDiamonds", newTotal);

        // Update GameManager if available
        if (GameManager.instance != null)
        {
            GameManager.instance.totalDiamonds = newTotal;
        }

        // Save changes
        PlayerPrefs.Save();

        Debug.Log($"💎 Share reward given! +{rewardAmount} diamonds. New total: {newTotal}");

        // Play reward animation
        StartCoroutine(PlayShareRewardAnimation(rewardAmount));

        // Update UI to reflect changes
        UpdateCurrentStats();

        // 🔥 Update Firestore with new diamond count
        StartCoroutine(UpdateFirestoreAfterShareReward(newTotal));
    }

    // 💎 UPDATE FIRESTORE AFTER SHARE REWARD
    IEnumerator UpdateFirestoreAfterShareReward(int newDiamondTotal)
    {
        // Wait a moment for animation to start
        yield return new WaitForSeconds(0.5f);

        // Update Firestore with new diamond count
        StartCoroutine(SaveDiamonds(userID, newDiamondTotal));

        Debug.Log($"🔥 Updated Firestore with {newDiamondTotal} diamonds after share reward");
    }

    // 💎 SHARE REWARD ANIMATION (NO POPUP VERSION)
    IEnumerator PlayShareRewardAnimation(int rewardAmount)
    {
        // Play sound effect if available
        if (audioSource != null && rewardClaimedSound != null)
        {
            audioSource.PlayOneShot(rewardClaimedSound);
        }

        // 💎 DIAMOND ANIMATION ONLY (no popup)
        if (diamondAnimationPrefab != null && currentDiamondsText != null)
        {
            StartCoroutine(AnimateShareDiamondPrefabs(rewardAmount));
        }

        // Just show debug message instead of popup
        Debug.Log($"🎉 Share successful! +{rewardAmount} diamonds added!");

        yield return null; // End coroutine immediately
    }

    // 💎 ANIMATE DIAMOND PREFABS FOR SHARE REWARD
    IEnumerator AnimateShareDiamondPrefabs(int amount)
    {
        // Find Canvas to spawn diamonds on
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null) yield break;

        // Calculate start and end positions
        Vector3 startPos = Vector3.zero; // Center of screen
        Vector3 endPos = Vector3.zero;

        if (currentDiamondsText != null)
        {
            RectTransform counterRect = currentDiamondsText.GetComponent<RectTransform>();
            endPos = counterRect.position; // World position of diamond counter
        }

        // Create diamond prefabs (exactly 5 for share reward)
        for (int i = 0; i < amount; i++)
        {
            if (diamondAnimationPrefab != null)
            {
                // Instantiate diamond prefab
                GameObject flyingDiamond = Instantiate(diamondAnimationPrefab, canvas.transform);
                RectTransform diamondRect = flyingDiamond.GetComponent<RectTransform>();

                // Set initial position with some randomness
                Vector3 randomOffset = new Vector3(
                   UnityEngine.Random.Range(-150f, 150f),
                    UnityEngine.Random.Range(-100f, 100f),
                    0f
                );

                diamondRect.position = startPos + randomOffset;

                // Scale down the diamond initially
                diamondRect.localScale = Vector3.one * 0.8f;

                // Calculate delay for staggered effect
                float delay = i * 0.2f;

                // Animate diamond to counter position
                LeanTween.move(diamondRect, endPos, 1.5f)
                    .setEaseInQuad()
                    .setDelay(delay)
                    .setOnComplete(() => {
                        // Small scale pulse at destination
                        if (diamondRect != null)
                        {
                            LeanTween.scale(diamondRect, Vector3.one * 1.3f, 0.1f)
                                .setEaseOutQuad()
                                .setOnComplete(() => {
                                    if (flyingDiamond != null)
                                        Destroy(flyingDiamond);
                                });
                        }
                    });

                // Add rotation animation
                LeanTween.rotateZ(flyingDiamond, 360f * 3f, 1.5f) // 3 full rotations
                    .setDelay(delay);

                // Add scale animation (grows during flight)
                LeanTween.scale(diamondRect, Vector3.one * 1.1f, 0.7f)
                    .setEaseOutQuad()
                    .setDelay(delay);

                // Add bounce effect
                LeanTween.moveY(diamondRect, diamondRect.position.y + 80f, 0.4f)
                    .setEaseOutQuad()
                    .setDelay(delay)
                    .setOnComplete(() => {
                        if (diamondRect != null)
                        {
                            LeanTween.moveY(diamondRect, endPos.y, 1.1f)
                                .setEaseInQuad();
                        }
                    });
            }

            yield return new WaitForSeconds(0.2f); // Stagger diamond creation
        }
    }
}