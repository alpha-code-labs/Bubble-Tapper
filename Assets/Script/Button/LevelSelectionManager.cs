using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class LevelSelectionManager : MonoBehaviour
{
    [Header("Level Configuration")]
    public int totalLevels = 60;
    public int levelsPerRow = 3;
    public string levelScenePrefix = "Level"; // "Level1", "Level2", etc.

    [Header("Prefab References")]
    public GameObject levelButtonPrefab;
    public Transform contentParent; // The Content object of ScrollView

    [Header("UI Elements")]
    public Button backButton;

    [Header("Level Button Customization")]
    public Sprite unlockedButtonSprite;
    public Sprite lockedButtonSprite;
    public Color unlockedTextColor = Color.white;
    public Color lockedTextColor = Color.gray;

    [Header("Scroll Settings")]
    public ScrollRect scrollRect;
    public bool snapToLevel = false;

    void Start()
    {
        CreateLevelButtons();
        SetupBackButton();

        // 🔥 LOG FIREBASE EVENT: Level selection screen opened
        LogLevelSelectionOpened();
    }

    void CreateLevelButtons()
    {
        if (levelButtonPrefab == null || contentParent == null)
        {
            Debug.LogError("Level Button Prefab or Content Parent not assigned!");
            return;
        }

        // Get the current unlocked level
        int unlockedLevel = PlayerPrefs.GetInt("UnlockedLevel", 2);
        Debug.Log($"Creating {totalLevels} level buttons. Unlocked up to: {unlockedLevel}");

        // Create buttons for each level
        for (int i = 1; i <= totalLevels; i++)
        {
            CreateSingleLevelButton(i, unlockedLevel);
        }

        // Force layout rebuild
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentParent.GetComponent<RectTransform>());
    }

    void CreateSingleLevelButton(int levelNumber, int unlockedLevel)
    {
        // Instantiate button
        GameObject buttonObj = Instantiate(levelButtonPrefab, contentParent);

        // Get components
        Button button = buttonObj.GetComponent<Button>();
        TMP_Text buttonText = buttonObj.GetComponentInChildren<TMP_Text>();
        Image buttonImage = buttonObj.GetComponent<Image>();
        LevelButtonController levelController = buttonObj.GetComponent<LevelButtonController>();

        // If no LevelButtonController, add one
        if (levelController == null)
        {
            levelController = buttonObj.AddComponent<LevelButtonController>();
        }

        // Calculate the build index (assuming levels start at build index 2)
        int buildIndex = levelNumber + 1; // Level 1 = build index 2, Level 2 = build index 3, etc.

        // Setup level controller
        levelController.SetupLevel(levelNumber, buildIndex, unlockedLevel);

        // Always show level number
        if (buttonText != null)
        {
            buttonText.text = levelNumber.ToString();
        }

        // Setup button appearance based on unlock status
        bool isUnlocked = buildIndex <= unlockedLevel;

        if (button != null)
        {
            button.interactable = isUnlocked;

            // Setup button click
            button.onClick.RemoveAllListeners();
            if (isUnlocked)
            {
                button.onClick.AddListener(() => LoadLevel(buildIndex, levelNumber));
            }
        }

        // Visual customization for buttons
        if (buttonImage != null)
        {
            if (isUnlocked && unlockedButtonSprite != null)
                buttonImage.sprite = unlockedButtonSprite;
            else if (!isUnlocked && lockedButtonSprite != null)
                buttonImage.sprite = lockedButtonSprite;

            // Darken locked levels
            buttonImage.color = isUnlocked ? Color.white : new Color(0.5f, 0.5f, 0.5f, 1f);
        }

        if (buttonText != null)
        {
            buttonText.color = isUnlocked ? unlockedTextColor : lockedTextColor;

            // Show level number + lock symbol for locked levels
            if (!isUnlocked)
            {
                buttonText.text = $"{levelNumber}\n";
                buttonText.fontSize *= 0.8f; // Make text smaller to fit both number and lock
            }
        }

        // Name the button for easier debugging
        buttonObj.name = $"LevelButton_{levelNumber}";

        Debug.Log($"Created Level {levelNumber} button (Build Index: {buildIndex}) - {(isUnlocked ? "Unlocked" : "Locked")}");
    }

    public void LoadLevel(int buildIndex, int levelNumber = 0)
    {
        Debug.Log($"Loading level {levelNumber} with build index: {buildIndex}");

        // 🔥 LOG FIREBASE EVENT: Level selected
        FirebaseAnalyticsManager.LogEvent("level_selected", new Dictionary<string, object> {
            { "level_index", buildIndex },
            { "level_number", levelNumber },
            { "unlocked_level", PlayerPrefs.GetInt("UnlockedLevel", 2) },
            { "total_diamonds", PlayerPrefs.GetInt("TotalDiamonds", 0) },
            { "selection_source", "level_select_screen" }
        });

        // Check if scene exists
        if (buildIndex < SceneManager.sceneCountInBuildSettings)
        {
            if (buildIndex > PlayerPrefs.GetInt("UnlockedLevel", 2))
            {
                PlayerPrefs.SetInt("UnlockedLevel", buildIndex);
                PlayerPrefs.Save();
            }
            SceneManager.LoadScene(buildIndex);
        }
        else
        {
            Debug.LogError($"Scene with build index {buildIndex} does not exist!");
        }
    }

    // 🔥 LOG Firebase event when level selection screen opens
    void LogLevelSelectionOpened()
    {
        int unlockedLevel = PlayerPrefs.GetInt("UnlockedLevel", 2);
        int completedLevels = Mathf.Max(0, unlockedLevel - 2);

        FirebaseAnalyticsManager.LogEvent("level_selection_opened", new Dictionary<string, object> {
            { "unlocked_level", unlockedLevel },
            { "completed_levels", completedLevels },
            { "total_levels", totalLevels },
            { "progress_percentage", (float)completedLevels / totalLevels * 100f },
            { "total_diamonds", PlayerPrefs.GetInt("TotalDiamonds", 0) }
        });
    }

    void SetupBackButton()
    {
        if (backButton != null)
        {
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(GoBackToMainMenu);
        }
    }

    public void GoBackToMainMenu()
    {
        // 🔥 LOG FIREBASE EVENT: Back to main menu from level select
        FirebaseAnalyticsManager.LogEvent("level_selection_back", new Dictionary<string, object> {
            { "time_spent", Time.time },
            { "levels_viewed", "level_select_screen" }
        });

        SceneManager.LoadScene("MainMenu");
    }

    // Public method to refresh level buttons (call when player unlocks new levels)
    public void RefreshLevelButtons()
    {
        // Clear existing buttons
        foreach (Transform child in contentParent)
        {
            Destroy(child.gameObject);
        }

        // Recreate buttons
        CreateLevelButtons();
    }

    // Scroll to specific level (useful for showing newly unlocked levels)
    public void ScrollToLevel(int levelNumber)
    {
        if (scrollRect == null) return;

        int row = (levelNumber - 1) / levelsPerRow;
        float normalizedPosition = 1f - (float)row / Mathf.Ceil((float)totalLevels / levelsPerRow);
        normalizedPosition = Mathf.Clamp01(normalizedPosition);

        scrollRect.verticalNormalizedPosition = normalizedPosition;

        Debug.Log($"🎯 Scrolling to level {levelNumber}");
    }

    // Get level statistics
    public void ShowLevelStats()
    {
        int unlockedLevel = PlayerPrefs.GetInt("UnlockedLevel", 2);
        int completedLevels = Mathf.Max(0, unlockedLevel - 2); // Subtract 2 because levels start at build index 2

        Debug.Log($"📊 Level Statistics:");
        Debug.Log($"Total Levels: {totalLevels}");
        Debug.Log($"Completed Levels: {completedLevels}");
        Debug.Log($"Progress: {(float)completedLevels / totalLevels * 100f:F1}%");
        Debug.Log($"Last Unlocked Level: {unlockedLevel - 1}"); // Convert back to level number
    }

    // Cheat function to unlock all levels (for testing)
    [ContextMenu("Unlock All Levels")]
    public void UnlockAllLevels()
    {
        PlayerPrefs.SetInt("UnlockedLevel", totalLevels + 1);
        PlayerPrefs.Save();
        RefreshLevelButtons();
        Debug.Log("🔓 All levels unlocked!");
    }

    // Reset progress (for testing)
    [ContextMenu("Reset Progress")]
    public void ResetProgress()
    {
        PlayerPrefs.SetInt("UnlockedLevel", 2);
        PlayerPrefs.Save();
        RefreshLevelButtons();
        Debug.Log("🔄 Progress reset to Level 1 only!");
    }
}